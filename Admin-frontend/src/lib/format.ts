import { USDT_DECIMALS } from "./constants";

const SCALE = 10n ** BigInt(USDT_DECIMALS);

/** Format a 6-decimal base-unit string for display. Groups thousands, trims trailing zeros. */
export function formatUsdt(base: string | null | undefined, maxFractionDigits = 2): string {
  if (base == null || base === "") return "0";
  let value: bigint;
  try {
    value = BigInt(base);
  } catch {
    return "0";
  }
  const whole = value / SCALE;
  const frac = value % SCALE;
  const wholeStr = new Intl.NumberFormat("en-US").format(whole);
  if (maxFractionDigits === 0 || frac === 0n) return wholeStr;
  let fracStr = frac.toString().padStart(USDT_DECIMALS, "0").slice(0, maxFractionDigits);
  fracStr = fracStr.replace(/0+$/, "");
  return fracStr ? `${wholeStr}.${fracStr}` : wholeStr;
}

/** "1,250 USDT" convenience. */
export function usdt(base: string | null | undefined): string {
  return `${formatUsdt(base)} USDT`;
}

export function clampPct(pct: number | null | undefined): number {
  if (pct == null || Number.isNaN(pct)) return 0;
  return Math.max(0, Math.min(100, pct));
}

export function shortAddress(addr?: string | null, lead = 6, tail = 4): string {
  if (!addr) return "";
  if (addr.length <= lead + tail + 2) return addr;
  return `${addr.slice(0, lead)}…${addr.slice(-tail)}`;
}

export function isAddressEqual(a?: string | null, b?: string | null): boolean {
  if (!a || !b) return false;
  return a.toLowerCase() === b.toLowerCase();
}

export function formatDate(iso?: string | null): string {
  if (!iso) return "-";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "-";
  return new Intl.DateTimeFormat("en-US", { dateStyle: "medium" }).format(d);
}

export function formatDateTime(iso?: string | null): string {
  if (!iso) return "-";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "-";
  return new Intl.DateTimeFormat("en-US", { dateStyle: "medium", timeStyle: "short" }).format(d);
}

/** Relative time like "in 5 hr" / "3 hr ago". `now` injectable for testability. */
export function timeUntil(iso?: string | null, now: number = Date.now()): string {
  if (!iso) return "";
  const target = new Date(iso).getTime();
  if (Number.isNaN(target)) return "";
  const diffMs = target - now;
  const past = diffMs < 0;
  const abs = Math.abs(diffMs);
  const mins = Math.round(abs / 60000);
  const hours = Math.round(abs / 3_600_000);
  const days = Math.round(abs / 86_400_000);

  let phrase: string;
  if (mins < 1) return "vừa xong";
  else if (mins < 60) phrase = `${mins} phút`;
  else if (hours < 48) phrase = `${hours} giờ`;
  else phrase = `${days} ngày`;

  return past ? `${phrase} trước` : `sau ${phrase}`;
}
