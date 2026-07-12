// Chain + contract + domain constants. Multi-chain config-driven: the active chain is
// chosen by VITE_CHAIN_ID (default Sepolia), so the same build targets Sepolia or Polygon
// Amoy by env. Keep this aligned with the backend's Web3 config (it serves one chain).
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
      platform: "0xb01C9aC0b8c3689087F14C3B06383eda0A173D65",
    },
  },
  80002: {
    name: "Polygon Amoy",
    explorer: "https://amoy.polygonscan.com",
    contracts: {
      mockUsdt: "0xE6e732a87758A663bd14D6F7E6343CCF37d8Fead",
      platform: "0x2A760E4D2fdb5155De573Eba4ABbD635b05B4365",
    },
  },
};

export const CHAIN_ID = Number(import.meta.env.VITE_CHAIN_ID ?? 11155111);
const ACTIVE_CHAIN = CHAINS[CHAIN_ID] ?? CHAINS[11155111];

export const CHAIN_NAME = ACTIVE_CHAIN.name;
// Block explorer for the active chain — used to link out to tx/address receipts.
export const EXPLORER_URL = ACTIVE_CHAIN.explorer;

// Chain ids we have contracts deployed on (used to validate a connected wallet's network).
export const SUPPORTED_CHAIN_IDS = Object.keys(CHAINS).map(Number);

// Per-chain lookups — prefer these over the global ACTIVE_CHAIN exports whenever the chain is
// known per-campaign (campaign.chainId), since one backend now serves both Sepolia and Amoy.
// Unknown ids fall back to the active chain so the UI degrades instead of throwing.
function chainMetaFor(chainId: number | null | undefined): ChainMeta {
  return (chainId != null && CHAINS[chainId]) || ACTIVE_CHAIN;
}
export function explorerFor(chainId: number | null | undefined): string {
  return chainMetaFor(chainId).explorer;
}
export function contractsFor(chainId: number | null | undefined): ChainMeta["contracts"] {
  return chainMetaFor(chainId).contracts;
}
export function chainNameFor(chainId: number | null | undefined): string {
  return chainMetaFor(chainId).name;
}

// In dev, use relative URLs so requests flow through the Vite proxy (see
// vite.config.ts) — this avoids CORS and the self-signed cert. In production,
// VITE_API_BASE is the absolute backend origin (or empty if served same-origin).
export const API_BASE = import.meta.env.DEV
  ? ""
  : (import.meta.env.VITE_API_BASE ?? "").replace(/\/$/, "");
export const HUB_URL = `${API_BASE}/hubs/campaigns`;
export const NOTIFICATION_HUB_URL = `${API_BASE}/hubs/notifications`;

export const CONTRACTS = ACTIVE_CHAIN.contracts;

export const USDT_DECIMALS = 6;

// IPFS gateway for resolving bare CIDs (e.g. proposal supporting-doc CIDs stored on-chain). Defaults
// to the Pinata gateway the backend pins to — the doc is content-addressed but served from where it's
// actually pinned, so it resolves reliably (a generic public gateway like ipfs.io must first find it
// on the DHT and often fails/times out for Pinata-only content). Override with VITE_IPFS_GATEWAY.
export const IPFS_GATEWAY = (
  import.meta.env.VITE_IPFS_GATEWAY ?? "https://gateway.pinata.cloud/ipfs/"
).replace(/\/?$/, "/");

// 5 fixed categories. Labels/blurbs/icons are presentation-only; `code` is the API contract.
export interface CategoryMeta {
  code: string;
  label: string;
  blurb: string;
}

export const CATEGORIES: CategoryMeta[] = [
  { code: "medical", label: "Y tế", blurb: "Chi phí điều trị, phẫu thuật và phục hồi." },
  { code: "education", label: "Giáo dục", blurb: "Học phí, trường học và cơ hội học tập." },
  { code: "disaster_relief", label: "Cứu trợ thiên tai", blurb: "Ứng phó khẩn cấp với khủng hoảng và mất mát." },
  { code: "infrastructure", label: "Cơ sở hạ tầng", blurb: "Giếng nước, đường sá, điện và công trình chung." },
  { code: "hardship", label: "Hoàn cảnh khó khăn", blurb: "Gia đình và cá nhân trong lúc khó khăn." },
];

export const CATEGORY_LABEL: Record<string, string> = Object.fromEntries(
  CATEGORIES.map((c) => [c.code, c.label]),
);

// On-chain CampaignState — render the effective `state`.
export const CAMPAIGN_STATES = [
  "FUNDING",
  "ACTIVE",
  "COMPLETED",
  "FAIL",
  "EXPIRED",
  "BANNED",
] as const;
export type CampaignState = (typeof CAMPAIGN_STATES)[number];

export const PROPOSAL_STATES = ["VOTING", "APPROVED", "FAIL", "EXECUTED"] as const;

// Tone for a campaign state badge: positive (live/done well), neutral, or negative.
export const STATE_TONE: Record<string, "accent" | "info" | "neutral" | "danger" | "warn"> = {
  FUNDING: "accent",
  ACTIVE: "info",
  COMPLETED: "accent",
  FAIL: "danger",
  EXPIRED: "warn",
  BANNED: "danger",
};

export const STATE_LABEL: Record<string, string> = {
  FUNDING: "Đang gây quỹ",
  ACTIVE: "Đang hoạt động",
  COMPLETED: "Hoàn thành",
  FAIL: "Không đạt mục tiêu",
  EXPIRED: "Hết hạn",
  BANNED: "Đã bị cấm",
};

// Unified `status` (backend 0.6): web2 phase then effective chain state.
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

export const STATUS_TONE: Record<string, "accent" | "info" | "neutral" | "danger" | "warn"> = {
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

// Web2 lifecycle (creator drafts).
export const WEB2_LABEL: Record<string, string> = {
  DRAFT: "Bản nháp",
  PENDING: "Đang duyệt",
  REJECTED: "Bị từ chối",
  VERIFIED: "Đã duyệt",
  PUBLISHED: "Đã phát hành",
};

// Spending proposal rules surfaced to creators (FRONTEND_API.md §6).
export const PROPOSAL_MIN_PCT = 5;
export const PROPOSAL_MAX_PCT = 20;
export const PROPOSAL_MIN_WINDOW_HOURS = 24;
export const PLATFORM_FEE_PCT = 5;
