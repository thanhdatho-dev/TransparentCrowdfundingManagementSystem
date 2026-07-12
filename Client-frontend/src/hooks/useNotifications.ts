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
  const { status, address } = useAuth();
  return useQuery({
    queryKey: qk.unreadCount(address ?? ""),
    queryFn: () => Notifications.unreadCount(),
    enabled: status === "authenticated" && !!address,
    refetchInterval: 45_000,
    refetchOnWindowFocus: true,
  });
}

export function useNotificationFeed(page: number) {
  const { status, address } = useAuth();
  return useQuery({
    queryKey: qk.notifications(address ?? "", page),
    queryFn: () => Notifications.list(page),
    enabled: status === "authenticated" && !!address,
    placeholderData: keepPreviousData,
  });
}

export function useMarkRead() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => Notifications.markRead(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["notifications-unread"] });
      qc.invalidateQueries({ queryKey: ["notifications"] });
    },
  });
}

export function useMarkAllRead() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: () => Notifications.markAllRead(),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["notifications-unread"] });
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
  const { status, token, address } = useAuth();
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
      qc.invalidateQueries({ queryKey: ["notifications-unread"] });
      qc.invalidateQueries({ queryKey: ["notifications"] });
    });

    conn.start().catch(() => {
      // Hub optional — polling keeps the badge fresh if the socket can't connect.
    });

    return () => {
      conn.stop().catch(() => {});
    };
    // Reconnect when the session flips OR the wallet changes — the SignalR identity (and thus which
    // user's group this connection joins) is fixed at connect time from the token's wallet claim, so
    // an account switch must tear down the old connection and rebuild it. Token refreshes for the
    // SAME wallet keep the identity and are read live via the ref (no needless reconnect).
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [status, address]);
}
