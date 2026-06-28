import { useEffect, useRef } from "react";
import {
  useMutation,
  useQuery,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import { HubConnectionBuilder, type HubConnection } from "@microsoft/signalr";
import { Notifications } from "@/lib/endpoints";
import { NOTIFICATION_HUB_URL } from "@/lib/constants";
import { useAuth } from "@/auth/AuthProvider";
import { qk } from "./queries";

/** Unread badge count. Polls as a fallback; realtime keeps it fresh between polls. */
export function useUnreadCount() {
  const { status } = useAuth();
  return useQuery({
    queryKey: qk.unreadCount,
    queryFn: () => Notifications.unreadCount(),
    enabled: status === "authenticated",
    refetchInterval: 45_000,
    refetchOnWindowFocus: true,
  });
}

export function useNotificationFeed(page: number) {
  const { status } = useAuth();
  return useQuery({
    queryKey: qk.notifications(page),
    queryFn: () => Notifications.list(page),
    enabled: status === "authenticated",
    placeholderData: keepPreviousData,
  });
}

export function useMarkRead() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => Notifications.markRead(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: qk.unreadCount });
      qc.invalidateQueries({ queryKey: ["notifications"] });
    },
  });
}

export function useMarkAllRead() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: () => Notifications.markAllRead(),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: qk.unreadCount });
      qc.invalidateQueries({ queryKey: ["notifications"] });
    },
  });
}

/**
 * Live notification push. Connects to the authenticated hub (JWT via access_token query),
 * and on each pushed notification refreshes the unread count + feed. Reconnects with the
 * latest token; tears down on sign-out.
 */
export function useNotificationsRealtime() {
  const { status, token } = useAuth();
  const qc = useQueryClient();
  const tokenRef = useRef(token);
  tokenRef.current = token;

  useEffect(() => {
    if (status !== "authenticated" || !token) return;
    const conn: HubConnection = new HubConnectionBuilder()
      .withUrl(NOTIFICATION_HUB_URL, { accessTokenFactory: () => tokenRef.current ?? "" })
      .withAutomaticReconnect()
      .build();

    conn.on("ReceiveNotification", () => {
      qc.invalidateQueries({ queryKey: qk.unreadCount });
      qc.invalidateQueries({ queryKey: ["notifications"] });
    });

    conn.start().catch(() => {
      // Hub optional — polling keeps the badge fresh if the socket can't connect.
    });

    return () => {
      conn.stop().catch(() => {});
    };
    // Reconnect when the session flips; token refreshes are read live via the ref.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [status, !!token]);
}
