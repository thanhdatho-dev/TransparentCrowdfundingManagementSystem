import { useEffect, useRef, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { HandHeart, CheckCircle, ArrowCounterClockwise, Info, Coins } from "@phosphor-icons/react";
import type { CampaignDetail } from "@/lib/types";
import { Actions, Dev } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { clampPct, daysLeft, formatUsdt, usdt } from "@/lib/format";
import { toBaseUnits } from "@/lib/format";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { useTxRunner } from "@/hooks/useTxRunner";
import { useUsdtBalance } from "@/hooks/useUsdtBalance";
import { useDonationBalance } from "@/hooks/useDonationBalance";
import { qk } from "@/hooks/queries";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Input } from "@/components/ui/Field";
import { Progress } from "@/components/ui/Progress";
import { Spinner } from "@/components/ui/States";
import { ConnectButton } from "@/components/wallet/ConnectButton";
import { TxModal } from "./TxModal";

const QUICK = ["10", "50", "100", "250"];
const REFUNDABLE = new Set(["FAIL", "EXPIRED", "BANNED"]);

export function DonatePanel({ campaign }: { campaign: CampaignDetail }) {
  const address = campaign.address!;
  const { status, address: donor } = useAuth();
  const toast = useToast();
  const qc = useQueryClient();
  const tx = useTxRunner();

  const [amount, setAmount] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [done, setDone] = useState(false);
  const [faucetBusy, setFaucetBusy] = useState(false);

  // Live on-chain MockUSDT balance for the connected wallet on THIS campaign's chain — refetched
  // after donate/mint.
  const { balance, refetch: refetchBalance } = useUsdtBalance(donor, campaign.chainId);

  // Dev faucet: mint test MockUSDT to the connected wallet so it can actually donate
  // (donations need USDT; the server pre-checks balance and rejects otherwise).
  const getTestUsdt = async () => {
    if (!donor) return;
    setFaucetBusy(true);
    try {
      const r = await Dev.faucet(donor, undefined, campaign.chainId);
      toast.success(
        "Đang mint USDT thử nghiệm",
        `~${r.mintedUsdt.toLocaleString()} USDT đang được chuyển — đợi ~15s để xác nhận, rồi quyên góp.`,
      );
      // The mint confirms a few blocks later; pull the new balance once it lands.
      window.setTimeout(() => void refetchBalance(), 12_000);
      window.setTimeout(() => void refetchBalance(), 25_000);
    } catch (e) {
      toast.error("Lấy USDT thất bại", errorMessage(e));
    } finally {
      setFaucetBusy(false);
    }
  };

  const pct = clampPct(campaign.progressPercent);
  const days = daysLeft(campaign.endAt);
  const isFunding = campaign.state === "FUNDING";
  const isRefundable = REFUNDABLE.has(campaign.state);
  // The creator cannot donate to their own campaign (anti self-funding / money-laundering).
  // Mirror the on-chain + backend guard in the UI so they never reach a doomed tx.
  const isCreator =
    !!donor && donor.toLowerCase() === campaign.creatorWalletAddress?.toLowerCase();

  const refresh = () => {
    qc.invalidateQueries({ queryKey: qk.campaign(address) });
    qc.invalidateQueries({ queryKey: ["donations", address] });
    void refetchBalance();
  };

  // After a donate tx confirms on-chain, the indexer still needs a beat to write the donation and
  // bump the campaign aggregates (fundedAmount / donorCount / progress) into the DB-cache the UI
  // reads. While we wait, the button shows a spinner (can't be pressed again); we poll until the
  // funded amount actually changes, then the stats refresh themselves — no manual F5.
  const [awaitingSync, setAwaitingSync] = useState(false);
  const fundedBefore = useRef<string | null>(null);
  useEffect(() => {
    if (!awaitingSync) return;
    // The cached aggregate moved → the indexer caught up.
    if (fundedBefore.current !== null && campaign.fundedAmount !== fundedBefore.current) {
      setAwaitingSync(false);
      return;
    }
    let ticks = 0;
    const id = setInterval(() => {
      ticks += 1;
      qc.invalidateQueries({ queryKey: qk.campaign(address) });
      qc.invalidateQueries({ queryKey: ["donations", address] });
      void refetchBalance();
      if (ticks >= 40) {
        // ~60s safety cap: stop polling and restore the button so the user can retry / F5.
        clearInterval(id);
        setAwaitingSync(false);
      }
    }, 1500);
    return () => clearInterval(id);
  }, [awaitingSync, campaign.fundedAmount, address, qc]);

  // The donor's remaining refundable balance, read on-chain. Drives showing the refund button only
  // while a refund is owed, and detecting when a withdraw has settled (balance → 0).
  const {
    refundable,
    isLoading: refundLoading,
    refetch: refetchRefundable,
  } = useDonationBalance(
    address,
    donor as `0x${string}` | undefined,
    campaign.chainId,
    status === "authenticated" && isRefundable && !!donor,
  );

  // After a withdraw tx confirms, the on-chain donation balance drops to 0. Hold the button in a
  // spinner state and poll until the read reflects that, then drop the awaiting flag — at which
  // point the button is gone (refundable === 0n). No manual refresh.
  const [awaitingWithdraw, setAwaitingWithdraw] = useState(false);
  useEffect(() => {
    if (!awaitingWithdraw) return;
    if (refundable === 0n) {
      setAwaitingWithdraw(false);
      return;
    }
    let ticks = 0;
    const id = setInterval(() => {
      ticks += 1;
      void refetchRefundable();
      void refetchBalance();
      if (ticks >= 16) {
        clearInterval(id);
        setAwaitingWithdraw(false);
      }
    }, 2000);
    return () => clearInterval(id);
  }, [awaitingWithdraw, refundable, refetchRefundable, refetchBalance]);

  const startDonate = async () => {
    setError(null);
    let base: string;
    try {
      base = toBaseUnits(amount);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Số tiền không hợp lệ");
      return;
    }
    if (BigInt(base) <= 0n) {
      setError("Nhập số tiền lớn hơn 0");
      return;
    }
    setDone(false);
    setModalOpen(true);
    tx.reset();
    try {
      const prep = await Actions.prepareDonate(address, base);
      await tx.run({
        approve: prep.approve,
        main: prep.donate,
        type: "donate",
        campaignAddress: address,
        description: `Quyên góp ${usdt(base)} cho "${campaign.title}". Bạn sẽ cho phép chiến dịch chi tiêu USDT của bạn trước, sau đó khoản quyên góp được chuyển đi.`,
      });
      setDone(true);
      fundedBefore.current = campaign.fundedAmount; // snapshot pre-sync value to detect the update
      setAwaitingSync(true);
      setAmount("");
      refresh();
      toast.success("Cảm ơn bạn đã quyên góp", `${usdt(base)} đang được chuyển đến chiến dịch này.`);
    } catch (e) {
      // tx.error already holds wallet errors; this catches prepare/network errors.
      if (!tx.error) toast.error("Quyên góp thất bại", errorMessage(e));
    }
  };

  const startWithdraw = async () => {
    setDone(false);
    setModalOpen(true);
    tx.reset();
    try {
      const prep = await Actions.prepareWithdraw(address);
      await tx.run({
        main: prep,
        type: "withdraw",
        campaignAddress: address,
        description: `Rút số dư được hoàn lại của bạn từ "${campaign.title}".`,
      });
      setDone(true);
      setAwaitingWithdraw(true);
      void refetchRefundable();
      refresh();
      toast.success("Đã rút tiền hoàn lại", "Số dư còn lại của bạn đã được trả về.");
    } catch (e) {
      if (!tx.error) toast.error("Rút tiền thất bại", errorMessage(e));
    }
  };

  return (
    <Card>
      <CardBody>
        {/* Funding stats */}
        <div className="flex items-baseline justify-between gap-2">
          <span className="font-mono text-2xl font-semibold tracking-tight text-fg tnum">
            {formatUsdt(campaign.fundedAmount)}
          </span>
          <span className="font-mono text-sm font-semibold text-accent-text tnum">
            {Math.round(pct)}%
          </span>
        </div>
        <p className="mt-1 text-sm text-muted">
          đã quyên góp trên mục tiêu <span className="font-mono text-fg tnum">{usdt(campaign.fundingTarget)}</span>
        </p>
        <Progress value={pct} className="mt-3" />

        <div className="mt-4 grid grid-cols-2 gap-3 text-sm">
          <Stat label="Người ủng hộ" value={String(campaign.donorCount)} />
          <Stat
            label={isFunding ? "Thời gian còn lại" : "Trạng thái"}
            value={isFunding ? (days > 0 ? `${days} ngày` : "Sắp kết thúc") : "Đã đóng"}
          />
          {BigInt(campaign.spentAmount || "0") > 0n && (
            <Stat label="Đã chi đến nay" value={usdt(campaign.spentAmount)} wide />
          )}
        </div>

        <div className="mt-5 border-t border-line pt-5">
          {status !== "authenticated" ? (
            <div className="space-y-3">
              <p className="text-sm text-muted">Kết nối ví để quyên góp bằng USDT.</p>
              <ConnectButton />
            </div>
          ) : isFunding && isCreator ? (
            <div className="flex items-start gap-2 text-sm text-muted">
              <Info size={18} weight="bold" className="mt-0.5 shrink-0 text-accent-text" />
              Bạn là người tạo chiến dịch này nên không thể quyên góp cho nó — quy định nhằm ngăn
              tự tài trợ và rửa tiền.
            </div>
          ) : isFunding ? (
            <div className="space-y-3">
              <div className="flex items-center justify-between rounded-xl bg-surface-2 px-3 py-2 text-sm">
                <span className="inline-flex items-center gap-1.5 text-muted">
                  <Coins size={15} weight="bold" /> Số dư của bạn
                </span>
                <span className="font-mono font-medium text-fg tnum">
                  {balance != null ? usdt(balance) : "…"}
                </span>
              </div>
              <Input
                label="Số tiền quyên góp"
                inputMode="decimal"
                placeholder="0.00"
                value={amount}
                onChange={(e) => {
                  setAmount(e.target.value);
                  setError(null);
                }}
                suffix="USDT"
                error={error}
              />
              <div className="flex flex-wrap gap-2">
                {QUICK.map((q) => (
                  <button
                    key={q}
                    type="button"
                    onClick={() => {
                      setAmount(q);
                      setError(null);
                    }}
                    className="rounded-lg border border-line px-2.5 py-1 font-mono text-xs text-muted transition-colors hover:border-line-strong hover:text-fg"
                  >
                    {q}
                  </button>
                ))}
              </div>
              <Button fullWidth onClick={startDonate} disabled={!amount || awaitingSync} loading={awaitingSync}>
                {!awaitingSync && <HandHeart size={18} weight="bold" />}
                {awaitingSync ? "Đang ghi nhận quyên góp…" : "Quyên góp"}
              </Button>
              <p className="flex items-start gap-1.5 text-xs text-muted">
                <Info size={14} className="mt-0.5 shrink-0" />
                {awaitingSync
                  ? "Giao dịch đã ký xong. Hệ thống đang ghi nhận trên chuỗi — số liệu sẽ tự cập nhật, bạn không cần tải lại trang."
                  : "Bạn cho phép chiến dịch một lần, sau đó khoản quyên góp được chuyển thẳng vào smart contract của nó."}
              </p>
              {import.meta.env.DEV && (
                <button
                  type="button"
                  onClick={getTestUsdt}
                  disabled={faucetBusy}
                  className="inline-flex items-center gap-1.5 text-xs font-medium text-accent-text hover:underline disabled:opacity-50"
                >
                  <Coins size={14} weight="bold" />
                  {faucetBusy ? "Đang mint USDT thử nghiệm…" : "Cần USDT thử nghiệm? Lấy ngay (dev)"}
                </button>
              )}
            </div>
          ) : isRefundable ? (
            <div className="space-y-3">
              {refundLoading && refundable === undefined ? (
                <p className="flex items-center gap-2 text-sm text-muted">
                  <Spinner size={16} /> Đang kiểm tra khoản hoàn lại…
                </p>
              ) : refundable !== undefined && refundable > 0n ? (
                <>
                  <p className="text-sm text-muted">
                    Chiến dịch này đã kết thúc. Bạn có thể rút số dư hoàn lại của mình (
                    <span className="font-mono text-fg">{usdt(refundable.toString())}</span>).
                  </p>
                  <Button
                    fullWidth
                    variant="secondary"
                    onClick={startWithdraw}
                    loading={awaitingWithdraw}
                    disabled={awaitingWithdraw}
                  >
                    {!awaitingWithdraw && <ArrowCounterClockwise size={18} weight="bold" />}
                    {awaitingWithdraw ? "Đang ghi nhận hoàn tiền…" : "Rút tiền hoàn lại"}
                  </Button>
                  {awaitingWithdraw && (
                    <p className="text-xs text-muted">
                      Giao dịch đã ký xong. Đang cập nhật — nút sẽ tự biến mất khi hoàn tất, bạn
                      không cần tải lại trang.
                    </p>
                  )}
                </>
              ) : (
                <div className="flex items-center gap-2 text-sm text-muted">
                  <CheckCircle size={18} weight="fill" className="text-accent" />
                  Bạn không có khoản hoàn lại nào ở chiến dịch này.
                </div>
              )}
            </div>
          ) : (
            <div className="flex items-center gap-2 text-sm text-muted">
              <CheckCircle size={18} weight="fill" className="text-accent" />
              Chiến dịch này không còn nhận quyên góp.
            </div>
          )}
        </div>
      </CardBody>

      <TxModal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        phase={tx.phase}
        phaseLabel={tx.phaseLabel}
        description={tx.description}
        hash={tx.hash}
        chainId={campaign.chainId}
        error={tx.error}
        done={done}
        busy={tx.busy}
      />
    </Card>
  );
}

function Stat({ label, value, wide }: { label: string; value: string; wide?: boolean }) {
  return (
    <div className={wide ? "col-span-2" : ""}>
      <p className="text-muted">{label}</p>
      <p className="font-mono font-medium text-fg tnum">{value}</p>
    </div>
  );
}
