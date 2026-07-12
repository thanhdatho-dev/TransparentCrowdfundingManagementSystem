import { useEffect, useMemo, useRef, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import {
  ThumbsUp,
  ThumbsDown,
  FileText,
  ArrowSquareOut,
  Plus,
  Lightning,
  CaretRight,
  UploadSimple,
  CheckCircle,
} from "@phosphor-icons/react";
import type { CampaignDetail, Proposal } from "@/lib/types";
import { Actions, Creator, Media } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { clampPct, formatDateTime, formatUsdt, isAddressEqual, parseUtc, toBaseUnits, usdt } from "@/lib/format";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { useTxRunner } from "@/hooks/useTxRunner";
import { useCampaignProposals, useCurrentProposal, useProposalVoters, qk } from "@/hooks/queries";
import { useIsDonor } from "@/hooks/useIsDonor";
import { IPFS_GATEWAY } from "@/lib/constants";
import { withdrawPolicyFor } from "@/lib/withdrawPolicy";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Badge } from "@/components/ui/Badge";
import { Modal } from "@/components/ui/Modal";
import { Progress } from "@/components/ui/Progress";
import { Spinner } from "@/components/ui/States";
import { TxModal } from "./TxModal";

const PROP_TONE: Record<string, "info" | "accent" | "danger" | "neutral"> = {
  VOTING: "info",
  APPROVED: "accent",
  EXECUTED: "accent",
  FAIL: "danger",
};

// Vietnamese labels for the proposal state badge (effective state from the API).
const PROP_STATE_LABEL: Record<string, string> = {
  VOTING: "Đang bỏ phiếu",
  APPROVED: "Đã duyệt",
  EXECUTED: "Đã giải ngân",
  FAIL: "Không đạt",
};

// A new spending proposal can be opened once the previous one is resolved — the contract allows it
// when the latest is FAIL or EXECUTED and only blocks while VOTING/APPROVED (createProposal itself
// syncs the old one to FAIL first). Keyed off the EFFECTIVE state so a proposal that failed at its
// deadline surfaces the button immediately, matching the contract + backend (no wait for on-chain sync).
function canOpenNew(proposal: Proposal | null | undefined): boolean {
  return !proposal || proposal.state === "EXECUTED" || proposal.state === "FAIL";
}

/** Two-segment For (green) / Against (red) bar, proportional to the votes cast. Empty when no votes. */
function TallyBar({ forVotes, againstVotes }: { forVotes: string; againstVotes: string }) {
  const f = BigInt(forVotes || "0");
  const a = BigInt(againstVotes || "0");
  const total = f + a;
  const forPct = total > 0n ? Number((f * 10000n) / total) / 100 : 0;
  const againstPct = total > 0n ? 100 - forPct : 0;
  return (
    <div
      className="flex h-2.5 w-full overflow-hidden rounded-full bg-surface-2"
      role="img"
      aria-label={`${Math.round(forPct)}% tán thành, ${Math.round(againstPct)}% phản đối`}
    >
      <div className="h-full bg-accent transition-[width] duration-500 ease-out" style={{ width: `${forPct}%` }} />
      <div className="h-full bg-danger transition-[width] duration-500 ease-out" style={{ width: `${againstPct}%` }} />
    </div>
  );
}

/** Resolve a supporting-doc reference to a link: a full URL passes through; a bare CID (what gets
 *  stored on-chain) resolves via the configured IPFS gateway where it's actually pinned. */
function docHref(ref: string): string {
  const trimmed = ref.trim().replace(/^ipfs:\/\//i, "");
  return /^https?:\/\//i.test(trimmed) ? trimmed : `${IPFS_GATEWAY}${trimmed}`;
}

export function ProposalPanel({ campaign }: { campaign: CampaignDetail }) {
  const address = campaign.address!;
  const { data: proposal, isLoading } = useCurrentProposal(address);
  const { address: wallet, status } = useAuth();

  const isCreator =
    status === "authenticated" && isAddressEqual(wallet, campaign.creatorWalletAddress);
  const isActive = campaign.state === "ACTIVE";

  if (isLoading) return null;

  // No proposal on record yet. Only the creator (on an ACTIVE campaign) gets the create form.
  if (!proposal) {
    if (isCreator && isActive) return <CreateProposal campaign={campaign} />;
    return null;
  }

  return (
    <div className="space-y-4">
      <ProposalCard campaign={campaign} proposal={proposal} isCreator={isCreator} isActive={isActive} />
      {/* #12: past proposals stay visible (the card above is the latest). */}
      <ProposalHistory address={address} excludeOnChainId={proposal.onChainProposalId} />
    </div>
  );
}

/** Compact list of a campaign's earlier proposals — history is preserved when a new one opens.
 *  Each row opens a full read-only detail view (#6: past proposals are individually accessible). */
function ProposalHistory({ address, excludeOnChainId }: { address: string; excludeOnChainId: number }) {
  const { data } = useCampaignProposals(address);
  const [selected, setSelected] = useState<Proposal | null>(null);
  const past = (data ?? []).filter((p) => p.onChainProposalId !== excludeOnChainId);
  if (past.length === 0) return null;

  return (
    <Card>
      <CardBody>
        <h3 className="mb-3 text-sm font-medium text-muted">Đề xuất trước đây</h3>
        <ul className="divide-y divide-line">
          {past.map((p) => (
            <li key={p.id}>
              <button
                type="button"
                onClick={() => setSelected(p)}
                className="flex w-full items-center justify-between gap-3 py-2.5 text-left text-sm transition-colors hover:text-accent-text"
              >
                <div className="flex items-center gap-2">
                  <span className="font-mono text-xs text-faint">#{p.onChainProposalId}</span>
                  <span className="font-mono text-fg tnum">{usdt(p.amount)}</span>
                </div>
                <div className="flex items-center gap-2">
                  <Badge tone={PROP_TONE[p.state] ?? "neutral"}>{PROP_STATE_LABEL[p.state] ?? p.state}</Badge>
                  <CaretRight size={14} weight="bold" className="text-faint" />
                </div>
              </button>
            </li>
          ))}
        </ul>
      </CardBody>

      <ProposalDetailModal proposal={selected} onClose={() => setSelected(null)} />
    </Card>
  );
}

/** Read-only full detail of a single (usually past) proposal: tally, quorum, window, documents. */
function ProposalDetailModal({ proposal, onClose }: { proposal: Proposal | null; onClose: () => void }) {
  return (
    <Modal
      open={!!proposal}
      onClose={onClose}
      title={proposal ? `Đề xuất #${proposal.onChainProposalId}` : undefined}
    >
      {proposal && (
        <div className="space-y-5">
          <div className="flex items-center justify-between gap-3">
            <div>
              <p className="text-sm text-muted">Số tiền đề nghị giải ngân</p>
              <p className="font-mono text-2xl font-semibold tracking-tight text-fg tnum">
                {usdt(proposal.amount)}
              </p>
            </div>
            <Badge tone={PROP_TONE[proposal.state] ?? "neutral"}>{PROP_STATE_LABEL[proposal.state] ?? proposal.state}</Badge>
          </div>

          {/* Tally */}
          <div className="space-y-2">
            <div className="flex items-center justify-between text-sm">
              <span className="inline-flex items-center gap-1.5 text-fg">
                <ThumbsUp size={14} weight="fill" className="text-accent" /> Tán thành
              </span>
              <span className="font-mono text-muted tnum">{formatUsdt(proposal.forVotes)}</span>
            </div>
            <TallyBar forVotes={proposal.forVotes} againstVotes={proposal.againstVotes} />
            <div className="flex items-center justify-between text-sm">
              <span className="inline-flex items-center gap-1.5 text-fg">
                <ThumbsDown size={14} weight="fill" className="text-danger" /> Phản đối
              </span>
              <span className="font-mono text-muted tnum">{formatUsdt(proposal.againstVotes)}</span>
            </div>
          </div>

          {/* Quorum */}
          <div className="rounded-xl bg-surface-2 p-3">
            <div className="flex items-center justify-between text-sm">
              <span className="text-muted">Ngưỡng biểu quyết</span>
              <span className="font-mono text-fg tnum">{Math.round(clampPct(proposal.quorumProgress))}%</span>
            </div>
            <Progress value={proposal.quorumProgress} tone="info" className="mt-2" />
            <p className="mt-2 text-xs text-muted">
              Cần {proposal.quorumPercent}% trọng số người ủng hộ tán thành để được duyệt.
            </p>
          </div>

          {/* Voting window */}
          <div className="grid grid-cols-2 gap-3 text-sm">
            <div>
              <p className="text-muted">Bắt đầu</p>
              <p className="text-fg">{formatDateTime(proposal.startAt)}</p>
            </div>
            <div>
              <p className="text-muted">Kết thúc</p>
              <p className="text-fg">{formatDateTime(proposal.endAt)}</p>
            </div>
          </div>

          {/* Supporting documents */}
          {proposal.ipfsCids.length > 0 && (
            <div>
              <p className="mb-2 text-sm font-medium text-fg">Tài liệu minh chứng</p>
              <ul className="space-y-1.5">
                {proposal.ipfsCids.map((cid) => (
                  <li key={cid}>
                    <a
                      href={docHref(cid)}
                      target="_blank"
                      rel="noreferrer"
                      className="inline-flex items-center gap-1.5 break-all font-mono text-xs text-accent-text hover:underline"
                    >
                      {cid.slice(0, 40)}
                      {cid.length > 40 ? "…" : ""} <ArrowSquareOut size={12} weight="bold" />
                    </a>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}
    </Modal>
  );
}

function ProposalCard({
  campaign,
  proposal,
  isCreator,
  isActive,
}: {
  campaign: CampaignDetail;
  proposal: Proposal;
  isCreator: boolean;
  isActive: boolean;
}) {
  const address = campaign.address!;
  const { status, address: wallet } = useAuth();
  const toast = useToast();
  const qc = useQueryClient();
  const tx = useTxRunner();

  const [modalOpen, setModalOpen] = useState(false);
  const [done, setDone] = useState(false);
  const [creating, setCreating] = useState(false);

  // The voting WINDOW (raw chain state still open + before the deadline) governs whether votes can
  // be cast — kept separate from the effective OUTCOME, which may already read APPROVED/FAIL once
  // quorum is reached. On-chain finalize/withdraw only run after the window closes.
  const votingClosed = parseUtc(proposal.endAt).getTime() <= Date.now();
  const votingOpen = proposal.chainState === "VOTING" && !votingClosed;
  const isApproved = proposal.state === "APPROVED";
  // Outcome already decided (quorum reached) while the window is still open.
  const provisional = votingOpen && proposal.state !== "VOTING";

  // Has the connected donor already voted on this proposal? (Drives hiding the vote buttons.)
  const { data: voters } = useProposalVoters(
    address,
    proposal.onChainProposalId,
    votingOpen && status === "authenticated",
  );
  const myVote = voters?.votes.find((v) => isAddressEqual(v.voterWalletAddress, wallet));

  // Only on-chain donors may vote (contract `onlyDonor`). Read it so non-donors never see the
  // vote buttons — enabled only while the window is open and the user is signed in.
  const { isDonor, isLoading: donorLoading } = useIsDonor(
    address,
    wallet as `0x${string}` | undefined,
    campaign.chainId,
    votingOpen && status === "authenticated",
  );

  const refresh = () => {
    qc.invalidateQueries({ queryKey: qk.currentProposal(address) });
    qc.invalidateQueries({ queryKey: qk.proposalVoters(address, proposal.onChainProposalId) });
  };

  // After a vote/execute tx confirms on-chain, the indexer still needs a beat to write the result
  // (the recorded vote, or the EXECUTED state) into the DB-cache the UI reads. While we wait, the
  // relevant control shows a spinner and can't be pressed again; we poll until the DB catches up,
  // then the UI resolves itself (vote → "đã bỏ phiếu", execute block self-hides) — no manual F5.
  const [pending, setPending] = useState<null | "vote" | "execute">(null);
  useEffect(() => {
    if (!pending) return;
    const synced =
      (pending === "execute" && (proposal.chainState === "EXECUTED" || proposal.chainState === "FAIL")) ||
      (pending === "vote" && !!myVote);
    if (synced) {
      setPending(null);
      return;
    }
    let ticks = 0;
    const id = setInterval(() => {
      ticks += 1;
      qc.invalidateQueries({ queryKey: qk.currentProposal(address) });
      qc.invalidateQueries({ queryKey: qk.proposals(address) });
      qc.invalidateQueries({ queryKey: qk.proposalVoters(address, proposal.onChainProposalId) });
      qc.invalidateQueries({ queryKey: qk.campaign(address) });
      if (ticks >= 40) {
        // ~60s safety cap: stop polling and restore the controls so the user can retry / F5.
        clearInterval(id);
        setPending(null);
      }
    }, 1500);
    return () => clearInterval(id);
  }, [pending, proposal.chainState, myVote, address, proposal.onChainProposalId, qc]);

  const awaitingVote = pending === "vote";
  const awaitingExecute = pending === "execute";

  const vote = async (isFor: boolean) => {
    setDone(false);
    setModalOpen(true);
    tx.reset();
    try {
      const prep = await Actions.prepareVote(address, proposal.onChainProposalId, isFor);
      await tx.run({
        main: prep,
        type: "vote",
        campaignAddress: address,
        description: `Bỏ phiếu ${isFor ? "Tán thành" : "Phản đối"} việc giải ngân ${usdt(proposal.amount)} cho chiến dịch này.`,
      });
      setDone(true);
      setPending("vote");
      refresh();
      toast.success("Đã ghi nhận phiếu bầu", `Bạn đã bỏ phiếu ${isFor ? "tán thành" : "phản đối"} đề xuất này.`);
    } catch (e) {
      if (!tx.error) toast.error("Bỏ phiếu thất bại", errorMessage(e));
    }
  };

  const execute = async () => {
    setDone(false);
    setModalOpen(true);
    tx.reset();
    try {
      const prep = await Creator.prepareExecute(address);
      await tx.run({
        main: prep,
        type: "execute",
        campaignAddress: address,
        description: `Thực thi đề xuất đã được duyệt và giải ngân ${usdt(proposal.amount)} vào khoản nhận của bạn.`,
      });
      setDone(true);
      setPending("execute");
      refresh();
      toast.success("Đã thực thi đề xuất", "Khoản tiền đã duyệt đã được giải ngân.");
    } catch (e) {
      if (!tx.error) toast.error("Thực thi thất bại", errorMessage(e));
    }
  };

  // After a proposal resolves, the creator can open the next one.
  if (creating) {
    return <CreateProposal campaign={campaign} onCancel={() => setCreating(false)} />;
  }

  return (
    <Card>
      <CardBody>
        <div className="flex items-center justify-between gap-3">
          <div className="flex items-center gap-2">
            <FileText size={18} weight="duotone" className="text-accent" />
            <h2 className="font-semibold tracking-tight text-fg">Đề xuất chi tiêu</h2>
          </div>
          <Badge tone={PROP_TONE[proposal.state] ?? "neutral"} dot={votingOpen}>
            {PROP_STATE_LABEL[proposal.state] ?? proposal.state}
          </Badge>
        </div>

        <p className="mt-4 text-sm text-muted">Số tiền đề nghị giải ngân</p>
        <p className="font-mono text-2xl font-semibold tracking-tight text-fg tnum">
          {usdt(proposal.amount)}
        </p>

        {/* Tally */}
        <div className="mt-5 space-y-2">
          <div className="flex items-center justify-between text-sm">
            <span className="inline-flex items-center gap-1.5 text-fg">
              <ThumbsUp size={14} weight="fill" className="text-accent" /> Tán thành
            </span>
            <span className="font-mono text-muted tnum">{formatUsdt(proposal.forVotes)}</span>
          </div>
          <TallyBar forVotes={proposal.forVotes} againstVotes={proposal.againstVotes} />
          <div className="flex items-center justify-between text-sm">
            <span className="inline-flex items-center gap-1.5 text-fg">
              <ThumbsDown size={14} weight="fill" className="text-danger" /> Phản đối
            </span>
            <span className="font-mono text-muted tnum">{formatUsdt(proposal.againstVotes)}</span>
          </div>
        </div>

        {/* Quorum */}
        <div className="mt-5 rounded-xl bg-surface-2 p-3">
          <div className="flex items-center justify-between text-sm">
            <span className="text-muted">Ngưỡng biểu quyết</span>
            <span className="font-mono text-fg tnum">
              {Math.round(clampPct(proposal.quorumProgress))}%
            </span>
          </div>
          <Progress value={proposal.quorumProgress} tone="neutral" className="mt-2" />
          <p className="mt-2 text-xs text-muted">
            Cần {proposal.quorumPercent}% trọng số người ủng hộ tán thành để được duyệt.
          </p>
        </div>

        {/* Outcome decided early (quorum reached) but voting still open. */}
        {provisional && (
          <p className="mt-4 rounded-xl bg-surface-2 px-3 py-2 text-xs text-muted">
            Đã đạt ngưỡng biểu quyết — hiện đang{" "}
            <span className="font-medium text-fg">
              {proposal.state === "APPROVED" ? "được duyệt" : "bị từ chối"}
            </span>
            . Việc bỏ phiếu vẫn mở đến {formatDateTime(proposal.endAt)}, khi đó kết quả được chốt on-chain.
          </p>
        )}

        {/* Supporting documents */}
        {proposal.ipfsCids.length > 0 && (
          <div className="mt-4">
            <p className="mb-2 text-sm font-medium text-fg">Tài liệu minh chứng</p>
            <ul className="space-y-1.5">
              {proposal.ipfsCids.map((cid) => (
                <li key={cid}>
                  <a
                    href={docHref(cid)}
                    target="_blank"
                    rel="noreferrer"
                    className="inline-flex items-center gap-1.5 break-all font-mono text-xs text-accent-text hover:underline"
                  >
                    {cid.slice(0, 40)}
                    {cid.length > 40 ? "…" : ""} <ArrowSquareOut size={12} weight="bold" />
                  </a>
                </li>
              ))}
            </ul>
          </div>
        )}

        {/* Voting actions (donors) — available while the voting window is open, even if the
            outcome already reads provisionally APPROVED/FAIL. */}
        {votingOpen && (
          <div className="mt-5 border-t border-line pt-5">
            {status !== "authenticated" ? (
              <p className="text-sm text-muted">Đăng nhập với tư cách người ủng hộ để bỏ phiếu cho lần giải ngân này.</p>
            ) : donorLoading ? (
              <p className="flex items-center gap-2 text-sm text-muted">
                <Spinner size={15} /> Đang kiểm tra điều kiện bỏ phiếu…
              </p>
            ) : !isDonor ? (
              <p className="text-sm text-muted">
                Chỉ những người đã quyên góp cho chiến dịch này mới có quyền bỏ phiếu. Hãy quyên góp
                trong giai đoạn gây quỹ để có trọng số biểu quyết.
              </p>
            ) : myVote ? (
              // Already voted — show the recorded choice instead of the buttons.
              <div
                className={`flex items-center gap-2 rounded-xl px-3 py-2.5 text-sm font-medium ${
                  myVote.isFor ? "bg-accent-soft text-accent-soft-fg" : "bg-danger-soft text-danger"
                }`}
              >
                {myVote.isFor ? (
                  <ThumbsUp size={16} weight="fill" />
                ) : (
                  <ThumbsDown size={16} weight="fill" />
                )}
                Bạn đã bỏ phiếu {myVote.isFor ? "Tán thành" : "Phản đối"} việc giải ngân này.
              </div>
            ) : awaitingVote ? (
              // Vote tx confirmed — waiting for the indexer to record it; then `myVote` resolves above.
              <p className="flex items-center gap-2 text-sm text-muted">
                <Spinner size={15} /> Đang ghi nhận phiếu bầu của bạn — giao diện sẽ tự cập nhật, không
                cần tải lại trang.
              </p>
            ) : (
              <>
                <div className="grid grid-cols-2 gap-3">
                  <Button variant="secondary" onClick={() => vote(true)}>
                    <ThumbsUp size={17} weight="bold" /> Tán thành
                  </Button>
                  <Button variant="secondary" onClick={() => vote(false)}>
                    <ThumbsDown size={17} weight="bold" /> Phản đối
                  </Button>
                </div>
                <p className="mt-2.5 text-xs text-muted">
                  Trọng số phiếu của bạn bằng với số tiền bạn đã quyên góp cho chiến dịch này.
                </p>
              </>
            )}
          </div>
        )}

        {/* Creator: execute an approved proposal. The contract resolves APPROVED early (the moment
            FOR weight reaches the threshold) and executeProposal only checks state == APPROVED — it
            does NOT require the voting window to have closed — so disbursement is available as soon
            as the proposal is approved, even before endAt. */}
        {isCreator && isActive && isApproved && (
          <div className="mt-5 border-t border-line pt-5">
            <Button onClick={execute} className="w-full" loading={awaitingExecute}>
              {!awaitingExecute && <Lightning size={17} weight="bold" />}
              {awaitingExecute ? "Đang ghi nhận giải ngân…" : "Thực thi & giải ngân"}
            </Button>
            <p className="mt-2.5 text-xs text-muted">
              {awaitingExecute
                ? "Giao dịch đã ký xong. Hệ thống đang ghi nhận trên chuỗi — nút sẽ tự cập nhật khi hoàn tất, bạn không cần tải lại trang."
                : `Đề xuất đã đạt mức duyệt${!votingClosed ? " trước hạn" : ""}. Có thể giải ngân ${usdt(proposal.amount)} vào khoản nhận của bạn ngay bây giờ.`}
            </p>
          </div>
        )}

        {/* Creator: open the next proposal once this one has resolved */}
        {isCreator && isActive && canOpenNew(proposal) && (
          <div className="mt-5 border-t border-line pt-5">
            <Button variant="secondary" onClick={() => setCreating(true)} className="w-full">
              <Plus size={17} weight="bold" /> Đề xuất chi tiêu mới
            </Button>
          </div>
        )}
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

function CreateProposal({
  campaign,
  onCancel,
}: {
  campaign: CampaignDetail;
  onCancel?: () => void;
}) {
  const address = campaign.address!;
  const toast = useToast();
  const qc = useQueryClient();
  const tx = useTxRunner();

  const [amount, setAmount] = useState("");
  const [endAt, setEndAt] = useState("");
  const [doc, setDoc] = useState("");
  const [docFile, setDocFile] = useState<File | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [done, setDone] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  // After the create tx confirms, the new proposal still needs to land in the DB-cache. Hold the
  // submit button in a spinner state and wait until the latest proposal's on-chain id exceeds the one
  // that existed before — then close the form so the panel reopens already showing it, no F5.
  const { data: currentProposal } = useCurrentProposal(address);
  const baselineIdRef = useRef<number>(-1);
  const [awaitingSync, setAwaitingSync] = useState(false);
  useEffect(() => {
    if (!awaitingSync) return;
    const latestId = currentProposal?.onChainProposalId ?? -1;
    if (latestId > baselineIdRef.current) {
      setAwaitingSync(false);
      onCancel?.();
      return;
    }
    let ticks = 0;
    const id = setInterval(() => {
      ticks += 1;
      qc.invalidateQueries({ queryKey: qk.currentProposal(address) });
      qc.invalidateQueries({ queryKey: qk.proposals(address) });
      qc.invalidateQueries({ queryKey: qk.campaign(address) });
      if (ticks >= 40) {
        // ~60s safety cap: give up waiting and reopen the panel; the reconciler will catch up.
        clearInterval(id);
        setAwaitingSync(false);
        onCancel?.();
      }
    }, 1500);
    return () => clearInterval(id);
  }, [awaitingSync, currentProposal?.onChainProposalId, address, qc, onCancel]);

  // Hold the picked spending-plan file in the browser only. It is pinned to IPFS just-in-time when
  // the creator signs to create the proposal (see submit) — so a file that's picked and then
  // abandoned never reaches IPFS. A pasted CID/URL is used as-is (already on IPFS).
  const pickDoc = (file: File) => {
    setDocFile(file);
    setDoc(""); // a picked file takes precedence over a manually pasted CID
    setFormError(null);
  };

  // Spend bounds mirror the contract: a % of fundedAmount (the raised total, frozen once ACTIVE),
  // with the min/first/subsequent percentages resolved from the campaign's charity category + fund
  // size (see withdrawPolicy). Basing this on fundedAmount + the category-aware first/subsequent split
  // is what stops a valid-looking amount from reaching MetaMask only to revert on-chain.
  const basis = BigInt(campaign.fundedAmount || campaign.fundingTarget || "0");
  // First-tranche cap applies until the first disbursement (mirrors the contract's spentAmount gate) —
  // a failed proposal spends nothing, so it doesn't consume the first-proposal allowance.
  const isFirstProposal = BigInt(campaign.spentAmount || "0") === 0n;
  const policy = withdrawPolicyFor(campaign.category, BigInt(campaign.fundingTarget || "0"));
  const minPct = policy.minPct;
  const maxPct = isFirstProposal ? policy.firstMaxPct : policy.maxPct;
  const min = (basis * minPct) / 100n;
  const max = (basis * maxPct) / 100n;

  // Live parse of the entered amount so we can flag out-of-range and disable submit before the wallet.
  const amountBaseLive = (() => {
    try {
      return amount.trim() ? BigInt(toBaseUnits(amount)) : null;
    } catch {
      return null;
    }
  })();
  const amountOutOfRange = amountBaseLive != null && (amountBaseLive < min || amountBaseLive > max);

  // Wallet datetime-local needs a value ≥ now + 24h; default to +25h, min +24h.
  const minEnd = useMemo(() => toLocalInput(Date.now() + 24 * 3600_000), []);
  const defaultEnd = useMemo(() => toLocalInput(Date.now() + 25 * 3600_000), []);

  const submit = async () => {
    setFormError(null);
    let amountBase: string;
    try {
      amountBase = toBaseUnits(amount);
    } catch (e) {
      setFormError(errorMessage(e));
      return;
    }
    const amt = BigInt(amountBase);
    if (amt < min || amt > max) {
      setFormError(
        `Số tiền phải nằm trong khoảng ${formatUsdt(min.toString())}–${formatUsdt(max.toString())} USDT ` +
          `(${minPct}–${maxPct}% số tiền đã gây quỹ${isFirstProposal ? `; đề xuất đầu tiên giới hạn ${policy.firstMaxPct}%` : ""}).`,
      );
      return;
    }
    const when = endAt || defaultEnd;
    const endIso = new Date(when).toISOString();
    if (new Date(endIso).getTime() < Date.now() + 24 * 3600_000 - 60_000) {
      setFormError("Việc bỏ phiếu phải mở trong ít nhất 24 giờ.");
      return;
    }
    let docRef = doc.trim();
    if (!docFile && !docRef) {
      setFormError("Thêm liên kết/CID IPFS hoặc chọn tệp kế hoạch chi tiêu để người ủng hộ có thể xem xét.");
      return;
    }

    // Pin the picked plan to IPFS now — at submit/sign time, not when it was picked. If this fails,
    // stop before opening the wallet so nothing is left half-done.
    if (docFile) {
      try {
        const res = await Media.upload(docFile);
        docRef = res.cid ?? res.url;
      } catch (e) {
        setFormError(errorMessage(e) || "Tải tài liệu lên IPFS thất bại.");
        return;
      }
    }

    setDone(false);
    setModalOpen(true);
    tx.reset();
    try {
      const prep = await Creator.prepareProposal(address, [docRef], amountBase, endIso);
      await tx.run({
        main: prep,
        type: "proposal",
        campaignAddress: address,
        description: `Mở một đề xuất chi tiêu để giải ngân ${formatUsdt(amountBase)} USDT cho người ủng hộ bỏ phiếu.`,
      });
      setDone(true);
      baselineIdRef.current = currentProposal?.onChainProposalId ?? -1; // pre-create id to detect the new one
      setAwaitingSync(true);
      qc.invalidateQueries({ queryKey: qk.currentProposal(address) });
      toast.success("Đã tạo đề xuất", "Người ủng hộ giờ có thể bỏ phiếu cho lần giải ngân này.");
      // The form stays open with a spinner until the new proposal is recorded; the await-sync effect
      // then closes it so the panel reopens already showing the new proposal.
    } catch (e) {
      if (!tx.error) toast.error("Không thể tạo đề xuất", errorMessage(e));
    }
  };

  return (
    <Card>
      <CardBody>
        <div className="flex items-center gap-2">
          <FileText size={18} weight="duotone" className="text-accent" />
          <h2 className="font-semibold tracking-tight text-fg">Đề xuất chi tiêu mới</h2>
        </div>
        <p className="mt-2 text-sm text-muted">
          Đề nghị giải ngân một khoản tiền để người ủng hộ bỏ phiếu. Cho phép: {formatUsdt(min.toString())}–
          {formatUsdt(max.toString())} USDT ({minPct.toString()}–{maxPct.toString()}% số tiền đã gây quỹ
          {isFirstProposal ? `; đề xuất đầu tiên giới hạn ở ${policy.firstMaxPct}%` : ""}).
        </p>

        <div className="mt-5 space-y-4">
          <label className="block">
            <span className="mb-1.5 block text-sm font-medium text-fg">Số tiền (USDT)</span>
            <input
              inputMode="decimal"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="ví dụ: 100"
              className={`w-full rounded-xl border bg-bg px-3 py-2 text-sm text-fg outline-none focus:border-line-strong ${
                amountOutOfRange ? "border-danger" : "border-line"
              }`}
            />
            {amountOutOfRange && (
              <span className="mt-1 block text-xs text-danger">
                Ngoài khoảng cho phép {formatUsdt(min.toString())}–{formatUsdt(max.toString())} USDT
                {isFirstProposal ? ` (đề xuất đầu tiên giới hạn ${policy.firstMaxPct}%)` : ""}.
              </span>
            )}
          </label>

          <label className="block">
            <span className="mb-1.5 block text-sm font-medium text-fg">Thời điểm kết thúc bỏ phiếu</span>
            <input
              type="datetime-local"
              value={endAt || defaultEnd}
              min={minEnd}
              onChange={(e) => setEndAt(e.target.value)}
              className="w-full rounded-xl border border-line bg-bg px-3 py-2 text-sm text-fg outline-none focus:border-line-strong"
            />
            <span className="mt-1 block text-xs text-muted">Phải mở trong ít nhất 24 giờ.</span>
          </label>

          <label className="block">
            <span className="mb-1.5 block text-sm font-medium text-fg">Kế hoạch chi tiêu</span>
            <div className="flex gap-2">
              <input
                value={doc}
                onChange={(e) => {
                  setDoc(e.target.value);
                  setDocFile(null);
                }}
                disabled={!!docFile}
                placeholder="Dán CID IPFS, hoặc chọn tệp →"
                className="min-w-0 flex-1 rounded-xl border border-line bg-bg px-3 py-2 text-sm text-fg outline-none focus:border-line-strong disabled:opacity-50"
              />
              <label
                title="Chọn một tài liệu (tải lên IPFS khi ký)"
                className="inline-flex shrink-0 cursor-pointer items-center gap-1.5 rounded-xl border border-line px-3 py-2 text-sm text-muted transition-colors hover:border-line-strong hover:text-fg"
              >
                <UploadSimple size={16} weight="bold" />
                <span>Chọn tệp</span>
                <input
                  type="file"
                  accept="image/jpeg,image/png,image/webp,image/gif,application/pdf"
                  className="hidden"
                  onChange={(e) => {
                    const f = e.target.files?.[0];
                    if (f) pickDoc(f);
                    e.target.value = "";
                  }}
                />
              </label>
            </div>
            {docFile ? (
              <span className="mt-1 flex items-center gap-1 text-xs text-accent-text">
                <CheckCircle size={13} weight="fill" /> Đã chọn {docFile.name} — chỉ tải lên IPFS khi
                bạn ký tạo đề xuất.
              </span>
            ) : (
              <span className="mt-1 block text-xs text-muted">
                Chọn tệp PDF/hình ảnh (chỉ tải lên IPFS khi bạn ký), hoặc dán một CID có sẵn. Được lưu
                on-chain cùng đề xuất.
              </span>
            )}
          </label>

          {formError && <p className="text-sm text-danger">{formError}</p>}

          <div className="flex gap-3">
            {onCancel && (
              <Button variant="secondary" onClick={onCancel} className="flex-1" disabled={awaitingSync}>
                Hủy
              </Button>
            )}
            <Button onClick={submit} className="flex-1" loading={awaitingSync} disabled={awaitingSync || amountOutOfRange}>
              {!awaitingSync && <Plus size={17} weight="bold" />}
              {awaitingSync ? "Đang ghi nhận đề xuất…" : "Tạo đề xuất"}
            </Button>
          </div>
          {awaitingSync && (
            <p className="mt-2.5 text-xs text-muted">
              Giao dịch đã ký xong. Đang ghi nhận đề xuất — màn hình sẽ tự mở lại khi hoàn tất, bạn
              không cần tải lại trang.
            </p>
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

/** Format an epoch ms as a `datetime-local` value (local time, no seconds). */
function toLocalInput(ms: number): string {
  const d = new Date(ms);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(
    d.getMinutes(),
  )}`;
}
