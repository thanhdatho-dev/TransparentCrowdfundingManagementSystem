import { useCallback, useState } from "react";
import { usePublicClient, useWalletClient, useAccount, useSwitchChain } from "wagmi";
import { Transactions } from "@/lib/endpoints";
import type { PreparedTx, TxType } from "@/lib/types";

export type TxPhase =
  | "idle"
  | "approving" // signing the ERC20 approve
  | "confirming-approve" // waiting for approve receipt
  | "signing" // signing the main tx
  | "confirming" // waiting for main receipt
  | "tracking" // registering with backend
  | "done"
  | "error";

export interface RunArgs {
  approve?: PreparedTx;
  main: PreparedTx;
  type: TxType;
  campaignAddress?: string;
  /** Human-readable summary of what's being signed, shown in the confirm modal. */
  description?: string;
}

// Polygon Amoy enforces a minimum priority fee (~25 Gwei); wallets routinely estimate far lower
// (~1.5 Gwei) and the RPC rejects the tx ("gas tip cap below minimum"). On Amoy we set EIP-1559 fees
// explicitly so every tx clears the floor. Sepolia estimates fine, so it's left to the wallet.
const AMOY_CHAIN_ID = 80002;
const AMOY_MAX_PRIORITY_FEE = 30_000_000_000n; // 30 Gwei — above the ~25 Gwei minimum, with margin
const AMOY_MAX_FEE = 100_000_000_000n; // 100 Gwei cap — Amoy base fee is tiny, so effective cost ≈ base + priority

const PHASE_LABEL: Record<TxPhase, string> = {
  idle: "",
  approving: "Xác nhận việc cho phép chi tiêu trong ví của bạn",
  "confirming-approve": "Đang chờ việc cho phép chi tiêu được xác nhận",
  signing: "Xác nhận giao dịch trong ví của bạn",
  confirming: "Đang chờ xác nhận",
  tracking: "Đang hoàn tất",
  done: "Đã xác nhận",
  error: "Thất bại",
};

/**
 * Drives the §4 pattern: optional ERC20 approve (sign + wait), then the main tx
 * (sign + wait), then backend tracking. Returns the main tx hash on success.
 */
export function useTxRunner() {
  const { data: walletClient } = useWalletClient();
  const publicClient = usePublicClient();
  const { chainId } = useAccount();
  const { switchChainAsync } = useSwitchChain();

  const [phase, setPhase] = useState<TxPhase>("idle");
  const [error, setError] = useState<string | null>(null);
  const [description, setDescription] = useState<string | null>(null);
  const [hash, setHash] = useState<`0x${string}` | null>(null);

  const reset = useCallback(() => {
    setPhase("idle");
    setError(null);
    setHash(null);
  }, []);

  const send = useCallback(
    async (tx: PreparedTx): Promise<`0x${string}`> => {
      if (!walletClient) throw new Error("Ví chưa được kết nối");
      // On Amoy, override the wallet's too-low fee estimate so the tx meets the network minimum.
      const amoyFees =
        tx.chainId === AMOY_CHAIN_ID
          ? { maxPriorityFeePerGas: AMOY_MAX_PRIORITY_FEE, maxFeePerGas: AMOY_MAX_FEE }
          : {};
      return walletClient.sendTransaction({
        to: tx.to as `0x${string}`,
        data: tx.data as `0x${string}`,
        value: BigInt(tx.value || "0"),
        chainId: tx.chainId,
        ...amoyFees,
      });
    },
    [walletClient],
  );

  const run = useCallback(
    async ({ approve, main, type, campaignAddress, description }: RunArgs): Promise<`0x${string}`> => {
      setError(null);
      setHash(null);
      setDescription(description ?? null);
      if (!walletClient || !publicClient) throw new Error("Kết nối ví của bạn để tiếp tục");

      // The campaign lives on exactly one chain; the backend stamps the target chainId into the
      // prepared tx. Switch the wallet to it if needed (a campaign can be on Sepolia or Amoy).
      const targetChainId = main.chainId;
      if (chainId !== targetChainId) {
        await switchChainAsync({ chainId: targetChainId });
      }

      try {
        if (approve) {
          setPhase("approving");
          const approveHash = await send(approve);
          setPhase("confirming-approve");
          // Poll every 1s (viem defaults to 4s) so a mined tx is detected quickly. The chain's block
          // time is the real floor (Sepolia ~12s, Amoy ~2s); this just trims the detection lag.
          const approveReceipt = await publicClient.waitForTransactionReceipt({ hash: approveHash, pollingInterval: 1000 });
          // A receipt resolves even when the tx reverted — guard so we don't proceed to a
          // donation that can't succeed (and don't report a reverted approve as confirmed).
          if (approveReceipt.status === "reverted")
            throw new Error("Giao dịch cho phép chi tiêu đã bị hoàn tác (revert) on-chain.");
        }

        setPhase("signing");
        const mainHash = await send(main);
        // Surface the hash as soon as it's broadcast so the receipt link works even while confirming.
        setHash(mainHash);

        setPhase("confirming");
        const receipt = await publicClient.waitForTransactionReceipt({ hash: mainHash, pollingInterval: 1000 });
        if (receipt.status === "reverted")
          throw new Error("Giao dịch đã bị hoàn tác (revert) on-chain. Không có khoản tiền nào được chuyển.");

        setPhase("tracking");
        try {
          await Transactions.track(mainHash, type, campaignAddress);
        } catch {
          // Tracking is best-effort UX; the tx already confirmed on-chain.
        }

        setPhase("done");
        return mainHash;
      } catch (err) {
        setPhase("error");
        const message = normalizeWalletError(err);
        setError(message);
        throw new Error(message);
      }
    },
    [walletClient, publicClient, chainId, switchChainAsync, send],
  );

  return { run, phase, phaseLabel: PHASE_LABEL[phase], description, hash, error, reset, busy: isBusy(phase) };
}

function isBusy(phase: TxPhase): boolean {
  return phase !== "idle" && phase !== "done" && phase !== "error";
}

/** Turn viem/wallet errors into short human messages. */
export function normalizeWalletError(err: unknown): string {
  const raw = err instanceof Error ? err.message : String(err);
  if (/user rejected|user denied|rejected the request/i.test(raw)) return "Bạn đã từ chối yêu cầu";
  if (/insufficient funds/i.test(raw)) return "Không đủ tiền gốc của mạng để trả gas";
  if (/chain mismatch|does not match the target chain/i.test(raw))
    return "Sai mạng lưới. Chuyển sang mạng lưới của chiến dịch rồi thử lại.";
  // viem error messages can be long; keep the first line.
  return raw.split("\n")[0].slice(0, 160);
}
