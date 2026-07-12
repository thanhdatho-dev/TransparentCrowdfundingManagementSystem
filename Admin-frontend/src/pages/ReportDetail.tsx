import { Link, useParams } from "react-router-dom";
import { CaretLeft, ArrowSquareOut, Flag, FilePdf, FileImage, Paperclip } from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Badge } from "@/components/ui/Badge";
import { ErrorState, Loading } from "@/components/ui/States";
import { useToast } from "@/components/ui/Toast";
import { useInvalidateAdmin, useReport, useUpdateReportStatus } from "@/hooks/queries";
import { errorMessage } from "@/lib/api";
import { formatDateTime, shortAddress } from "@/lib/format";
import type { Tone } from "@/lib/constants";

const isPdf = (url: string) => /\.pdf$/i.test(url.split("?")[0]);
const fileLabel = (url: string) => {
  const clean = url.split("?")[0].replace(/\/$/, "");
  return clean.substring(clean.lastIndexOf("/") + 1) || url;
};

const STATUS_TONE: Record<string, Tone> = {
  OPEN: "warn",
  REVIEWING: "info",
  RESOLVED: "accent",
  REJECTED: "danger",
};
const NEXT_STATUSES = ["REVIEWING", "RESOLVED", "REJECTED"] as const;

export function ReportDetail() {
  const { id } = useParams();
  const toast = useToast();
  const invalidate = useInvalidateAdmin();
  const { data: r, isLoading, isError, error, refetch } = useReport(id);
  const update = useUpdateReportStatus();

  if (isLoading) return <Loading className="min-h-[50dvh]" />;
  if (isError || !r) return <ErrorState error={error} onRetry={() => void refetch()} />;

  const setStatus = async (status: string) => {
    try {
      await update.mutateAsync({ id: r.id, status });
      toast.success(`Đã đánh dấu báo cáo là ${status} — người báo cáo đã được thông báo.`);
      invalidate();
    } catch (e) {
      toast.error(errorMessage(e));
    }
  };

  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <Link to="/reports" className="inline-flex items-center gap-1 text-sm text-muted hover:text-fg">
        <CaretLeft className="size-4" /> Quay lại báo cáo
      </Link>

      <div className="flex items-center gap-2">
        <Flag weight="duotone" className="size-6 text-warn" />
        <h1 className="text-2xl font-semibold text-fg">Báo cáo</h1>
        <Badge tone={STATUS_TONE[r.status] ?? "neutral"}>{r.status}</Badge>
      </div>

      <Card>
        <CardBody className="space-y-4">
          <div>
            <h2 className="text-sm font-medium text-muted">Lý do</h2>
            <p className="mt-1 whitespace-pre-wrap text-fg">{r.reason}</p>
          </div>
          {r.documents.length > 0 && (
            <div className="border-t border-line pt-4">
              <h2 className="flex items-center gap-1.5 text-sm font-medium text-muted">
                <Paperclip className="size-4" /> Minh chứng đính kèm ({r.documents.length})
              </h2>
              <ul className="mt-2 space-y-2">
                {r.documents.map((url) => {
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
                        <span className="min-w-0 flex-1 truncate [overflow-wrap:anywhere]">{fileLabel(url)}</span>
                        <ArrowSquareOut className="size-4 shrink-0" />
                      </a>
                    </li>
                  );
                })}
              </ul>
            </div>
          )}
          <div className="grid gap-3 border-t border-line pt-4 text-sm sm:grid-cols-2">
            <Row label="Người báo cáo" value={shortAddress(r.reporterWalletAddress)} mono />
            <Row label="Đã gửi" value={formatDateTime(r.createdAt)} />
            {r.campaignAddress && <Row label="Chiến dịch" value={shortAddress(r.campaignAddress)} mono />}
          </div>
        </CardBody>
      </Card>

      <Card>
        <CardBody className="space-y-3">
          <h2 className="text-sm font-medium text-muted">Cập nhật trạng thái</h2>
          <p className="text-sm text-muted">Mỗi thay đổi sẽ gửi cho người báo cáo một thông báo tự động.</p>
          <div className="flex flex-wrap gap-2">
            {NEXT_STATUSES.map((s) => (
              <Button
                key={s}
                variant={r.status === s ? "primary" : "secondary"}
                size="sm"
                disabled={update.isPending || r.status === s}
                onClick={() => void setStatus(s)}
              >
                {s}
              </Button>
            ))}
          </div>
          <div className="border-t border-line pt-3">
            <Link
              to={`/queue/${r.campaignId}`}
              className="inline-flex items-center gap-1 text-sm font-medium text-accent-text hover:underline"
            >
              Mở chiến dịch bị báo cáo <ArrowSquareOut className="size-4" />
            </Link>
          </div>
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
