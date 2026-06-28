import { useState } from "react";
import { Link } from "react-router-dom";
import { ClipboardText, ArrowRight } from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { EmptyState, ErrorState, Skeleton } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { FilterChips } from "@/components/FilterChips";
import { StatusBadge } from "@/components/StatusBadges";
import { usePending } from "@/hooks/queries";
import { CATEGORY_LABEL, REVIEW_STATUS_OPTIONS, SORT_OPTIONS } from "@/lib/constants";
import { formatDate, shortAddress, usdt } from "@/lib/format";

export function PendingQueue() {
  const [status, setStatus] = useState("PENDING");
  const [sort, setSort] = useState("newest");
  const [page, setPage] = useState(1);
  const { data, isLoading, isError, error, refetch } = usePending(status, sort, page);

  const changeStatus = (s: string) => {
    setStatus(s);
    setPage(1);
  };

  const changeSort = (s: string) => {
    setSort(s);
    setPage(1);
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-fg">Chờ duyệt</h1>
        <p className="mt-1 text-sm text-muted">
          Chiến dịch đã gửi để kiểm duyệt. Phê duyệt để chủ chiến dịch có thể phát hành on-chain, hoặc từ chối kèm lý do.
        </p>
      </div>

      <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
        <FilterChips options={REVIEW_STATUS_OPTIONS} value={status} onChange={changeStatus} label="Trạng thái" />
        <FilterChips options={SORT_OPTIONS} value={sort} onChange={changeSort} label="Sắp xếp" />
      </div>

      {isLoading ? (
        <div className="space-y-3">
          {Array.from({ length: 4 }).map((_, i) => (
            <Skeleton key={i} className="h-20" />
          ))}
        </div>
      ) : isError ? (
        <ErrorState error={error} onRetry={() => void refetch()} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState
          icon={<ClipboardText className="size-8" />}
          title="Không có gì để duyệt"
          hint="Các chiến dịch mới gửi sẽ xuất hiện ở đây khi chủ chiến dịch gửi để phê duyệt."
        />
      ) : (
        <>
          <div className="space-y-3">
            {data.items.map((c) => (
              <Link key={c.id} to={`/queue/${c.id}`} className="group block">
                <Card className="transition group-hover:border-line-strong">
                  <CardBody className="flex items-center gap-4">
                    <div className="min-w-0 flex-1">
                      <div className="flex items-center gap-2">
                        <h3 className="truncate font-medium text-fg">{c.title}</h3>
                        <StatusBadge status={c.status} />
                      </div>
                      <p className="mt-1 text-sm text-muted">
                        {CATEGORY_LABEL[c.category] ?? c.category} · mục tiêu {usdt(c.fundingTarget)} ·{" "}
                        bởi <span className="font-mono">{shortAddress(c.creatorWalletAddress)}</span>
                      </p>
                    </div>
                    <span className="hidden text-sm text-muted sm:block">{formatDate(c.endAt)}</span>
                    <ArrowRight className="size-4 text-faint transition group-hover:translate-x-0.5 group-hover:text-fg" />
                  </CardBody>
                </Card>
              </Link>
            ))}
          </div>
          <Pagination page={page} totalPages={data.totalPages} onPage={setPage} />
        </>
      )}
    </div>
  );
}
