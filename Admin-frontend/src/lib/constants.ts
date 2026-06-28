// Chain + contract + domain constants. Multi-chain config-driven (mirrors the donor client):
// the active chain is picked by VITE_CHAIN_ID (default Sepolia) so the same build targets
// Sepolia or Polygon Amoy by env. Keep aligned with the backend's Web3 config.
interface ChainMeta {
  name: string;
  explorer: string;
  contracts: { mockUsdt: `0x${string}`; platform: `0x${string}` };
}

const CHAINS: Record<number, ChainMeta> = {
  11155111: {
    name: "Sepolia",
    explorer: "https://sepolia.etherscan.io",
    contracts: {
      mockUsdt: "0xcBe9d0D8dBF513cEb98C0CE99F566b7efA97E2C0",
      platform: "0x595c3D8bAA4F8FBEb6B53116Ef15E3DF5ff1Ee40",
    },
  },
  80002: {
    name: "Polygon Amoy",
    explorer: "https://amoy.polygonscan.com",
    contracts: {
      mockUsdt: "0xE6e732a87758A663bd14D6F7E6343CCF37d8Fead",
      platform: "0xf544f18cc35dB58190e25634339f842Ad915e43a",
    },
  },
};

export const CHAIN_ID = Number(import.meta.env.VITE_CHAIN_ID ?? 11155111);
const ACTIVE_CHAIN = CHAINS[CHAIN_ID] ?? CHAINS[11155111];
export const CHAIN_NAME = ACTIVE_CHAIN.name;
export const EXPLORER_URL = ACTIVE_CHAIN.explorer;

// In dev, relative URLs flow through the Vite proxy (vite.config.ts) — no CORS,
// self-signed cert accepted. In prod, VITE_API_BASE is the absolute backend origin.
export const API_BASE = import.meta.env.DEV
  ? ""
  : (import.meta.env.VITE_API_BASE ?? "").replace(/\/$/, "");

export const CONTRACTS = ACTIVE_CHAIN.contracts;

export const USDT_DECIMALS = 6;

export const CATEGORY_LABEL: Record<string, string> = {
  medical: "Y tế",
  education: "Giáo dục",
  disaster_relief: "Cứu trợ thiên tai",
  infrastructure: "Cơ sở hạ tầng",
  hardship: "Hoàn cảnh khó khăn",
};

// Unified `status` (backend §0.6): web2 phase, then effective chain state once published.
export const STATUS_LABEL: Record<string, string> = {
  DRAFT: "Bản nháp",
  PENDING: "Đang duyệt",
  REJECTED: "Bị từ chối",
  PUBLISHABLE: "Sẵn sàng phát hành",
  FUNDING: "Đang gây quỹ",
  ACTIVE: "Đang hoạt động",
  BANNED: "Đã bị cấm",
  COMPLETED: "Hoàn thành",
  FAIL: "Không đạt mục tiêu",
  EXPIRED: "Hết hạn",
};

export type Tone = "accent" | "info" | "neutral" | "danger" | "warn";

export const STATUS_TONE: Record<string, Tone> = {
  DRAFT: "neutral",
  PENDING: "warn",
  REJECTED: "danger",
  PUBLISHABLE: "accent",
  FUNDING: "accent",
  ACTIVE: "info",
  BANNED: "danger",
  COMPLETED: "accent",
  FAIL: "danger",
  EXPIRED: "warn",
};

// Moderation overlay (web2). NONE renders as nothing.
export const MODERATION_LABEL: Record<string, string> = {
  NONE: "Bình thường",
  REPORTED: "Bị báo cáo",
  UNDER_APPEAL: "Đang kháng nghị",
  BANNED: "Đã bị cấm",
  SUSPENDED: "Đã tạm ẩn",
};

export const MODERATION_TONE: Record<string, Tone> = {
  NONE: "neutral",
  REPORTED: "warn",
  UNDER_APPEAL: "info",
  BANNED: "danger",
  SUSPENDED: "danger",
};

export const PROPOSAL_STATES = ["VOTING", "APPROVED", "FAIL", "EXECUTED"] as const;

// --- Admin list-filter options (value sent to the API + display label) ---
export interface FilterOption {
  value: string;
  label: string;
}

// Awaiting review: campaign web2 review lifecycle. Default is PENDING; "ALL" spans the 3 review states.
export const REVIEW_STATUS_OPTIONS: FilterOption[] = [
  { value: "PENDING", label: "Chờ duyệt" },
  { value: "VERIFIED", label: "Đã duyệt" },
  { value: "REJECTED", label: "Bị từ chối" },
  { value: "ALL", label: "Tất cả" },
];

// Sort order by submission time for the review queue. Default is newest-first.
export const SORT_OPTIONS: FilterOption[] = [
  { value: "newest", label: "Mới nhất trước" },
  { value: "oldest", label: "Cũ nhất trước" },
];

// Reports handling state. "" = All (param omitted).
export const REPORT_STATUS_OPTIONS: FilterOption[] = [
  { value: "", label: "Tất cả" },
  { value: "OPEN", label: "Đang mở" },
  { value: "REVIEWING", label: "Đang xem xét" },
  { value: "RESOLVED", label: "Đã xử lý" },
  { value: "REJECTED", label: "Bị từ chối" },
];
export const REPORT_STATUS_LABEL: Record<string, string> = {
  OPEN: "Đang mở",
  REVIEWING: "Đang xem xét",
  RESOLVED: "Đã xử lý",
  REJECTED: "Bị từ chối",
};
export const REPORT_STATUS_TONE: Record<string, Tone> = {
  OPEN: "warn",
  REVIEWING: "info",
  RESOLVED: "accent",
  REJECTED: "danger",
};

// Appeal state. "" = All (param omitted).
export const APPEAL_STATUS_OPTIONS: FilterOption[] = [
  { value: "", label: "Tất cả" },
  { value: "SUBMITTED", label: "Đã gửi" },
  { value: "ACCEPTED", label: "Được chấp nhận" },
  { value: "REJECTED", label: "Bị từ chối" },
];
export const APPEAL_STATUS_LABEL: Record<string, string> = {
  SUBMITTED: "Đã gửi",
  ACCEPTED: "Được chấp nhận",
  REJECTED: "Bị từ chối",
};
export const APPEAL_STATUS_TONE: Record<string, Tone> = {
  SUBMITTED: "warn",
  ACCEPTED: "accent",
  REJECTED: "danger",
};
