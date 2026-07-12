import { useReadContract } from "wagmi";
import { CHAIN_ID } from "@/lib/constants";

// Minimal fragment: the Campaign clone's `getDonation` view returns the caller's remaining,
// not-yet-withdrawn donation balance (the `donations[addr]` mapping). It drops to 0 the instant a
// refund `withdraw()` is mined, so it's the authoritative signal for whether a refund is still due.
const getDonationAbi = [
  {
    type: "function",
    name: "getDonation",
    stateMutability: "view",
    inputs: [{ name: "donor", type: "address" }],
    outputs: [{ name: "", type: "uint256" }],
  },
] as const;

/**
 * The connected donor's remaining refundable balance on the campaign at `campaignAddress`, read
 * straight from the clone on its own chain (authoritative — no indexer lag). Used to show the
 * "rút hoàn lại" button only while a refund is actually owed, and to detect when a withdraw has
 * settled (balance → 0). Pass `enabled` to skip the read when the campaign isn't refundable or the
 * user is signed out.
 */
export function useDonationBalance(
  campaignAddress?: string | null,
  donor?: `0x${string}`,
  chainId: number = CHAIN_ID,
  enabled = true,
) {
  const query = useReadContract({
    abi: getDonationAbi,
    address: (campaignAddress ?? undefined) as `0x${string}` | undefined,
    functionName: "getDonation",
    args: donor ? [donor] : undefined,
    chainId,
    query: { enabled: enabled && !!campaignAddress && !!donor },
  });

  return {
    /** Remaining refundable base-units; undefined while loading or disabled. */
    refundable: typeof query.data === "bigint" ? query.data : undefined,
    isLoading: query.isLoading,
    refetch: query.refetch,
  };
}
