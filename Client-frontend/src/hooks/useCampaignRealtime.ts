import { useEffect, useRef } from "react";
import { HubConnectionBuilder, HubConnectionState, type HubConnection } from "@microsoft/signalr";
import { HUB_URL } from "@/lib/constants";

export interface FundingUpdate {
  address: string;
  fundedAmount: string;
  fundingTarget: string;
  spentAmount: string;
  progressPercent: number;
  donorCount: number;
  state: string;
}
export interface VoteUpdate {
  address: string;
  onChainProposalId: number;
  forVotes: string;
  againstVotes: string;
  quorumPercent: number;
  state: string;
}
export interface StateUpdate {
  address: string;
  state: string;
  fundedAmount: string;
  fundingTarget: string;
  progressPercent: number;
}

export interface RealtimeHandlers {
  onFunding?: (u: FundingUpdate) => void;
  onVote?: (u: VoteUpdate) => void;
  onState?: (u: StateUpdate) => void;
}

/**
 * Subscribe to the SignalR campaign hub for one campaign address. Handlers are
 * read via a ref so re-renders don't tear down the connection.
 */
export function useCampaignRealtime(address: string | null | undefined, handlers: RealtimeHandlers) {
  const handlersRef = useRef(handlers);
  handlersRef.current = handlers;

  useEffect(() => {
    if (!address) return;
    let cancelled = false;
    const conn: HubConnection = new HubConnectionBuilder()
      .withUrl(HUB_URL)
      .withAutomaticReconnect()
      .build();

    conn.on("FundingUpdated", (u: FundingUpdate) => handlersRef.current.onFunding?.(u));
    conn.on("VoteUpdated", (u: VoteUpdate) => handlersRef.current.onVote?.(u));
    conn.on("StateUpdated", (u: StateUpdate) => handlersRef.current.onState?.(u));

    const subscribe = async () => {
      try {
        await conn.start();
        if (cancelled) return;
        await conn.invoke("Subscribe", address);
      } catch {
        // Hub optional; public reads still work without it.
      }
    };
    void subscribe();

    return () => {
      cancelled = true;
      if (conn.state === HubConnectionState.Connected) {
        conn.invoke("Unsubscribe", address).catch(() => {});
      }
      conn.stop().catch(() => {});
    };
  }, [address]);
}
