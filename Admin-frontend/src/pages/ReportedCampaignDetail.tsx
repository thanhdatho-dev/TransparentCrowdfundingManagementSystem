import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { CaretLeft, Flag, ArrowRight, Paperclip } from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Badge } from "@/components/ui/Badge";
import { Modal } from "@/components/ui/Modal";
import { EmptyState, ErrorState, Loading, Skeleton } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { useToast } from "@/components/ui/Toast";
import { StatusBadge, ModerationBadge } from "@/components/StatusBadges";
import { ModerationActions } from "@/components/ModerationActions";
import { FilterChips } from "@/components/FilterChips";
import {
  useBulkUpdateReportStatus,
  useCampaignReports,
  useInvalidateAdmin,
  useReview,
} from "@/hooks/queries";
import { CATEGORY_LABEL, REPORT_STATUS_OPTIONS, REPORT_STATUS_TONE } from "@/lib/constants";
import { errorMessage } from "@/lib/api";
import { formatDate, formatDateTime, shortAddress, usdt } from "@/lib/format";

// Targets for the bulk action — OPEN is the system's initial state, never a manual target.
const BULK_STATUSES = ["REVIEWING", "RESOLVED", "REJECTED"] as const;

/**
 * One reported campaign: its basic info + activity, the moderation controls, and the paginated
 * list of every report filed against it. Bulk actions resolve the whole cluster at once
 * (each reporter is auto-notified). Campaign detail comes from the same endpoint as the
 * review page; reports are scoped to this campaign.
 */
export function ReportedCampaignDetail() {
  const { campaignId } = useParams();
  const toast = useToast();
  const invalidate = useInvalidateAdmin();

  const { data: c, isLoading, isError, error, refetch } = useReview(campaignId);

  const [status, setStatus] = useState("");
  const [page, setPage] = useState(1);
  const reports = useCampaignReports(campaignId, status || undefined, page);

  const bulk = useBulkUpdateReportStatus();
  const [confirm, setConfirm] = useState<string | null>(null);

  const changeStatus = (s: string) => {
    setStatus(s);
    setPage(1);
  };

  const runBulk = async (target: string) => {
    if (!campaignId) return;
    try {
      const { count } = await bulk.mutateAsync({ campaignId, status: target });
      toast.success(
        count > 0
          ? `Đã đánh dấu ${count} báo cáo là ${target} — đã thông báo cho người báo cáo.`
          : "Không có báo cáo chưa xử lý nào để cập nhật.",
      );
      invalidate();
    } catch (e) {
      toast.error(errorMessage(e));
    } finally {
      setConfirm(null);
    }
  };

  if (isLoading) return <Loading className="min-h-[50dvh]" />;
  if (isError || !c) return <ErrorState error={error} onRetry={() => void refetch()} />;

  return (
    <div className="space-y-6">
      <Link to="/reports" className="inline-flex items-center gap-1 text-sm text-muted hover:text-fg">
        <CaretLeft className="size-4" /> Quay lại báo cáo
      </Link>

      {/* Campaign identity */}
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-2xl font-semibold text-fg">{c.title}</h1>
            <StatusBadge status={c.status} />
            <ModerationBadge status={c.moderationStatus} />
          </div>
          <p className="mt-1 text-sm text-muted">
            {CATEGORY_LABEL[c.category] ?? c.category} · bởi{" "}
            <span className="font-mono">{shortAddress(c.creatorWalletAddress)}</span>
          </p>
        </div>
        <Link
          to={`/queue/${c.id}`}
          className="inline-flex shrink-0 items-center gap-1 text-sm font-medium text-accent-text hover:underline"
        >
          Xem chi tiết đầy đủ <ArrowRight className="size-4" />
        </Link>
      </div>

      {/* Activity snapshot */}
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
            <Row label="Địa chỉ" value={c.address ? shortAddress(c.address) : "chưa phát hành"} mono />
            <Row label="Trạng thái chain" value={c.state} />
            <Row label="Ngưỡng biểu quyết" value={`${c.quorumPercent}%`} />
            <Row label="Đề xuất chi tiêu" value={String(c.proposalCount)} />
          </CardBody>
        </Card>
      </div>

      {/* Moderation controls (ban / open appeal / suspend) */}
      <Card>
        <CardBody className="space-y-3">
          <h2 className="text-sm font-medium text-muted">Kiểm duyệt</h2>
          <ModerationActions address={c.address} moderationStatus={c.moderationStatus} />
        </CardBody>
      </Card>

      {/* Reports against this campaign */}
      <div className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="flex items-center gap-2 text-lg font-semibold text-fg">
            <Flag weight="duotone" className="size-5 text-warn" />
            Báo cáo{reports.data ? ` (${reports.data.total})` : ""}
          </h2>
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-xs text-muted">Xử lý tất cả báo cáo chưa xử lý:</span>
            {BULK_STATUSES.map((s) => (
              <Button
                key={s}
                variant="secondary"
                size="sm"
                disabled={bulk.isPending}
                onClick={() => setConfirm(s)}
              >
                {s}
              </Button>
            ))}
          </div>
        </div>

        <FilterChips options={REPORT_STATUS_OPTIONS} value={status} onChange={changeStatus} label="Trạng thái" />

        {reports.isLoading ? (
          <div className="space-y-3">
            {Array.from({ length: 3 }).map((_, i) => (
              <Skeleton key={i} className="h-20" />
            ))}
          </div>
        ) : reports.isError ? (
          <ErrorState error={reports.error} onRetry={() => void reports.refetch()} />
        ) : !reports.data || reports.data.items.length === 0 ? (
          <EmptyState
            icon={<Flag className="size-8" />}
            title="Không có báo cáo"
            hint="Không có báo cáo nào khớp với bộ lọc này."
          />
        ) : (
          <>
            <div className="space-y-3">
              {reports.data.items.map((r) => (
                <Link key={r.id} to={`/reports/${r.id}`} className="group block">
                  <Card className="transition group-hover:border-line-strong">
                    <CardBody className="flex items-start gap-4">
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <Badge tone={REPORT_STATUS_TONE[r.status] ?? "neutral"}>{r.status}</Badge>
                          <span className="text-sm text-muted">{formatDateTime(r.createdAt)}</span>
                          {r.documents.length > 0 && (
                            <span className="inline-flex items-center gap-1 text-xs text-muted">
                              <Paperclip className="size-3.5" /> {r.documents.length}
                            </span>
                          )}
                        </div>
                        <p className="mt-2 text-fg">{r.reason}</p>
                        <p className="mt-1 text-sm text-muted">
                          bởi <span className="font-mono">{shortAddress(r.reporterWalletAddress)}</span>
                        </p>
                      </div>
                      <ArrowRight className="mt-1 size-4 shrink-0 text-faint transition group-hover:translate-x-0.5 group-hover:text-fg" />
                    </CardBody>
                  </Card>
                </Link>
              ))}
            </div>
            <Pagination page={page} totalPages={reports.data.totalPages} onPage={setPage} />
          </>
        )}
      </div>

      {/* Bulk confirm */}
      <Modal
        open={confirm !== null}
        onClose={() => setConfirm(null)}
        title={`Đánh dấu tất cả báo cáo chưa xử lý là ${confirm}?`}
      >
        <p className="text-sm text-muted">
          Mọi báo cáo còn đang mở (OPEN hoặc REVIEWING) trên chiến dịch này sẽ được đặt thành{" "}
          <span className="font-medium text-fg">{confirm}</span>. Mỗi người báo cáo đó sẽ nhận được
          một thông báo tự động.
        </p>
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="ghost" size="sm" onClick={() => setConfirm(null)}>
            Hủy
          </Button>
          <Button size="sm" loading={bulk.isPending} onClick={() => confirm && void runBulk(confirm)}>
            Áp dụng cho tất cả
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
