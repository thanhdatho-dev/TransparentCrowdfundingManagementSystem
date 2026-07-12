import { useRef, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useQueryClient } from "@tanstack/react-query";
import { Bell, Check, CheckCircle } from "@phosphor-icons/react";
import { useClickOutside } from "@/hooks/useClickOutside";
import { qk } from "@/hooks/queries";
import { campaignKeyFromLink } from "@/lib/notificationNav";
import {
  useMarkAllRead,
  useMarkRead,
  useNotificationFeed,
  useNotificationsRealtime,
  useUnreadCount,
} from "@/hooks/useNotifications";
import { timeUntil } from "@/lib/format";
import type { NotificationItem } from "@/lib/types";

export function NotificationBell() {
  useNotificationsRealtime(); // keep the badge live while mounted
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  useClickOutside(ref, () => setOpen(false), open);

  const unread = useUnreadCount();
  const feed = useNotificationFeed(1);
  const markAll = useMarkAllRead();
  const count = unread.data?.count ?? 0;
  const items = feed.data?.items ?? [];

  return (
    <div className="relative" ref={ref}>
      <button
        onClick={() => setOpen((o) => !o)}
        className="relative grid size-9 place-items-center rounded-xl text-muted transition hover:bg-surface-2 hover:text-fg"
        aria-label={`Thông báo${count ? ` (${count} chưa đọc)` : ""}`}
      >
        <Bell size={19} weight={count ? "fill" : "regular"} />
        {count > 0 && (
          <span className="absolute -right-0.5 -top-0.5 grid min-w-[18px] place-items-center rounded-full bg-accent px-1 text-[10px] font-semibold text-white tnum">
            {count > 99 ? "99+" : count}
          </span>
        )}
      </button>

      {open && (
        <div className="absolute right-0 z-50 mt-2 w-[min(92vw,22rem)] overflow-hidden rounded-2xl border border-line bg-surface shadow-xl">
          <div className="flex items-center justify-between border-b border-line px-4 py-3">
            <p className="font-semibold text-fg">Thông báo</p>
            {count > 0 && (
              <button
                onClick={() => markAll.mutate()}
                disabled={markAll.isPending}
                className="inline-flex items-center gap-1 text-xs font-medium text-accent-text hover:underline disabled:opacity-50"
              >
                <CheckCircle size={14} weight="bold" /> Đánh dấu đã đọc tất cả
              </button>
            )}
          </div>

          <div className="max-h-[60vh] overflow-y-auto">
            {feed.isLoading ? (
              <p className="px-4 py-8 text-center text-sm text-muted">Đang tải…</p>
            ) : items.length === 0 ? (
              <p className="px-4 py-10 text-center text-sm text-muted">Bạn đã xem hết thông báo.</p>
            ) : (
              items.map((n) => <Row key={n.id} n={n} onNavigate={() => setOpen(false)} />)
            )}
          </div>

          <Link
            to="/notifications"
            onClick={() => setOpen(false)}
            className="block border-t border-line px-4 py-3 text-center text-sm font-medium text-accent-text hover:bg-surface-2"
          >
            Xem tất cả thông báo
          </Link>
        </div>
      )}
    </div>
  );
}

function Row({ n, onNavigate }: { n: NotificationItem; onNavigate: () => void }) {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const markRead = useMarkRead();

  const go = () => {
    if (!n.isRead) markRead.mutate(n.id);
    onNavigate();
    if (n.link) {
      if (/^https?:\/\//i.test(n.link)) {
        window.location.href = n.link;
        return;
      }
      // Refresh the target campaign's cache so a page we're already on (navigate is then a no-op)
      // still reflects the new state — e.g. clicking "draft approved" while on that draft.
      const key = campaignKeyFromLink(n.link);
      if (key) qc.invalidateQueries({ queryKey: qk.campaign(key) });
      navigate(n.link);
    }
  };

  return (
    <button
      onClick={go}
      className={`flex w-full items-start gap-3 px-4 py-3 text-left transition hover:bg-surface-2 ${
        n.isRead ? "" : "bg-accent-soft/40"
      }`}
    >
      <span
        className={`mt-1.5 size-2 shrink-0 rounded-full ${n.isRead ? "bg-transparent" : "bg-accent"}`}
      />
      <span className="min-w-0 flex-1">
        <span className="block truncate text-sm font-medium text-fg">{n.title}</span>
        <span className="mt-0.5 block text-sm text-muted">{n.message}</span>
        <span className="mt-1 block text-xs text-faint">{timeUntil(n.createdAt)}</span>
      </span>
      {!n.isRead && (
        <span
          role="button"
          tabIndex={-1}
          onClick={(e) => {
            e.stopPropagation();
            markRead.mutate(n.id);
          }}
          className="mt-0.5 text-faint hover:text-fg"
          aria-label="Đánh dấu đã đọc"
        >
          <Check size={15} weight="bold" />
        </span>
      )}
    </button>
  );
}
