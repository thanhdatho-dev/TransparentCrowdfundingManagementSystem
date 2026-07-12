import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useQueryClient } from "@tanstack/react-query";
import { BellSlash, CheckCircle } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { Card } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/Skeleton";
import { EmptyState, ErrorState } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { useMarkAllRead, useMarkRead, useNotificationFeed } from "@/hooks/useNotifications";
import { qk } from "@/hooks/queries";
import { campaignKeyFromLink } from "@/lib/notificationNav";
import { errorMessage } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import type { NotificationItem } from "@/lib/types";

export function NotificationsPage() {
  const [page, setPage] = useState(1);
  const { data, isLoading, isError, error, refetch } = useNotificationFeed(page);
  const markAll = useMarkAllRead();
  const items = data?.items ?? [];

  return (
    <Container className="py-10 sm:py-12">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight text-fg sm:text-4xl">Thông báo</h1>
          <p className="mt-2 text-muted">Hoạt động từ các chiến dịch bạn ủng hộ, tạo hoặc báo cáo.</p>
        </div>
        <Button variant="secondary" onClick={() => markAll.mutate()} loading={markAll.isPending}>
          <CheckCircle size={17} weight="bold" /> Đánh dấu đã đọc tất cả
        </Button>
      </div>

      <div className="mt-8">
        {isError ? (
          <ErrorState message={errorMessage(error)} onRetry={() => refetch()} />
        ) : isLoading ? (
          <div className="space-y-3">
            {Array.from({ length: 5 }).map((_, i) => (
              <Skeleton key={i} className="h-20 w-full rounded-2xl" />
            ))}
          </div>
        ) : items.length === 0 ? (
          <EmptyState
            icon={BellSlash}
            title="Chưa có thông báo nào"
            description="Khi có điều gì xảy ra ở một chiến dịch bạn liên quan, nó sẽ hiển thị ở đây."
          />
        ) : (
          <>
            <div className="space-y-3">
              {items.map((n) => (
                <NotificationRow key={n.id} n={n} />
              ))}
            </div>
            <Pagination
              page={page}
              totalPages={data?.totalPages ?? 1}
              onChange={setPage}
              className="mt-8"
            />
          </>
        )}
      </div>
    </Container>
  );
}

function NotificationRow({ n }: { n: NotificationItem }) {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const markRead = useMarkRead();

  const go = () => {
    if (!n.isRead) markRead.mutate(n.id);
    if (n.link) {
      if (/^https?:\/\//i.test(n.link)) {
        window.location.href = n.link;
        return;
      }
      // Refresh the target campaign's cache so a page we're already on still reflects the new state.
      const key = campaignKeyFromLink(n.link);
      if (key) qc.invalidateQueries({ queryKey: qk.campaign(key) });
      navigate(n.link);
    }
  };

  return (
    <Card
      className={`flex cursor-pointer items-start gap-4 p-4 transition-colors hover:border-line-strong ${
        n.isRead ? "" : "border-accent/30 bg-accent-soft/30"
      }`}
      onClick={go}
    >
      <span className={`mt-1.5 size-2 shrink-0 rounded-full ${n.isRead ? "bg-faint/40" : "bg-accent"}`} />
      <div className="min-w-0 flex-1">
        <div className="flex items-center justify-between gap-3">
          <h3 className="truncate font-medium text-fg">{n.title}</h3>
          <span className="shrink-0 text-xs text-faint">{formatDateTime(n.createdAt)}</span>
        </div>
        <p className="mt-1 text-sm text-muted">{n.message}</p>
      </div>
    </Card>
  );
}
