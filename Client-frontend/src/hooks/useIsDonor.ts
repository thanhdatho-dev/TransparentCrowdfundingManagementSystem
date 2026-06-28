import { useReadContract } from "wagmi";
import { CHAIN_ID } from "@/lib/constants";

// Minimal fragment: the Campaign clone's `isDonor` view mirrors the on-chain `onlyDonor`
// gate (the `donors[addr]` mapping) — the exact condition required to cast a vote.
const isDonorAbi = [
  {
    type: "function",
    name: "isDonor",
    stateMutability: "view",
    inputs: [{ name: "donor", type: "address" }],
    outputs: [{ name: "", type: "bool" }],
  },
] as const;

/**
 * Whether `donor` has contributed to the campaign at `campaignAddress` (and may therefore vote).
 * Reads the campaign clone directly on its own chain so the answer is authoritative — the backend
 * `[donor]` policy and the contract `onlyDonor` modifier enforce the same thing; this lets the UI
 * hide vote actions a non-donor could never complete. Pass `enabled` to skip the read when the
 * voting window is closed or the user is signed out.
 */
export function useIsDonor(
  campaignAddress?: string | null,
  donor?: `0x${string}`,
  chainId: number = CHAIN_ID,
  enabled = true,
) {
  const query = useReadContract({
    abi: isDonorAbi,
    address: (campaignAddress ?? undefined) as `0x${string}` | undefined,
    functionName: "isDonor",
    args: donor ? [donor] : undefined,
    chainId,
    query: { enabled: enabled && !!campaignAddress && !!donor },
  });

  return {
    /** true / false once resolved; undefined while loading or disabled. */
    isDonor: typeof query.data === "boolean" ? query.data : undefined,
    isLoading: query.isLoading,
    refetch: query.refetch,
  };
}
