import { USDT_DECIMALS } from "./constants";

/**
 * Off-chain mirror of the on-chain default withdraw-policy matrix (CrowdFundingPlatform
 * `_defaultPolicy` / `_tierFor`). Per-proposal spend bounds depend on charity category and fund size:
 * urgent categories front-load the first tranche, infrastructure/education back-load it, and every
 * category shrinks as the fund grows. Mirrors the DEFAULTS only — an owner override applied on-chain
 * isn't reflected here; the contract stays the authoritative guard, this just powers the UI/pre-check.
 */

const SCALE = 10n ** BigInt(USDT_DECIMALS);
const TIER_SMALL_MAX = 10_000n * SCALE; // < 10k → Small
const TIER_MEDIUM_MAX = 100_000n * SCALE; // < 100k → Medium, else Large

export interface WithdrawPolicy {
  minPct: bigint;
  firstMaxPct: bigint;
  maxPct: bigint;
}

function tierFor(fundingTargetBase: bigint): 0 | 1 | 2 {
  if (fundingTargetBase < TIER_SMALL_MAX) return 0;
  if (fundingTargetBase < TIER_MEDIUM_MAX) return 1;
  return 2;
}

// [firstMaxPct, maxPct] per category code, indexed by tier (Small, Medium, Large).
const CELLS: Record<string, [number, number][]> = {
  medical: [[40, 35], [30, 25], [20, 20]],
  education: [[25, 30], [20, 25], [15, 20]],
  disaster_relief: [[50, 40], [35, 30], [25, 20]],
  infrastructure: [[15, 25], [12, 20], [10, 15]],
  hardship: [[30, 30], [25, 25], [20, 15]],
};
const MIN_BY_TIER = [5, 3, 2]; // anti-dust floor per tier

/** The withdraw policy for a campaign's category (snake_case code) and funding target (base units). */
export function withdrawPolicyFor(category: string, fundingTargetBase: bigint): WithdrawPolicy {
  const tier = tierFor(fundingTargetBase);
  const [first, max] = (CELLS[category] ?? CELLS.medical)[tier];
  return { minPct: BigInt(MIN_BY_TIER[tier]), firstMaxPct: BigInt(first), maxPct: BigInt(max) };
}
