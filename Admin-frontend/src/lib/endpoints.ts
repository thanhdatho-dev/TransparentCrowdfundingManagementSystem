import { api } from "./api";
import type {
  Appeal,
  CampaignDetail,
  CampaignSummary,
  OwnerTxResult,
  Paged,
  Report,
  ReportedCampaign,
} from "./types";

function qs(params: Record<string, string | number | undefined | null>): string {
  const parts = Object.entries(params)
    .filter(([, v]) => v !== undefined && v !== null && v !== "")
    .map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`);
  return parts.length ? `?${parts.join("&")}` : "";
}

export interface PageParams {
  page?: number;
  pageSize?: number;
}

// --- Admin: approval queue (3a, 3b) ---
export const Approvals = {
  pending: (
    status: string | undefined,
    p: PageParams = {},
    sort?: string,
    signal?: AbortSignal,
  ) =>
    api.get<Paged<CampaignSummary>>(`/admin/campaigns/pending${qs({ status, sort, ...p })}`, { signal }),
  review: (id: string, signal?: AbortSignal) =>
    api.get<CampaignDetail>(`/admin/campaigns/${id}`, { signal }),
  approve: (id: string) =>
    api.post<{ message: string }>(`/admin/campaigns/${id}/approve`),
  reject: (id: string, reason: string) =>
    api.post<{ message: string }>(`/admin/campaigns/${id}/reject`, { reason }),
};

// --- Admin: complaints / reports (3c) ---
export const Reports = {
  // Triage list: reports rolled up per campaign (one row per reported campaign).
  byCampaign: (status: string | undefined, p: PageParams = {}, signal?: AbortSignal) =>
    api.get<Paged<ReportedCampaign>>(`/admin/reports/by-campaign${qs({ status, ...p })}`, { signal }),
  // Flat list, optionally scoped to one campaign (the reported-campaign detail view).
  list: (
    status: string | undefined,
    p: PageParams = {},
    signal?: AbortSignal,
    campaignId?: string,
  ) => api.get<Paged<Report>>(`/admin/reports${qs({ status, campaignId, ...p })}`, { signal }),
  detail: (id: string, signal?: AbortSignal) =>
    api.get<Report>(`/admin/reports/${id}`, { signal }),
  // Updating status auto-notifies the reporter with a templated message.
  updateStatus: (id: string, status: string) =>
    api.post<{ message: string }>(`/admin/reports/${id}/status`, { status }),
  // Bulk-resolve every still-open complaint on a campaign; each reporter is auto-notified.
  bulkUpdate: (campaignId: string, status: string) =>
    api.post<{ message: string; count: number }>(
      `/admin/reports/campaign/${campaignId}/bulk-status`,
      { status },
    ),
};

// --- Admin: appeal / suspend / ban pipeline (3d) ---
export const Moderation = {
  appeals: (status: string | undefined, p: PageParams = {}, signal?: AbortSignal) =>
    api.get<Paged<Appeal>>(`/admin/appeals${qs({ status, ...p })}`, { signal }),
  appeal: (id: string, signal?: AbortSignal) => api.get<Appeal>(`/admin/appeals/${id}`, { signal }),
  // Decide on a creator's appeal: accept (restores the campaign) or reject. Creator auto-notified.
  resolveAppeal: (id: string, accept: boolean) =>
    api.post<{ message: string }>(`/admin/appeals/${id}/resolve`, { accept }),
  openAppeal: (address: string) =>
    api.post<{ message: string }>(`/admin/campaigns/${address}/open-appeal`),
  // Suspend = reversible web2 hide (funds untouched). Unsuspend lifts it.
  suspend: (address: string) => api.post<{ message: string }>(`/admin/campaigns/${address}/suspend`),
  unsuspend: (address: string) => api.post<{ message: string }>(`/admin/campaigns/${address}/unsuspend`),
  // Ban = terminal owner-signed on-chain banCampaign (refunds donors pro-rata, forfeits deposit).
  ban: (address: string) => api.post<OwnerTxResult>(`/admin/campaigns/${address}/ban`),
};

// Public detail (used for context when reviewing a reported campaign by address).
export const Discovery = {
  campaign: (idOrAddress: string, signal?: AbortSignal) =>
    api.get<CampaignDetail>(`/campaigns/${idOrAddress}`, { signal }),
};
