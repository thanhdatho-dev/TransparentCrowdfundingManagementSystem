import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { CaretLeft, Check, X } from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Modal } from "@/components/ui/Modal";
import { ErrorState, Loading } from "@/components/ui/States";
import { useToast } from "@/components/ui/Toast";
import { StatusBadge, ModerationBadge } from "@/components/StatusBadges";
import { ModerationActions } from "@/components/ModerationActions";
import {
  useApprove,
  useInvalidateAdmin,
  useReject,
  useReview,
} from "@/hooks/queries";
import { CATEGORY_LABEL } from "@/lib/constants";
import { errorMessage } from "@/lib/api";
import { formatDate, shortAddress, usdt } from "@/lib/format";

export function CampaignReview() {
  const { id } = useParams();
  const navigate = useNavigate();
  const toast = useToast();
  const invalidate = useInvalidateAdmin();
  const { data: c, isLoading, isError, error, refetch } = useReview(id);

  const approve = useApprove();
  const reject = useReject();
  const [rejecting, setRejecting] = useState(false);
  const [reason, setReason] = useState("");

  if (isLoading) return <Loading className="min-h-[50dvh]" />;
  if (isError || !c) return <ErrorState error={error} onRetry={() => void refetch()} />;

  const isPending = c.web2Status === "PENDING";

  const onApprove = async () => {
    try {
      await approve.mutateAsync(c.id);
      toast.success("Đã phê duyệt chiến dịch — chủ chiến dịch giờ có thể phát hành on-chain.");
      invalidate();
      navigate("/queue");
    } catch (e) {
      toast.error(errorMessage(e));
    }
  };

  const onReject = async () => {
    if (reason.trim().length < 3) {
      toast.error("Vui lòng nhập lý do từ chối.");
      return;
    }
    try {
      await reject.mutateAsync({ id: c.id, reason: reason.trim() });
      toast.success("Đã từ chối chiến dịch.");
      invalidate();
      navigate("/queue");
    } catch (e) {
      toast.error(errorMessage(e));
    }
  };

  return (
    <div className="space-y-6">
      <Link to="/queue" className="inline-flex items-center gap-1 text-sm text-muted hover:text-fg">
        <CaretLeft className="size-4" /> Quay lại danh sách
      </Link>

      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-center gap-2">
            <h1 className="text-2xl font-semibold text-fg">{c.title}</h1>
            <StatusBadge status={c.status} />
            <ModerationBadge status={c.moderationStatus} />
          </div>
          <p className="mt-1 text-sm text-muted">
            {CATEGORY_LABEL[c.category] ?? c.category} · bởi{" "}
            <span className="font-mono">{shortAddress(c.creatorWalletAddress)}</span>
          </p>
        </div>

        {isPending && (
          <div className="flex gap-2">
            <Button variant="secondary" onClick={() => setRejecting(true)} disabled={approve.isPending}>
              <X className="size-4" /> Từ chối
            </Button>
            <Button onClick={() => void onApprove()} loading={approve.isPending}>
              <Check className="size-4" /> Phê duyệt
            </Button>
          </div>
        )}
      </div>

      {c.images.length > 0 && (
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
          {c.images.map((src) => (
            <img
              key={src}
              src={src}
              alt=""
              className="aspect-video w-full rounded-xl border border-line object-cover"
            />
          ))}
        </div>
      )}

      <Card>
        <CardBody className="space-y-1">
          <h2 className="text-sm font-medium text-muted">Câu chuyện</h2>
          <p className="whitespace-pre-wrap text-fg">{c.description}</p>
        </CardBody>
      </Card>

      <div className="grid gap-4 sm:grid-cols-2">
        <Card>
          <CardBody className="space-y-3">
            <h2 className="text-sm font-medium text-muted">Gây quỹ</h2>
            <Row label="Mục tiêu" value={usdt(c.fundingTarget)} />
            <Row label="Đã quyên góp" value={usdt(c.fundedAmount)} />
            <Row label="Đã chi" value={usdt(c.spentAmount)} />
            <Row label="Người ủng hộ" value={String(c.donorCount)} />
            <Row label="Kết thúc" value={formatDate(c.endAt)} />
          </CardBody>
        </Card>
        <Card>
          <CardBody className="space-y-3">
            <h2 className="text-sm font-medium text-muted">On-chain</h2>
            <Row
              label="Địa chỉ"
              value={c.address ? shortAddress(c.address) : "chưa phát hành"}
              mono
            />
            <Row label="Trạng thái chain" value={c.state} />
            <Row label="Ngưỡng biểu quyết" value={`${c.quorumPercent}%`} />
            <Row label="Đề xuất chi tiêu" value={String(c.proposalCount)} />
            <Row label="Đã phát hành" value={formatDate(c.publishedAt)} />
          </CardBody>
        </Card>
      </div>

      <Card>
        <CardBody className="space-y-3">
          <h2 className="text-sm font-medium text-muted">Kiểm duyệt</h2>
          <ModerationActions address={c.address} moderationStatus={c.moderationStatus} />
        </CardBody>
      </Card>

      <Modal open={rejecting} onClose={() => setRejecting(false)} title="Từ chối chiến dịch">
        <label htmlFor="reason" className="mb-2 block text-sm font-medium text-fg">
          Lý do
        </label>
        <textarea
          id="reason"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          rows={4}
          className="w-full rounded-xl border border-line bg-bg p-3 text-sm text-fg outline-none focus:border-line-strong"
          placeholder="Nêu rõ những gì chủ chiến dịch cần sửa."
        />
        <p className="mt-1 text-xs text-muted">Được chia sẻ với chủ chiến dịch để họ chỉnh sửa và gửi lại.</p>
        <div className="mt-4 flex justify-end gap-2">
          <Button variant="ghost" size="sm" onClick={() => setRejecting(false)}>
            Hủy
          </Button>
          <Button variant="danger" size="sm" loading={reject.isPending} onClick={() => void onReject()}>
            Từ chối chiến dịch
          </Button>
        </div>
      </Modal>
    </div>
  );
}

function Row({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div className="flex items-center justify-between gap-4 text-sm">
      <span className="text-muted">{label}</span>
      <span className={mono ? "font-mono text-fg" : "text-fg tnum"}>{value}</span>
    </div>
  );
}
