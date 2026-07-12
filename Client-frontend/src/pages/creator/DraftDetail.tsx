import { useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useAccount, usePublicClient } from "wagmi";
import { parseEventLogs } from "viem";
import { useQueryClient } from "@tanstack/react-query";
import {
  CaretLeft,
  PaperPlaneTilt,
  RocketLaunch,
  CheckCircle,
  ClockCountdown,
  ArrowSquareOut,
  Trash,
  Coins,
  Warning,
} from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { Card, CardBody } from "@/components/ui/Card";
import { Button, ButtonLink } from "@/components/ui/Button";
import { Input, Textarea, Select } from "@/components/ui/Field";
import { Modal } from "@/components/ui/Modal";
import { Loading, ErrorState, Spinner } from "@/components/ui/States";
import { MediaUpload } from "@/components/media/MediaUpload";
import { Web2Badge } from "@/components/campaign/badges";
import { TxModal } from "@/components/campaign/TxModal";
import { EmailVerifyDialog } from "@/components/auth/EmailVerifyDialog";
import { useCampaign, qk } from "@/hooks/queries";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { useTxRunner } from "@/hooks/useTxRunner";
import { Creator, Dev } from "@/lib/endpoints";
import { errorCode, errorMessage } from "@/lib/api";
import { toBaseUnits, formatUsdt, usdt } from "@/lib/format";
import { useUsdtBalance } from "@/hooks/useUsdtBalance";
import { CATEGORIES, CHAIN_ID, SUPPORTED_CHAIN_IDS, chainNameFor, explorerFor } from "@/lib/constants";
import type { CampaignDetail } from "@/lib/types";

// Emitted by the factory on publish (backend 0.4). The clone address is the first
// indexed topic, so we decode it directly from the publish tx receipt.
const CAMPAIGN_PUBLISHED_ABI = [
  {
    type: "event",
    name: "CampaignPublished",
    inputs: [
      { name: "campaign", type: "address", indexed: true },
      { name: "creator", type: "address", indexed: true },
      { name: "fundingTarget", type: "uint256", indexed: false },
      { name: "category", type: "uint8", indexed: false },
    ],
  },
] as const;

function isoToLocalInput(iso: string | null): string {
  if (!iso) return "";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "";
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export function DraftDetail() {
  const { id = "" } = useParams();
  const { data: campaign, isLoading, isError, error, refetch } = useCampaign(id);

  if (isLoading) return <Loading label="Đang tải chiến dịch" />;
  if (isError) {
    const notFound = errorCode(error) === "NOT_FOUND" || errorCode(error) === "CAMPAIGN_NOT_FOUND";
    return (
      <Container className="py-16">
        <BackLink />
        <ErrorState
          message={notFound ? "Không tìm thấy bản nháp này." : errorMessage(error)}
          onRetry={notFound ? undefined : () => refetch()}
          className="mt-6"
        />
      </Container>
    );
  }
  if (!campaign) return null;

  // Published campaigns live on the public page.
  if (campaign.web2Status === "PUBLISHED" && campaign.address) {
    return (
      <Container className="py-16">
        <BackLink />
        <Card className="mx-auto mt-6 max-w-lg">
          <CardBody className="flex flex-col items-center py-10 text-center">
            <CheckCircle size={44} weight="fill" className="text-accent" />
            <h1 className="mt-4 text-xl font-semibold text-fg">Chiến dịch này đang hoạt động</h1>
            <p className="mt-1.5 text-muted">Chiến dịch đã được phát hành on-chain và đang nhận quyên góp.</p>
            <ButtonLink to={`/campaigns/${campaign.address}`} className="mt-6">
              Xem chiến dịch
            </ButtonLink>
          </CardBody>
        </Card>
      </Container>
    );
  }

  return (
    <Container className="py-10 sm:py-12">
      <BackLink />
      <div className="mt-6 grid gap-8 lg:grid-cols-[1.5fr_1fr]">
        <DraftEditor campaign={campaign} onSaved={() => refetch()} />
        <LifecyclePanel campaign={campaign} onChanged={() => refetch()} />
      </div>
    </Container>
  );
}

function DraftEditor({ campaign, onSaved }: { campaign: CampaignDetail; onSaved: () => void }) {
  const toast = useToast();
  const editable = campaign.web2Status === "DRAFT" || campaign.web2Status === "REJECTED";

  const [form, setForm] = useState({
    title: campaign.title,
    description: campaign.description,
    category: campaign.category,
    fundingTarget: formatUsdt(campaign.fundingTarget),
    endAt: isoToLocalInput(campaign.endAt),
    imageUrls: campaign.images ?? [],
    chainId: SUPPORTED_CHAIN_IDS.includes(campaign.chainId) ? campaign.chainId : CHAIN_ID,
  });
  const [saving, setSaving] = useState(false);

  const save = async () => {
    setSaving(true);
    try {
      await Creator.updateDraft(campaign.id, {
        title: form.title.trim(),
        description: form.description.trim(),
        category: form.category,
        fundingTarget: toBaseUnits(form.fundingTarget || "0"),
        endAt: form.endAt ? new Date(form.endAt).toISOString() : undefined,
        imageUrls: form.imageUrls,
        chainId: form.chainId,
      });
      toast.success("Đã lưu bản nháp");
      onSaved();
    } catch (e) {
      toast.error("Không thể lưu", errorMessage(e));
    } finally {
      setSaving(false);
    }
  };

  if (!editable) {
    // Read-only view for PENDING/VERIFIED.
    return (
      <div>
        <h1 className="text-2xl font-semibold tracking-tight text-fg">{campaign.title}</h1>
        <p className="mt-4 whitespace-pre-line leading-relaxed text-muted [overflow-wrap:anywhere]">
          {campaign.description}
        </p>
      </div>
    );
  }

  return (
    <form
      className="space-y-5"
      onSubmit={(e) => {
        e.preventDefault();
        save();
      }}
    >
      <h1 className="text-2xl font-semibold tracking-tight text-fg">Chỉnh sửa chiến dịch</h1>
      <Input
        label="Tiêu đề chiến dịch"
        value={form.title}
        onChange={(e) => setForm({ ...form, title: e.target.value })}
        maxLength={120}
      />
      <Textarea
        label="Câu chuyện"
        rows={7}
        value={form.description}
        onChange={(e) => setForm({ ...form, description: e.target.value })}
      />
      <div className="grid gap-5 sm:grid-cols-2">
        <Select
          label="Danh mục"
          value={form.category}
          onChange={(e) => setForm({ ...form, category: e.target.value })}
        >
          {CATEGORIES.map((c) => (
            <option key={c.code} value={c.code}>
              {c.label}
            </option>
          ))}
        </Select>
        <Input
          label="Mục tiêu gây quỹ"
          inputMode="decimal"
          suffix="USDT"
          value={form.fundingTarget}
          onChange={(e) => setForm({ ...form, fundingTarget: e.target.value })}
        />
      </div>
      <Input
        label="Hạn gây quỹ"
        type="datetime-local"
        value={form.endAt}
        onChange={(e) => setForm({ ...form, endAt: e.target.value })}
      />
      <Select
        label="Mạng lưới nhận quyên góp"
        value={String(form.chainId)}
        onChange={(e) => setForm({ ...form, chainId: Number(e.target.value) })}
        helper="Mạng blockchain nơi chiến dịch sẽ nhận USDT khi phát hành."
      >
        {SUPPORTED_CHAIN_IDS.map((id) => (
          <option key={id} value={id}>
            {chainNameFor(id)}
          </option>
        ))}
      </Select>
      <div>
        <p className="mb-2 text-sm font-medium text-fg">Hình ảnh</p>
        <MediaUpload urls={form.imageUrls} onChange={(urls) => setForm({ ...form, imageUrls: urls })} />
      </div>
      <div className="flex justify-end">
        <Button type="submit" variant="secondary" loading={saving}>
          Lưu thay đổi
        </Button>
      </div>
    </form>
  );
}

function LifecyclePanel({
  campaign,
  onChanged,
}: {
  campaign: CampaignDetail;
  onChanged: () => void;
}) {
  const status = campaign.web2Status;

  return (
    <aside className="space-y-4 lg:sticky lg:top-20 lg:self-start">
      <Card>
        <CardBody>
          <div className="flex items-center justify-between">
            <h2 className="font-semibold tracking-tight text-fg">Trạng thái</h2>
            <Web2Badge status={status} />
          </div>

          {SUPPORTED_CHAIN_IDS.includes(campaign.chainId) && (
            <div className="mt-3 flex items-center justify-between border-b border-line pb-3 text-sm">
              <span className="text-muted">Mạng lưới nhận quyên góp</span>
              <span className="inline-flex items-center gap-1.5 font-medium text-fg">
                <span className="size-1.5 rounded-full bg-accent" />
                {chainNameFor(campaign.chainId)}
              </span>
            </div>
          )}

          {status === "DRAFT" && <SubmitStep campaign={campaign} onChanged={onChanged} />}
          {status === "REJECTED" && (
            <>
              <p className="mt-3 rounded-xl bg-danger-soft p-3 text-sm text-danger">
                Chiến dịch này cần được chỉnh sửa trước khi có thể hoạt động. Hãy cập nhật rồi gửi lại.
              </p>
              <SubmitStep campaign={campaign} onChanged={onChanged} />
            </>
          )}
          {status === "PENDING" && (
            <div className="mt-3 flex items-start gap-2.5 text-sm text-muted">
              <ClockCountdown size={20} weight="duotone" className="mt-0.5 shrink-0 text-warn" />
              <p>Người kiểm duyệt đang xem xét chiến dịch của bạn. Bạn có thể phát hành sau khi được duyệt.</p>
            </div>
          )}
          {status === "VERIFIED" && <PublishStep campaign={campaign} onChanged={onChanged} />}
        </CardBody>
      </Card>

      {/* A draft that hasn't been published on-chain can be discarded entirely. */}
      <DeleteDraftSection campaign={campaign} />
    </aside>
  );
}

function DeleteDraftSection({ campaign }: { campaign: CampaignDetail }) {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const toast = useToast();
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [deleting, setDeleting] = useState(false);

  const remove = async () => {
    setDeleting(true);
    try {
      await Creator.deleteDraft(campaign.id);
      // Drop this draft from any cached "my campaigns" page so the list reflects it immediately.
      qc.invalidateQueries({ queryKey: ["mine"] });
      toast.success("Đã xóa bản nháp", "Chiến dịch đã được gỡ khỏi danh sách của bạn.");
      navigate("/creator");
    } catch (e) {
      toast.error("Không thể xóa", errorMessage(e));
      setDeleting(false);
    }
  };

  return (
    <Card>
      <CardBody>
        <h2 className="font-semibold tracking-tight text-fg">Xóa bản nháp</h2>
        <p className="mt-1.5 text-sm text-muted">
          Nếu bạn không còn muốn tạo chiến dịch này, có thể xóa hẳn bản nháp. Thao tác này không thể
          hoàn tác.
        </p>
        <Button
          variant="secondary"
          className="mt-4 text-danger"
          fullWidth
          onClick={() => setConfirmOpen(true)}
        >
          <Trash size={17} weight="bold" /> Xóa bản nháp
        </Button>
      </CardBody>

      <Modal open={confirmOpen} onClose={() => setConfirmOpen(false)} title="Xóa bản nháp này?">
        <p className="text-sm text-muted">
          Bản nháp <span className="font-medium text-fg">"{campaign.title}"</span> sẽ bị xóa vĩnh
          viễn. Bạn không thể hoàn tác.
        </p>
        <div className="mt-6 flex justify-end gap-3">
          <Button variant="secondary" onClick={() => setConfirmOpen(false)} disabled={deleting}>
            Hủy
          </Button>
          <Button className="bg-danger text-white hover:bg-danger/90" loading={deleting} onClick={remove}>
            <Trash size={16} weight="bold" /> Xóa vĩnh viễn
          </Button>
        </div>
      </Modal>
    </Card>
  );
}

function SubmitStep({ campaign, onChanged }: { campaign: CampaignDetail; onChanged: () => void }) {
  const { emailVerified } = useAuth();
  const toast = useToast();
  const [submitting, setSubmitting] = useState(false);
  const [emailOpen, setEmailOpen] = useState(false);

  const submit = async () => {
    if (!emailVerified) {
      setEmailOpen(true);
      return;
    }
    setSubmitting(true);
    try {
      await Creator.submitDraft(campaign.id);
      toast.success("Đã gửi duyệt", "Chúng tôi sẽ xem xét chiến dịch của bạn trong thời gian sớm.");
      onChanged();
    } catch (e) {
      if (errorCode(e) === "FORBIDDEN") setEmailOpen(true);
      else toast.error("Không thể gửi", errorMessage(e));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="mt-4">
      <p className="text-sm text-muted">
        Khi câu chuyện của bạn đã sẵn sàng, hãy gửi để được kiểm duyệt nhanh trước khi phát hành.
      </p>
      {!emailVerified && (
        <p className="mt-2 text-xs text-warn">Cần email đã xác minh.</p>
      )}
      <Button className="mt-4" fullWidth loading={submitting} onClick={submit}>
        <PaperPlaneTilt size={17} weight="bold" /> Gửi duyệt
      </Button>

      <EmailVerifyDialog
        open={emailOpen}
        onClose={() => setEmailOpen(false)}
        onVerified={() => {
          // token now carries email_verified; let the user press submit again
          toast.info("Email đã xác minh", "Nhấn gửi để gửi chiến dịch của bạn đi duyệt.");
        }}
      />
    </div>
  );
}

function PublishStep({ campaign, onChanged }: { campaign: CampaignDetail; onChanged: () => void }) {
  const navigate = useNavigate();
  const toast = useToast();
  const qc = useQueryClient();
  const tx = useTxRunner();
  const publicClient = usePublicClient();
  const { address, chainId: walletChainId } = useAccount();

  // Publish to the network the creator chose for the campaign (campaign.chainId). tx.run prompts the
  // wallet to switch to it. Fall back to the wallet's / build's chain only for legacy drafts that
  // predate the chooser (chainId 0).
  const publishChainId = SUPPORTED_CHAIN_IDS.includes(campaign.chainId)
    ? campaign.chainId
    : walletChainId && SUPPORTED_CHAIN_IDS.includes(walletChainId)
      ? walletChainId
      : CHAIN_ID;

  const [modalOpen, setModalOpen] = useState(false);
  const [done, setDone] = useState(false);
  const [allowanceNote, setAllowanceNote] = useState<string | null>(null);
  const [requiredFee, setRequiredFee] = useState<string | null>(null);
  const [linkAddr, setLinkAddr] = useState("");
  const [publishedHash, setPublishedHash] = useState<string | null>(null);
  const [linking, setLinking] = useState(false);
  // Only surfaced as a fallback when the clone address can't be auto-detected/linked from the receipt.
  const [needsManual, setNeedsManual] = useState(false);
  const [faucetBusy, setFaucetBusy] = useState(false);

  // The creator's USDT balance on the target chain — they must hold the 5% deposit fee, which
  // publishCampaign pulls via transferFrom. With 0 balance the publish tx reverts on-chain.
  const { balance, refetch: refetchBalance } = useUsdtBalance(address, publishChainId);
  const insufficientFee =
    requiredFee != null && balance != null && BigInt(balance) < BigInt(requiredFee);

  // Dev faucet: mint test USDT to the creator so they can cover the publish deposit fee.
  const getTestUsdt = async () => {
    if (!address) return;
    setFaucetBusy(true);
    try {
      const r = await Dev.faucet(address, undefined, publishChainId);
      toast.success(
        "Đang mint USDT thử nghiệm",
        `~${r.mintedUsdt.toLocaleString()} USDT đang được chuyển — đợi ~15s để xác nhận rồi phát hành.`,
      );
      window.setTimeout(() => void refetchBalance(), 12_000);
      window.setTimeout(() => void refetchBalance(), 25_000);
    } catch (e) {
      toast.error("Lấy USDT thất bại", errorMessage(e));
    } finally {
      setFaucetBusy(false);
    }
  };

  // Surface the 5% fee approval status up front (on the target chain).
  useEffect(() => {
    let active = true;
    Creator.publishAllowance(campaign.id, publishChainId)
      .then((a) => {
        if (!active) return;
        setRequiredFee(a.required);
        setAllowanceNote(
          a.needsApproval
            ? `Phát hành sẽ thu phí nền tảng ${formatUsdt(a.required)} USDT. Bạn sẽ cho phép chi tiêu trước.`
            : "Phí đã được cho phép chi tiêu. Chỉ cần một giao dịch để phát hành.",
        );
      })
      .catch(() => {});
    return () => {
      active = false;
    };
  }, [campaign.id, publishChainId]);

  // Decode the new clone address from the CampaignPublished event in the receipt.
  const detectClone = async (hash: `0x${string}`): Promise<string | null> => {
    if (!publicClient) return null;
    try {
      const receipt = await publicClient.getTransactionReceipt({ hash });
      const events = parseEventLogs({
        abi: CAMPAIGN_PUBLISHED_ABI,
        eventName: "CampaignPublished",
        logs: receipt.logs,
      });
      return events[0]?.args.campaign ?? null;
    } catch {
      return null;
    }
  };

  // Link the freshly-published clone to the draft. Returns true on success (then we navigate away).
  const linkClone = async (addr: string): Promise<boolean> => {
    setLinking(true);
    try {
      await Creator.link(campaign.id, addr, publishChainId);
      qc.invalidateQueries({ queryKey: qk.campaign(campaign.id) });
      toast.success("Đã liên kết chiến dịch", "Chiến dịch của bạn đã hoạt động.");
      onChanged();
      navigate(`/campaigns/${addr}`);
      return true;
    } catch (e) {
      toast.error("Không thể liên kết", errorMessage(e));
      return false;
    } finally {
      setLinking(false);
    }
  };

  const publish = async () => {
    setDone(false);
    setModalOpen(true);
    tx.reset();
    try {
      const prep = await Creator.preparePublish(campaign.id, publishChainId);
      const hash = await tx.run({
        approve: prep.approve,
        main: prep.transaction,
        type: "publish",
        description: `Phát hành "${campaign.title}" on-chain. Bạn sẽ cho phép chi tiêu phí đặt cọc nền tảng 5%, sau đó bản sao chiến dịch được tạo và bắt đầu nhận quyên góp.`,
      });
      // Tx confirmed. Skip the modal's success screen — dim the page with a spinner (via the early
      // return below) while we auto-detect the clone and link it, then navigate straight to the campaign.
      setPublishedHash(hash);

      const clone = await detectClone(hash);
      if (clone) {
        setLinkAddr(clone);
        const ok = await linkClone(clone); // navigates to the campaign on success
        if (!ok) setNeedsManual(true); // linking failed → let the creator retry/confirm manually
      } else {
        // Couldn't decode the event (e.g. RPC hiccup) → fall back to manual entry.
        setNeedsManual(true);
        toast.success("Đã phát hành on-chain", "Xác nhận địa chỉ chiến dịch để hoàn tất.");
      }
    } catch (e) {
      if (!tx.error) toast.error("Phát hành thất bại", errorMessage(e));
    }
  };

  const linkManual = async () => {
    if (!/^0x[a-fA-F0-9]{40}$/.test(linkAddr.trim())) {
      toast.error("Địa chỉ không hợp lệ", "Hãy dán địa chỉ smart contract chiến dịch đã triển khai.");
      return;
    }
    await linkClone(linkAddr.trim());
  };

  // After a successful publish: dim the whole page with a spinner while the backend links the clone,
  // then navigate straight to the campaign. Only drop to the manual form if auto-linking failed.
  if (publishedHash && !needsManual) {
    return (
      <div className="fixed inset-0 z-[70] flex items-center justify-center bg-zinc-950/60 backdrop-blur-sm">
        <Spinner size={48} />
      </div>
    );
  }

  if (publishedHash) {
    return (
      <div className="mt-4">
        <div className="flex items-start gap-2.5 rounded-xl bg-warn-soft p-3 text-sm text-warn">
          <Warning size={18} weight="fill" className="mt-0.5 shrink-0" />
          <p>Đã phát hành, nhưng chưa tự gắn được địa chỉ. Hãy xác nhận địa chỉ smart contract để hoàn tất.</p>
        </div>
        <Input
          className="mt-4 font-mono"
          label="Địa chỉ smart contract chiến dịch"
          placeholder="0x..."
          value={linkAddr}
          onChange={(e) => setLinkAddr(e.target.value)}
          helper={
            linkAddr ? "Tự động phát hiện từ giao dịch của bạn. Hãy kiểm tra lại cho đúng." : undefined
          }
        />
        <a
          href={`${explorerFor(publishChainId)}/tx/${publishedHash}`}
          target="_blank"
          rel="noreferrer"
          className="mt-2 inline-flex items-center gap-1 text-xs text-accent-text hover:underline"
        >
          Tìm địa chỉ trên block explorer <ArrowSquareOut size={12} weight="bold" />
        </a>
        <Button className="mt-4" fullWidth loading={linking} onClick={linkManual}>
          Hoàn tất và đưa vào hoạt động
        </Button>
      </div>
    );
  }

  return (
    <div className="mt-4">
      <div className="flex items-start gap-2.5 text-sm text-muted">
        <CheckCircle size={20} weight="fill" className="mt-0.5 shrink-0 text-accent" />
        <p>Đã duyệt. Phát hành on-chain để triển khai smart contract chiến dịch và mở gây quỹ.</p>
      </div>
      {allowanceNote && <p className="mt-3 text-xs text-muted">{allowanceNote}</p>}

      {/* Creator must hold the 5% deposit fee — publishCampaign pulls it via transferFrom, so an
          empty balance reverts the publish tx. Surface the balance + a dev faucet to top up. */}
      <div className="mt-3 flex items-center justify-between rounded-xl bg-surface-2 px-3 py-2 text-sm">
        <span className="inline-flex items-center gap-1.5 text-muted">
          <Coins size={15} weight="bold" /> Số dư của bạn
        </span>
        <span className="font-mono font-medium text-fg tnum">
          {balance != null ? `${usdt(balance)} USDT` : "…"}
        </span>
      </div>
      {insufficientFee && (
        <p className="mt-2 flex items-start gap-1.5 text-xs text-warn">
          <Warning size={14} weight="fill" className="mt-0.5 shrink-0" />
          Số dư USDT không đủ để trả phí đặt cọc {requiredFee ? formatUsdt(requiredFee) : ""} USDT — giao
          dịch phát hành sẽ bị hoàn tác. Hãy nạp thêm USDT trước.
        </p>
      )}

      <Button className="mt-4" fullWidth onClick={publish} disabled={insufficientFee}>
        <RocketLaunch size={17} weight="bold" /> Phát hành on-chain
      </Button>

      {import.meta.env.DEV && (
        <button
          type="button"
          onClick={getTestUsdt}
          disabled={faucetBusy}
          className="mt-3 inline-flex items-center gap-1.5 text-xs font-medium text-accent-text hover:underline disabled:opacity-50"
        >
          <Coins size={14} weight="bold" />
          {faucetBusy ? "Đang mint USDT thử nghiệm…" : "Cần USDT để trả phí? Lấy ngay (dev)"}
        </button>
      )}

      <TxModal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        phase={tx.phase}
        phaseLabel={tx.phaseLabel}
        description={tx.description}
        chainId={publishChainId}
        error={tx.error}
        done={done}
        busy={tx.busy}
      />
    </div>
  );
}

function BackLink() {
  return (
    <Link
      to="/creator"
      className="inline-flex items-center gap-1.5 text-sm font-medium text-muted transition-colors hover:text-fg"
    >
      <CaretLeft size={15} weight="bold" /> Chiến dịch của tôi
    </Link>
  );
}
