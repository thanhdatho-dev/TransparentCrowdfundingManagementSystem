import { Link, useParams, useNavigate } from "react-router-dom";
import {
  CaretLeft,
  Scales,
  Clock,
  Check,
  X,
  FilePdf,
  FileImage,
  ArrowSquareOut,
  Paperclip,
} from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Badge } from "@/components/ui/Badge";
import { ErrorState, Loading } from "@/components/ui/States";
import { useToast } from "@/components/ui/Toast";
import { useAppeal, useInvalidateAdmin, useResolveAppeal } from "@/hooks/queries";
import { APPEAL_STATUS_LABEL, APPEAL_STATUS_TONE } from "@/lib/constants";
import { errorMessage } from "@/lib/api";
import { formatDateTime, shortAddress, timeUntil } from "@/lib/format";

const isPdf = (url: string) => /\.pdf$/i.test(url.split("?")[0]);
const fileLabel = (url: string) => {
  const clean = url.split("?")[0].replace(/\/$/, "");
  return clean.substring(clean.lastIndexOf("/") + 1) || url;
};

export function AppealDetail() {
  const { id } = useParams();
  const navigate = useNavigate();
  const toast = useToast();
  const invalidate = useInvalidateAdmin();
  const { data: a, isLoading, isError, error, refetch } = useAppeal(id);
  const resolve = useResolveAppeal();

  if (isLoading) return <Loading className="min-h-[50dvh]" />;
  if (isError || !a) return <ErrorState error={error} onRetry={() => void refetch()} />;

  const overdue = a.appealDeadline != null && new Date(a.appealDeadline).getTime() < Date.now();
  const pending = a.status === "SUBMITTED";

  const decide = async (accept: boolean) => {
    try {
      await resolve.mutateAsync({ id: a.id, accept });
      toast.success(
        accept
          ? "Đã chấp nhận kháng nghị — chiến dịch được khôi phục. Đã thông báo cho chủ chiến dịch."
          : "Đã từ chối kháng nghị. Đã thông báo cho chủ chiến dịch.",
      );
      invalidate();
      // Accepting restores the campaign — nothing left to do here, so return to the dashboard.
      if (accept) navigate("/");
    } catch (e) {
      toast.error(errorMessage(e));
    }
  };

  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <Link to="/appeals" className="inline-flex items-center gap-1 text-sm text-muted hover:text-fg">
        <CaretLeft className="size-4" /> Quay lại kháng nghị
      </Link>

      <div className="flex flex-wrap items-center gap-2">
        <Scales weight="duotone" className="size-6 text-accent-text" />
        <h1 className="text-2xl font-semibold text-fg">Kháng nghị</h1>
        <Badge tone={APPEAL_STATUS_TONE[a.status] ?? "neutral"}>
          {APPEAL_STATUS_LABEL[a.status] ?? a.status}
        </Badge>
        {a.appealDeadline && (
          <span className={`inline-flex items-center gap-1 text-sm ${overdue ? "text-danger" : "text-muted"}`}>
            <Clock className="size-4" />
            {overdue ? "đã quá hạn" : `đóng ${timeUntil(a.appealDeadline)}`}
          </span>
        )}
      </div>

      {/* Campaign context */}
      <Card>
        <CardBody className="space-y-3">
          <div>
            <h2 className="text-sm font-medium text-muted">Chiến dịch</h2>
            <p className="mt-1 text-fg">{a.campaignTitle || "Chiến dịch chưa có tiêu đề"}</p>
          </div>
          <div className="grid gap-3 border-t border-line pt-3 text-sm sm:grid-cols-2">
            <Row label="Chủ chiến dịch" value={shortAddress(a.creatorWalletAddress)} mono />
            <Row label="Đã gửi" value={formatDateTime(a.createdAt)} />
            {a.campaignAddress && <Row label="Địa chỉ" value={shortAddress(a.campaignAddress)} mono />}
          </div>
          <div className="border-t border-line pt-3">
            <Link
              to={`/reports/campaign/${a.campaignId}`}
              className="inline-flex items-center gap-1 text-sm font-medium text-accent-text hover:underline"
            >
              Xem báo cáo &amp; thao tác kiểm duyệt <ArrowSquareOut className="size-4" />
            </Link>
          </div>
        </CardBody>
      </Card>

      {/* The appeal itself */}
      <Card>
        <CardBody className="space-y-4">
          <div>
            <h2 className="text-sm font-medium text-muted">Kháng nghị của chủ chiến dịch</h2>
            <p className="mt-1 whitespace-pre-wrap text-fg [overflow-wrap:anywhere]">{a.content}</p>
          </div>

          <div className="border-t border-line pt-4">
            <h2 className="flex items-center gap-1.5 text-sm font-medium text-muted">
              <Paperclip className="size-4" /> Tài liệu minh chứng ({a.documents.length})
            </h2>
            {a.documents.length === 0 ? (
              <p className="mt-1 text-sm text-muted">Không có tài liệu nào được đính kèm.</p>
            ) : (
              <ul className="mt-2 space-y-2">
                {a.documents.map((url) => {
                  const Icon = isPdf(url) ? FilePdf : FileImage;
                  return (
                    <li key={url}>
                      <a
                        href={url}
                        target="_blank"
                        rel="noreferrer"
                        className="flex items-center gap-2.5 rounded-lg border border-line bg-surface-2 px-3 py-2 text-sm text-accent-text transition-colors hover:border-line-strong"
                      >
                        <Icon weight="duotone" className="size-5 shrink-0 text-muted" />
                        <span className="min-w-0 flex-1 truncate [overflow-wrap:anywhere]">
                          {fileLabel(url)}
                        </span>
                        <ArrowSquareOut className="size-4 shrink-0" />
                      </a>
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        </CardBody>
      </Card>

      {/* Decision */}
      <Card>
        <CardBody className="space-y-3">
          <h2 className="text-sm font-medium text-muted">Quyết định</h2>
          {pending ? (
            <>
              <p className="text-sm text-muted">
                Chấp nhận sẽ khôi phục chiến dịch (xóa trạng thái kiểm duyệt). Từ chối sẽ giữ chiến dịch
                trong diện kháng nghị để bạn có thể cấm hoặc tạm ẩn. Dù chọn cách nào, chủ chiến dịch đều được thông báo.
              </p>
              <div className="flex flex-wrap gap-2">
                <Button disabled={resolve.isPending} onClick={() => void decide(true)}>
                  <Check className="size-4" /> Chấp nhận &amp; khôi phục
                </Button>
                <Button variant="secondary" disabled={resolve.isPending} onClick={() => void decide(false)}>
                  <X className="size-4" /> Từ chối
                </Button>
              </div>
            </>
          ) : (
            <p className="text-sm text-muted">
              Kháng nghị này đã được {APPEAL_STATUS_LABEL[a.status] ?? a.status}.
            </p>
          )}
        </CardBody>
      </Card>
    </div>
  );
}

function Row({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div className="flex items-center justify-between gap-3">
      <span className="text-muted">{label}</span>
      <span className={mono ? "font-mono text-fg" : "text-fg"}>{value}</span>
    </div>
  );
}
