// API DTO shapes the admin console consumes. Mirrors the backend Application DTOs.
// Amounts are 6-decimal USDT base-unit STRINGS. Enums are strings.

export interface ApiErrorBody {
  statusCode: number;
  message: string;
  errorCode: string;
  details?: unknown;
  timestamp?: string;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
}

// --- Auth ---
export interface NonceResponse {
  nonce: string;
  issuedAt: string;
  expiresAt: string;
}
export interface VerifyResponse {
  userId: string;
  accessToken: string;
}
export interface MeResponse {
  id: string;
  walletAddress: string;
  email?: string | null;
  emailConfirmed: boolean;
  createdAt: string;
}

// --- Campaigns ---
export interface CampaignSummary {
  id: string;
  address?: string | null;
  title: string;
  category: string;
  creatorWalletAddress: string;
  status: string;
  state: string;
  fundingTarget: string;
  fundedAmount: string;
  progressPercent: number;
  donorCount: number;
  endAt?: string | null;
  coverImageUrl?: string | null;
}

export interface CampaignDetail {
  id: string;
  address?: string | null;
  title: string;
  description: string;
  category: string;
  creatorWalletAddress: string;
  status: string;
  web2Status: string;
  moderationStatus: string;
  state: string;
  chainState: string;
  fundingTarget: string;
  fundedAmount: string;
  spentAmount: string;
  progressPercent: number;
  quorumPercent: number;
  donorCount: number;
  proposalCount: number;
  startAt?: string | null;
  endAt?: string | null;
  spendingDeadline?: string | null;
  publishedAt?: string | null;
  images: string[];
}

// --- Moderation ---
export interface Report {
  id: string;
  campaignId: string;
  campaignAddress?: string | null;
  reporterWalletAddress: string;
  reason: string;
  documents: string[];
  status: string;
  createdAt: string;
}

/** Reports rolled up per campaign — one triage row in the reports list. */
export interface ReportedCampaign {
  campaignId: string;
  campaignAddress?: string | null;
  campaignTitle: string;
  moderationStatus: string;
  totalReports: number;
  openCount: number;
  reviewingCount: number;
  resolvedCount: number;
  rejectedCount: number;
  distinctReporters: number;
  latestReportAt: string;
}

export interface Appeal {
  id: string;
  campaignId: string;
  campaignAddress?: string | null;
  campaignTitle?: string | null;
  creatorWalletAddress: string;
  content: string;
  documents: string[];
  status: string;
  createdAt: string;
  appealDeadline?: string | null;
}

export interface OwnerTxResult {
  txHash: string;
}
