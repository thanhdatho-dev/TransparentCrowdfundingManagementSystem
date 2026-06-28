import { useReadContract } from "wagmi";
import { erc20Abi } from "viem";
import { CHAIN_ID, contractsFor } from "@/lib/constants";

/**
 * Live on-chain MockUSDT balance (6-decimal base-unit string) for a wallet. Reads `balanceOf`
 * directly from the token contract so it reflects faucet mints / donations as soon as they
 * confirm — call `refetch()` after a tx to pull the new value. Pass the campaign's `chainId` so the
 * balance is read on the campaign's network (the token differs per chain); defaults to the active chain.
 */
export function useUsdtBalance(address?: `0x${string}`, chainId: number = CHAIN_ID) {
  const query = useReadContract({
    abi: erc20Abi,
    address: contractsFor(chainId).mockUsdt as `0x${string}`,
    functionName: "balanceOf",
    args: address ? [address] : undefined,
    chainId,
    query: { enabled: !!address },
  });

  return {
    /** Base-unit string (e.g. "1000000000"), or undefined while loading / no wallet. */
    balance: typeof query.data === "bigint" ? query.data.toString() : undefined,
    isLoading: query.isLoading,
    refetch: query.refetch,
  };
}
