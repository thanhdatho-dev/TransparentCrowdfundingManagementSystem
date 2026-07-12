// API response/request shapes — mirrors FRONTEND_API.md §7.
// All money amounts are 6-decimal USDT base-unit STRINGS. Never parse as number.

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
}

export interface ApiErrorBody {
  statusCode: number;
  message: string;
  errorCode: string;
  details: unknown;
  timestamp: string;
}

export interface PreparedTx {
  to: string;
  data: string;
  value: string;
  chainId: number;
}

export interface PrepareDonateResult {
  needsApproval: boolean;
  approve?: PreparedTx;
  donate: PreparedTx;
  amount: string;
}

export interface PrepareTxResult {
  needsApproval: boolean;
  approve?: PreparedTx;
  transaction: PreparedTx;
}

export interface Allowance {
  required: string;
  current: string;
  needsApproval: boolean;
}

export interface CampaignSummary {
  id: string;
  address: string | null;
  /** Chain the campaign lives on (0 until linked on-chain). Drives explorer/contract/wallet routing. */
  chainId: number;
  title: string;
  category: string;
  creatorWalletAddress: string;
  // Unified lifecycle: DRAFT|PENDING|REJECTED|PUBLISHABLE while web2-only, then the
  // effective chain state FUNDING|ACTIVE|BANNED|COMPLETED|FAIL|EXPIRED once published.
  status: string;
  state: string;
  fundingTarget: string;
  fundedAmount: string;
  progressPercent: number;
  donorCount: number;
  endAt: string | null;
  coverImageUrl: string | null;
}

export interface CampaignDetail {
  id: string;
  address: string | null;
  /** Chain the campaign lives on (0 until linked on-chain). Drives explorer/contract/wallet routing. */
  chainId: number;
  title: string;
  description: string;
  category: string;
  creatorWalletAddress: string;
  status: string; // unified lifecycle (see CampaignSummary.status) — prefer for display
  web2Status: string; // DRAFT|PENDING|REJECTED|VERIFIED|PUBLISHED
  moderationStatus: string; // NONE|REPORTED|UNDER_APPEAL|SUSPENDED|BANNED
  state: string; // effective on-chain state — RENDER THIS
  chainState: string; // raw last-indexed on-chain state
  fundingTarget: string;
  fundedAmount: string;
  spentAmount: string;
  progressPercent: number;
  quorumPercent: number;
  donorCount: number;
  proposalCount: number;
  startAt: string | null;
  endAt: string | null;
  spendingDeadline: string | null;
  publishedAt: string | null;
  images: string[];
}

export interface Donation {
  id: string;
  campaignId: string;
  chainId: number;
  campaignAddress: string;
  donorWalletAddress: string;
  amount: string;
  donatedAt: string;
  txHash: string;
  blockNumber: number;
}

export interface Vote {
  proposalId: string;
  campaignId: string;
  chainId: number;
  voterWalletAddress: string;
  isFor: boolean;
  weight: string;
  votedAt: string;
  txHash: string;
}

export interface Proposal {
  id: string;
  campaignId: string;
  onChainProposalId: number;
  amount: string;
  forVotes: string;
  againstVotes: string;
  startAt: string;
  endAt: string;
  state: string; // effective outcome — VOTING|APPROVED|FAIL|EXECUTED (resolves on quorum, render this)
  chainState: string; // raw on-chain state (VOTING until finalized) — drives voting window + execute gating
  ipfsCids: string[];
  quorumPercent: number;
  quorumProgress: number; // 0–100, participation toward quorum
}

export interface ProposalVoters {
  onChainProposalId: number;
  forWeight: string;
  againstWeight: string;
  forCount: number;
  againstCount: number;
  votes: Vote[];
}

export interface CategoryCount {
  code: string;
  count: number;
}

export interface Report {
  id: string;
  campaignId: string;
  campaignAddress: string | null;
  reporterWalletAddress: string;
  reason: string;
  documents: string[];
  status: string;
  createdAt: string;
}

export interface Appeal {
  id: string;
  campaignId: string;
  campaignAddress: string | null;
  documents: string[];
  creatorWalletAddress: string;
  content: string;
  status: string;
  createdAt: string;
  appealDeadline: string | null;
}

// A donor report shown to the creator during their appeal — accusation only, reporter omitted.
export interface ReportReason {
  reason: string;
  documents: string[];
  status: string;
  createdAt: string;
}

// One row on the creator's appeal page: a campaign open for appeal (or with a past appeal).
export interface AppealCase {
  campaignId: string;
  campaignTitle: string;
  campaignAddress: string | null;
  moderationStatus: string;
  appealDeadline: string | null;
  canAppeal: boolean;
  appeal: Appeal | null;
  reports: ReportReason[];
}

export interface UserAccount {
  walletAddress: string;
  isRegistered: boolean;
  email: string | null;
  emailConfirmed: boolean;
  firstName: string | null;
  lastName: string | null;
  avatarUrl: string | null;
  bio: string | null;
  campaignsDonatedCount: number;
  campaignsCreatedCount: number;
  totalDonated: string;
}

export interface TransactionStatus {
  txHash: string;
  type: string;
  status: string; // PENDING|CONFIRMED|FAILED
  fromAddress: string;
  campaignAddress: string | null;
  blockNumber: number | null;
  createdAt: string;
  confirmedAt: string | null;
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

export interface MediaUploadResult {
  url: string;
  cid?: string;
}

// --- Request bodies ---
export interface DraftInput {
  title: string;
  description: string;
  category: string;
  fundingTarget: string;
  endAt: string;
  imageUrls: string[];
  /** Network the campaign will accept donations on once published. */
  chainId: number;
}

export interface NotificationItem {
  id: string;
  type: string;
  title: string;
  message: string;
  link?: string | null;
  isRead: boolean;
  createdAt: string;
}

export interface CampaignUpdate {
  id: string;
  campaignId: string;
  authorWallet: string;
  title: string;
  body: string;
  createdAt: string;
}

export type TxType =
  | "donate"
  | "publish"
  | "vote"
  | "proposal"
  | "withdraw"
  | "execute"
  | "sync"
  | "creator-fee";
