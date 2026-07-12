import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { Accounts, Creator, Discovery } from "@/lib/endpoints";
import type { CampaignListParams } from "@/lib/endpoints";

export const qk = {
  categories: ["categories"] as const,
  campaigns: (p: CampaignListParams) => ["campaigns", p] as const,
  campaign: (address: string) => ["campaign", address] as const,
  donations: (address: string, page: number) => ["donations", address, page] as const,
  currentProposal: (address: string) => ["proposal-current", address] as const,
  proposals: (address: string) => ["proposals", address] as const,
  proposalVoters: (address: string, id: number) => ["proposal-voters", address, id] as const,
  updates: (address: string, page: number) => ["campaign-updates", address, page] as const,
  user: (address: string) => ["user", address] as const,
  userDonations: (address: string, page: number) => ["user-donations", address, page] as const,
  userCampaigns: (address: string, page: number) => ["user-campaigns", address, page] as const,
  userVotes: (address: string, page: number) => ["user-votes", address, page] as const,
  mine: (page: number) => ["mine", page] as const,
  myAppeals: ["my-appeals"] as const,
  appealCases: ["appeal-cases"] as const,
  // Wallet-scoped so one account never reads another's cached feed/badge after an account switch
  // in the same SPA session (the React Query cache is app-global and survives sign-out/in).
  notifications: (wallet: string, page: number) => ["notifications", wallet, page] as const,
  unreadCount: (wallet: string) => ["notifications-unread", wallet] as const,
};

export function useCampaignUpdates(address: string | undefined, page = 1) {
  return useQuery({
    queryKey: qk.updates(address ?? "", page),
    queryFn: () => Discovery.updates(address!, page),
    enabled: !!address,
    placeholderData: keepPreviousData,
  });
}

export function useCategories() {
  return useQuery({ queryKey: qk.categories, queryFn: () => Discovery.categories() });
}

export function useCampaigns(params: CampaignListParams) {
  return useQuery({
    queryKey: qk.campaigns(params),
    queryFn: ({ signal }) => Discovery.campaigns(params, signal),
    placeholderData: keepPreviousData,
  });
}

export function useCampaign(address: string | undefined) {
  return useQuery({
    queryKey: qk.campaign(address ?? ""),
    queryFn: ({ signal }) => Discovery.campaign(address!, signal),
    enabled: !!address,
  });
}

export function useDonations(address: string | undefined, page: number) {
  return useQuery({
    queryKey: qk.donations(address ?? "", page),
    queryFn: () => Discovery.donations(address!, page),
    enabled: !!address,
    placeholderData: keepPreviousData,
  });
}

export function useCurrentProposal(address: string | undefined) {
  return useQuery({
    queryKey: qk.currentProposal(address ?? ""),
    queryFn: () => Discovery.currentProposal(address!),
    enabled: !!address,
  });
}

export function useCampaignProposals(address: string | undefined) {
  return useQuery({
    queryKey: qk.proposals(address ?? ""),
    queryFn: () => Discovery.proposals(address!),
    enabled: !!address,
  });
}

export function useProposalVoters(address: string | undefined, onChainId: number | undefined, enabled = true) {
  return useQuery({
    queryKey: qk.proposalVoters(address ?? "", onChainId ?? -1),
    queryFn: () => Discovery.proposalVoters(address!, onChainId!),
    enabled: !!address && onChainId != null && enabled,
  });
}

export function useUser(address: string | undefined) {
  return useQuery({
    queryKey: qk.user(address ?? ""),
    queryFn: () => Accounts.user(address!),
    enabled: !!address,
  });
}

export function useUserDonations(address: string | undefined, page: number) {
  return useQuery({
    queryKey: qk.userDonations(address ?? "", page),
    queryFn: () => Accounts.userDonations(address!, page),
    enabled: !!address,
    placeholderData: keepPreviousData,
  });
}

export function useUserCampaigns(address: string | undefined, page: number) {
  return useQuery({
    queryKey: qk.userCampaigns(address ?? "", page),
    queryFn: () => Accounts.userCampaigns(address!, page),
    enabled: !!address,
    placeholderData: keepPreviousData,
  });
}

export function useMyCampaigns(page: number, enabled: boolean) {
  return useQuery({
    queryKey: qk.mine(page),
    queryFn: () => Creator.mine(page),
    enabled,
    placeholderData: keepPreviousData,
  });
}

export function useMyAppeals(enabled: boolean) {
  return useQuery({ queryKey: qk.myAppeals, queryFn: () => Creator.myAppeals(), enabled });
}

export function useAppealCases(enabled: boolean) {
  return useQuery({ queryKey: qk.appealCases, queryFn: () => Creator.appealCases(), enabled });
}
