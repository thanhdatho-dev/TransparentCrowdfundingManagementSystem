import { useState } from "react";
import { Link } from "react-router-dom";
import { Flag, ArrowRight, Users } from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { Badge } from "@/components/ui/Badge";
import { EmptyState, ErrorState, Skeleton } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { useReportedCampaigns } from "@/hooks/queries";
import { FilterChips } from "@/components/FilterChips";
import { ModerationBadge } from "@/components/StatusBadges";
import { REPORT_STATUS_OPTIONS, type Tone } from "@/lib/constants";
import { shortAddress, timeUntil } from "@/lib/format";
import type { ReportedCampaign } from "@/lib/types";

/**
 * Reports triage list — complaints rolled up per campaign so a campaign with 50 reports
 * is one row, not 50. Most unhandled (open) campaigns surface first. The status filter
 * selects which campaigns appear; each row's counts still show the full breakdown.
 */
export function Reports() {
  const [status, setStatus] = useState("");
  const [page, setPage] = useState(1);
  const { data, isLoading, isError, error, refetch } = useReportedCampaigns(status || undefined, page);

  const changeStatus = (s: string) => {
    setStatus(s);
    setPage(1);
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-fg">Báo cáo</h1>
        <p className="mt-1 text-sm text-muted">
          Khiếu nại của người ủng hộ được nhóm theo chiến dịch — chiến dịch bị báo cáo nhiều và chưa xử lý hiển thị trước.
          Mở một chiến dịch để xem hoạt động và mọi báo cáo mà nó nhận được.
        </p>
      </div>

      <FilterChips options={REPORT_STATUS_OPTIONS} value={status} onChange={changeStatus} label="Trạng thái" />

      {isLoading ? (
        <div className="space-y-3">
          {Array.from({ length: 4 }).map((_, i) => (
            <Skeleton key={i} className="h-28" />
          ))}
        </div>
      ) : isError ? (
        <ErrorState error={error} onRetry={() => void refetch()} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState
          icon={<Flag className="size-8" />}
          title="Chưa có chiến dịch bị báo cáo"
          hint="Khi người ủng hộ báo cáo chiến dịch, chúng sẽ xuất hiện ở đây, nhóm theo chiến dịch để kiểm duyệt."
        />
      ) : (
        <>
          <div className="space-y-3">
            {data.items.map((c) => (
              <ReportedCampaignCard key={c.campaignId} c={c} />
            ))}
          </div>
          <Pagination page={page} totalPages={data.totalPages} onPage={setPage} />
        </>
      )}
    </div>
  );
}

function CountPill({ count, label, tone }: { count: number; label: string; tone: Tone }) {
  if (count === 0) return null;
  return (
    <Badge tone={tone}>
      {count} {label}
    </Badge>
  );
}

function ReportedCampaignCard({ c }: { c: ReportedCampaign }) {
  return (
    <Link to={`/reports/campaign/${c.campaignId}`} className="group block">
      <Card className="transition group-hover:border-line-strong">
        <CardBody className="flex items-start gap-4">
          <div className="min-w-0 flex-1 space-y-2">
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="truncate font-medium text-fg">{c.campaignTitle}</h2>
              <ModerationBadge status={c.moderationStatus} />
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <CountPill count={c.openCount} label="chưa xử lý" tone="warn" />
              <CountPill count={c.reviewingCount} label="đang xem xét" tone="info" />
              <CountPill count={c.resolvedCount} label="đã xử lý" tone="accent" />
              <CountPill count={c.rejectedCount} label="đã từ chối" tone="danger" />
            </div>

            <p className="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm text-muted">
              <span className="inline-flex items-center gap-1">
                <Users className="size-4" />
                {c.distinctReporters} người báo cáo
              </span>
              <span>
                tổng {c.totalReports} báo cáo
              </span>
              {c.campaignAddress && <span className="font-mono">{shortAddress(c.campaignAddress)}</span>}
              <span>gần nhất {timeUntil(c.latestReportAt)}</span>
            </p>
          </div>

          <ArrowRight className="mt-1 size-4 shrink-0 text-faint transition group-hover:translate-x-0.5 group-hover:text-fg" />
        </CardBody>
      </Card>
    </Link>
  );
}
