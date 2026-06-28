import { useState } from "react";
import { Link } from "react-router-dom";
import { Scales, ArrowRight, Clock, Check, X, Paperclip } from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { Badge } from "@/components/ui/Badge";
import { Button } from "@/components/ui/Button";
import { EmptyState, ErrorState, Skeleton } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { useToast } from "@/components/ui/Toast";
import { useAppeals, useInvalidateAdmin, useResolveAppeal } from "@/hooks/queries";
import { FilterChips } from "@/components/FilterChips";
import { APPEAL_STATUS_LABEL, APPEAL_STATUS_OPTIONS, APPEAL_STATUS_TONE } from "@/lib/constants";
import { errorMessage } from "@/lib/api";
import { formatDateTime, shortAddress, timeUntil } from "@/lib/format";
import type { Appeal } from "@/lib/types";

export function Appeals() {
  const [status, setStatus] = useState("");
  const [page, setPage] = useState(1);
  const { data, isLoading, isError, error, refetch } = useAppeals(status || undefined, page);

  const changeStatus = (s: string) => {
    setStatus(s);
    setPage(1);
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold text-fg">Kháng nghị</h1>
        <p className="mt-1 text-sm text-muted">
          Phản hồi của chủ chiến dịch đối với các chiến dịch bị báo cáo. Đọc kháng nghị, sau đó chấp nhận
          (khôi phục chiến dịch) hoặc từ chối — và mở chiến dịch để cấm hoặc tạm ẩn.
        </p>
      </div>

      <FilterChips options={APPEAL_STATUS_OPTIONS} value={status} onChange={changeStatus} label="Trạng thái" />

      {isLoading ? (
        <div className="space-y-3">
          {Array.from({ length: 3 }).map((_, i) => (
            <Skeleton key={i} className="h-28" />
          ))}
        </div>
      ) : isError ? (
        <ErrorState error={error} onRetry={() => void refetch()} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState
          icon={<Scales className="size-8" />}
          title="Chưa có kháng nghị"
          hint="Khi chủ chiến dịch kháng nghị một chiến dịch bị báo cáo, nó sẽ xuất hiện ở đây kèm thời hạn."
        />
      ) : (
        <>
          <div className="space-y-3">
            {data.items.map((a) => (
              <AppealCard key={a.id} appeal={a} />
            ))}
          </div>
          <Pagination page={page} totalPages={data.totalPages} onPage={setPage} />
        </>
      )}
    </div>
  );
}

function AppealCard({ appeal: a }: { appeal: Appeal }) {
  const toast = useToast();
  const invalidate = useInvalidateAdmin();
  const resolve = useResolveAppeal();

  const overdue = a.appealDeadline != null && new Date(a.appealDeadline).getTime() < Date.now();
  const pending = a.status === "SUBMITTED";

  const decide = async (accept: boolean) => {
    try {
      await resolve.mutateAsync({ id: a.id, accept });
      toast.success(
        accept ? "Đã chấp nhận kháng nghị — chiến dịch được khôi phục. Đã thông báo cho chủ chiến dịch." : "Đã từ chối kháng nghị. Đã thông báo cho chủ chiến dịch.",
      );
      invalidate();
    } catch (e) {
      toast.error(errorMessage(e));
    }
  };

  return (
    <Card>
      <CardBody className="flex flex-col gap-4 sm:flex-row sm:items-start">
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <Badge tone={APPEAL_STATUS_TONE[a.status] ?? "neutral"}>
              {APPEAL_STATUS_LABEL[a.status] ?? a.status}
            </Badge>
            {a.appealDeadline && (
              <span
                className={`inline-flex items-center gap-1 text-sm ${overdue ? "text-danger" : "text-muted"}`}
              >
                <Clock className="size-4" />
                {overdue ? "đã quá hạn" : `đóng ${timeUntil(a.appealDeadline)}`}
              </span>
            )}
            <span className="text-sm text-muted">{formatDateTime(a.createdAt)}</span>
          </div>
          <p className="mt-2 line-clamp-3 whitespace-pre-wrap text-fg">{a.content}</p>
          <p className="mt-1 flex flex-wrap items-center gap-x-3 gap-y-1 text-sm text-muted">
            <span>
              bởi <span className="font-mono">{shortAddress(a.creatorWalletAddress)}</span>
            </span>
            {a.documents.length > 0 && (
              <span className="inline-flex items-center gap-1">
                <Paperclip className="size-3.5" /> {a.documents.length} tài liệu
              </span>
            )}
          </p>

          {pending && (
            <div className="mt-3 flex flex-wrap items-center gap-2">
              <Button size="sm" disabled={resolve.isPending} onClick={() => void decide(true)}>
                <Check className="size-4" /> Chấp nhận &amp; khôi phục
              </Button>
              <Button
                variant="secondary"
                size="sm"
                disabled={resolve.isPending}
                onClick={() => void decide(false)}
              >
                <X className="size-4" /> Từ chối
              </Button>
            </div>
          )}
        </div>
        <Link
          to={`/appeals/${a.id}`}
          className="inline-flex shrink-0 items-center gap-1 text-sm font-medium text-accent-text hover:underline"
        >
          Mở kháng nghị <ArrowRight className="size-4" />
        </Link>
      </CardBody>
    </Card>
  );
}
