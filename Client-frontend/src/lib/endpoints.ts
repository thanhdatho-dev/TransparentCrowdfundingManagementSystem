import { api } from "./api";
import type {
  Allowance,
  Appeal,
  AppealCase,
  CampaignDetail,
  CampaignSummary,
  CampaignUpdate,
  CategoryCount,
  Donation,
  DraftInput,
  MediaUploadResult,
  NotificationItem,
  Paged,
  PrepareDonateResult,
  PreparedTx,
  PrepareTxResult,
  Proposal,
  ProposalVoters,
  Report,
  TransactionStatus,
  TxType,
  UserAccount,
  Vote,
} from "./types";

function qs(params: Record<string, string | number | undefined | null>): string {
  const parts = Object.entries(params)
    .filter(([, v]) => v !== undefined && v !== null && v !== "")
    .map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`);
  return parts.length ? `?${parts.join("&")}` : "";
}

export interface CampaignListParams {
  status?: string;
  category?: string;
  page?: number;
  pageSize?: number;
}

// --- Discovery (public) ---
export const Discovery = {
  categories: () => api.get<CategoryCount[]>("/categories"),
  campaigns: (p: CampaignListParams = {}, signal?: AbortSignal) =>
    api.get<Paged<CampaignSummary>>(`/campaigns${qs({ ...p })}`, { signal }),
  campaign: (address: string, signal?: AbortSignal) =>
    api.get<CampaignDetail>(`/campaigns/${address}`, { signal }),
  donations: (address: string, page = 1, pageSize = 20) =>
    api.get<Paged<Donation>>(`/campaigns/${address}/donations${qs({ page, pageSize })}`),
  currentProposal: (address: string) =>
    api.get<Proposal | null>(`/campaigns/${address}/proposals/current`),
  proposals: (address: string) => api.get<Proposal[]>(`/campaigns/${address}/proposals`),
  updates: (address: string, page = 1, pageSize = 20) =>
    api.get<Paged<CampaignUpdate>>(`/campaigns/${address}/updates${qs({ page, pageSize })}`),
  proposalVoters: (address: string, onChainId: number) =>
    api.get<ProposalVoters>(`/campaigns/${address}/proposals/${onChainId}/voters`),
  allowance: (address: string, donor: string, amount: string) =>
    api.get<Allowance>(`/campaigns/${address}/allowance/${donor}${qs({ amount })}`),
};

// --- Accounts ---
export const Accounts = {
  user: (address: string) => api.get<UserAccount>(`/users/${address}`),
  userDonations: (address: string, page = 1, pageSize = 20) =>
    api.get<Paged<Donation>>(`/users/${address}/donations${qs({ page, pageSize })}`),
  userCampaigns: (address: string, page = 1, pageSize = 20) =>
    api.get<Paged<CampaignSummary>>(`/users/${address}/campaigns${qs({ page, pageSize })}`),
  userVotes: (address: string, page = 1, pageSize = 20) =>
    api.get<Paged<Vote>>(`/users/${address}/votes${qs({ page, pageSize })}`),
  updateMe: (body: { firstName?: string; lastName?: string; avatarUrl?: string; bio?: string }) =>
    api.patch<UserAccount>("/users/me", body),
};

// --- Donate / report / vote ---
export const Actions = {
  prepareDonate: (address: string, amount: string) =>
    api.post<PrepareDonateResult>(`/campaigns/${address}/prepare-donate`, { amount }),
  prepareWithdraw: (address: string) =>
    api.post<PreparedTx>(`/campaigns/${address}/prepare-withdraw`),
  report: (address: string, reason: string, documents: string[] = []) =>
    api.post<Report>(`/campaigns/${address}/reports`, { reason, documents }),
  myReports: (address: string) => api.get<Report[]>(`/campaigns/${address}/reports/mine`),
  prepareVote: (address: string, onChainId: number, isFor: boolean) =>
    api.post<PreparedTx>(`/campaigns/${address}/proposals/${onChainId}/prepare-vote`, { isFor }),
};

// --- Creator lifecycle ---
export const Creator = {
  createDraft: (body: DraftInput) => api.post<CampaignDetail>("/campaigns/draft", body),
  updateDraft: (id: string, body: Partial<DraftInput>) =>
    api.patch<CampaignDetail>(`/campaigns/draft/${id}`, body),
  submitDraft: (id: string) => api.post<{ message: string }>(`/campaigns/draft/${id}/submit`),
  deleteDraft: (id: string) => api.delete<{ message: string }>(`/campaigns/draft/${id}`),
  mine: (page = 1, pageSize = 20) =>
    api.get<Paged<CampaignSummary>>(`/campaigns/mine${qs({ page, pageSize })}`),
  myAppeals: () => api.get<Appeal[]>("/campaigns/mine/appeals"),
  appealCases: () => api.get<AppealCase[]>("/campaigns/mine/appeal-cases"),
  // chainId = the network the creator is publishing to (the campaign isn't linked yet, so it comes
  // from the connected wallet); the server falls back to the primary chain when omitted.
  publishAllowance: (id: string, chainId?: number) =>
    api.get<Allowance>(`/campaigns/draft/${id}/publish-allowance${qs({ chainId })}`),
  preparePublish: (id: string, chainId?: number) =>
    api.post<PrepareTxResult>(`/campaigns/draft/${id}/prepare-publish${qs({ chainId })}`),
  link: (draftId: string, cloneAddress: string, chainId: number) =>
    api.post<{ message: string }>("/campaigns/link", { draftId, cloneAddress, chainId }),
  // proposal loop + appeals
  prepareProposal: (address: string, ipfsCids: string[], amount: string, endAt: string) =>
    api.post<PreparedTx>(`/campaigns/${address}/proposals/prepare`, { ipfsCids, amount, endAt }),
  prepareExecute: (address: string) =>
    api.post<PreparedTx>(`/campaigns/${address}/proposals/prepare-execute`),
  prepareSync: (address: string) => api.post<PreparedTx>(`/campaigns/${address}/prepare-sync`),
  prepareCreatorFee: (address: string) =>
    api.post<PreparedTx>(`/campaigns/${address}/prepare-creator-fee`),
  appeal: (address: string, content: string, documents: string[] = []) =>
    api.post<Appeal>(`/campaigns/${address}/appeals`, { content, documents }),
  publishUpdate: (address: string, body: { title: string; body: string }) =>
    api.post<CampaignUpdate>(`/campaigns/${address}/updates`, body),
};

// --- Dev helpers (Development only on the server) ---
export const Dev = {
  /** Mint test MockUSDT to a wallet on a given chain (default Sepolia) so it can donate. */
  faucet: (wallet: string, amountUsdt?: number, chainId?: number) =>
    api.post<{ txHash: string; mintedUsdt: number; to: string }>("/dev/faucet", {
      wallet,
      amountUsdt,
      chainId,
    }),
};

// --- In-app notifications (auth) ---
export const Notifications = {
  unreadCount: () => api.get<{ count: number }>("/notifications/unread-count"),
  list: (page = 1, pageSize = 20) =>
    api.get<Paged<NotificationItem>>(`/notifications${qs({ page, pageSize })}`),
  markRead: (id: string) => api.post<{ message: string }>(`/notifications/${id}/read`),
  markAllRead: () => api.post<{ updated: number }>("/notifications/read-all"),
};

// --- Transactions ---
export const Transactions = {
  track: (txHash: string, type: TxType, campaignAddress?: string) =>
    api.post<{ message: string }>("/transactions/track", { txHash, type, campaignAddress }),
  status: (hash: string) => api.get<TransactionStatus>(`/transactions/${hash}`),
};

// --- Email upgrade (creators) — wallet-signature gated ---
export const AuthEmail = {
  requestOtp: (body: { email: string; walletAddress: string; message: string; signature: string }) =>
    api.post<{ message: string }>("/auth/email-verify", body, { withCredentials: true }),
  confirm: (body: { email: string; walletAddress: string; otp: string }) =>
    api.post<{ message: string }>("/auth/confirm-email", body, { withCredentials: true }),
};

// --- Media ---
export const Media = {
  // Permanent upload (IPFS when configured). Used for proposal/appeal docs whose CID goes on-chain.
  upload: (file: File) => {
    const fd = new FormData();
    fd.append("file", file);
    return api.post<MediaUploadResult>("/media/upload", fd);
  },
  // Temporary staging for campaign DRAFT images — NOT pinned to IPFS until the campaign is published.
  uploadTemp: (file: File) => {
    const fd = new FormData();
    fd.append("file", file);
    return api.post<MediaUploadResult>("/media/upload-temp", fd);
  },
};

// Note: admin/moderation endpoints (approve, reject, ban, suspend, reports queue)
// live in the separate admin web app and are intentionally not part of this client.
