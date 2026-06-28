import { API_BASE, EXPLORER_URL, USDT_DECIMALS, explorerFor } from "./constants";

// --- USDT base-unit (6-decimal) string helpers. Never use JS number math for money. ---

const SCALE = 10n ** BigInt(USDT_DECIMALS);

/** Parse a human USDT input ("12.5") to base-unit string ("12500000"). Throws on malformed input. */
export function toBaseUnits(human: string): string {
  const trimmed = human.trim();
  if (!/^\d*(\.\d*)?$/.test(trimmed) || trimmed === "" || trimmed === ".") {
    throw new Error("Enter a valid amount");
  }
  const [whole, frac = ""] = trimmed.split(".");
  if (frac.length > USDT_DECIMALS) {
    throw new Error(`Max ${USDT_DECIMALS} decimal places`);
  }
  const padded = frac.padEnd(USDT_DECIMALS, "0");
  return (BigInt(whole || "0") * SCALE + BigInt(padded || "0")).toString();
}

/** Format a base-unit string for display. Groups thousands, trims trailing zeros. */
export function formatUsdt(
  base: string | null | undefined,
  opts: { maxFractionDigits?: number; compact?: boolean } = {},
): string {
  if (base == null || base === "") return "0";
  let value: bigint;
  try {
    value = BigInt(base);
  } catch {
    return "0";
  }
  const { maxFractionDigits = 2, compact = false } = opts;
  const whole = value / SCALE;
  const frac = value % SCALE;

  if (compact && whole >= 1000n) {
    const n = Number(whole);
    return new Intl.NumberFormat("en-US", {
      notation: "compact",
      maximumFractionDigits: 1,
    }).format(n);
  }

  const wholeStr = new Intl.NumberFormat("en-US").format(whole);
  if (maxFractionDigits === 0 || frac === 0n) return wholeStr;

  let fracStr = frac.toString().padStart(USDT_DECIMALS, "0").slice(0, maxFractionDigits);
  fracStr = fracStr.replace(/0+$/, "");
  return fracStr ? `${wholeStr}.${fracStr}` : wholeStr;
}

/** "1,250 USDT" convenience. */
export function usdt(base: string | null | undefined, opts?: { compact?: boolean }): string {
  return `${formatUsdt(base, opts)} USDT`;
}

/** Clamp a 0–100 progress to a safe integer-ish percent for bars. */
export function clampPct(pct: number | null | undefined): number {
  if (pct == null || Number.isNaN(pct)) return 0;
  return Math.max(0, Math.min(100, pct));
}

// --- Address / hash helpers ---

export function shortAddress(addr?: string | null, lead = 6, tail = 4): string {
  if (!addr) return "";
  if (addr.length <= lead + tail + 2) return addr;
  return `${addr.slice(0, lead)}…${addr.slice(-tail)}`;
}

export function isAddressEqual(a?: string | null, b?: string | null): boolean {
  if (!a || !b) return false;
  return a.toLowerCase() === b.toLowerCase();
}

/** True for a real on-chain tx hash (0x + 64 hex). Filters out synthetic placeholders like
 *  "reconciled:…" that the view-call reconciler writes for donations it backfills without a hash. */
export function isTxHash(hash?: string | null): boolean {
  return !!hash && /^0x[0-9a-fA-F]{64}$/.test(hash);
}

/** Block-explorer link to a transaction receipt. Pass the campaign's chainId for the right explorer
 *  (Sepolia vs Amoy); omit it to use the build's active chain. */
export function txUrl(hash: string, chainId?: number | null): string {
  return `${chainId == null ? EXPLORER_URL : explorerFor(chainId)}/tx/${hash}`;
}

/** Block-explorer link to an address. Pass the campaign's chainId for the right explorer. */
export function addressUrl(addr: string, chainId?: number | null): string {
  return `${chainId == null ? EXPLORER_URL : explorerFor(chainId)}/address/${addr}`;
}

// --- Time helpers ---

/**
 * Parse a backend timestamp to a correct UTC instant.
 *
 * The API serializes UTC DateTimes WITHOUT a timezone designator (EF reads them back as
 * Kind=Unspecified, e.g. "2026-07-17T11:08:00"). `new Date()` interprets such a bare date-time
 * as LOCAL time, so the value would render unconverted. We append "Z" when no designator is
 * present so the instant is read as UTC; Intl.DateTimeFormat (no explicit timeZone) then renders
 * it in the browser's local zone — Vietnam = UTC+7, etc. Strings that already carry "Z" or a
 * numeric offset, and date-only strings (already UTC per spec), are left untouched.
 */
export function parseUtc(iso: string): Date {
  const s = iso.trim();
  const needsZ = s.includes("T") && !/[zZ]$/.test(s) && !/[+-]\d{2}:?\d{2}$/.test(s);
  return new Date(needsZ ? `${s}Z` : s);
}

export function formatDate(iso?: string | null): string {
  if (!iso) return "-";
  const d = parseUtc(iso);
  if (Number.isNaN(d.getTime())) return "-";
  return new Intl.DateTimeFormat("en-US", { dateStyle: "medium" }).format(d);
}

export function formatDateTime(iso?: string | null): string {
  if (!iso) return "-";
  const d = parseUtc(iso);
  if (Number.isNaN(d.getTime())) return "-";
  return new Intl.DateTimeFormat("en-US", { dateStyle: "medium", timeStyle: "short" }).format(d);
}

/** Relative time like "in 5 days" / "3 hours ago". `now` is injectable for testability. */
export function timeUntil(iso?: string | null, now: number = Date.now()): string {
  if (!iso) return "";
  const target = parseUtc(iso).getTime();
  if (Number.isNaN(target)) return "";
  const diffMs = target - now;
  const past = diffMs < 0;
  const abs = Math.abs(diffMs);
  const mins = Math.round(abs / 60000);
  const hours = Math.round(abs / 3_600_000);
  const days = Math.round(abs / 86_400_000);

  let phrase: string;
  if (mins < 1) phrase = "vừa xong";
  else if (mins < 60) phrase = `${mins} phút`;
  else if (hours < 48) phrase = `${hours} giờ`;
  else phrase = `${days} ngày`;

  if (phrase === "vừa xong") return phrase;
  return past ? `${phrase} trước` : `sau ${phrase}`;
}

/** Days left as a positive integer; 0 if past or missing. */
export function daysLeft(iso?: string | null, now: number = Date.now()): number {
  if (!iso) return 0;
  const target = parseUtc(iso).getTime();
  if (Number.isNaN(target)) return 0;
  return Math.max(0, Math.ceil((target - now) / 86_400_000));
}

/** Resolve a media path to a URL. Relative paths route through the proxy in dev. */
export function mediaUrl(path?: string | null): string | null {
  if (!path) return null;
  if (/^https?:\/\//.test(path)) return path;
  return `${API_BASE}${path.startsWith("/") ? "" : "/"}${path}`;
}

/** Deterministic picsum fallback so empty campaigns still look intentional. */
export function fallbackCover(seed: string, w = 800, h = 500): string {
  const safe = encodeURIComponent(seed || "cairn");
  return `https://picsum.photos/seed/cairn-${safe}/${w}/${h}`;
}
