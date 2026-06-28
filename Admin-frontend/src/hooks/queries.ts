import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Approvals, Discovery, Moderation, Reports } from "@/lib/endpoints";

export const keys = {
  pending: (status: string | undefined, sort: string, page: number) =>
    ["pending", status ?? "PENDING", sort, page] as const,
  review: (id: string) => ["review", id] as const,
  reports: (status: string | undefined, page: number) => ["reports", status ?? "all", page] as const,
  reportedCampaigns: (status: string | undefined, page: number) =>
    ["reported-campaigns", status ?? "all", page] as const,
  campaignReports: (campaignId: string, status: string | undefined, page: number) =>
    ["campaign-reports", campaignId, status ?? "all", page] as const,
  report: (id: string) => ["report", id] as const,
  appeals: (status: string | undefined, page: number) => ["appeals", status ?? "all", page] as const,
  appeal: (id: string) => ["appeal", id] as const,
  campaign: (idOrAddress: string) => ["campaign", idOrAddress] as const,
};

const PAGE_SIZE = 20;

export function usePending(status: string | undefined, sort: string, page: number) {
  return useQuery({
    queryKey: keys.pending(status, sort, page),
    queryFn: ({ signal }) => Approvals.pending(status, { page, pageSize: PAGE_SIZE }, sort, signal),
  });
}

export function useReview(id: string | undefined) {
  return useQuery({
    queryKey: keys.review(id ?? ""),
    queryFn: ({ signal }) => Approvals.review(id!, signal),
    enabled: !!id,
  });
}

export function useReports(status: string | undefined, page: number) {
  return useQuery({
    queryKey: keys.reports(status, page),
    queryFn: ({ signal }) => Reports.list(status, { page, pageSize: PAGE_SIZE }, signal),
  });
}

/** Triage list: reports rolled up per campaign. */
export function useReportedCampaigns(status: string | undefined, page: number) {
  return useQuery({
    queryKey: keys.reportedCampaigns(status, page),
    queryFn: ({ signal }) => Reports.byCampaign(status, { page, pageSize: PAGE_SIZE }, signal),
  });
}

/** The reports filed against one campaign (detail view). */
export function useCampaignReports(
  campaignId: string | undefined,
  status: string | undefined,
  page: number,
) {
  return useQuery({
    queryKey: keys.campaignReports(campaignId ?? "", status, page),
    queryFn: ({ signal }) =>
      Reports.list(status, { page, pageSize: PAGE_SIZE }, signal, campaignId!),
    enabled: !!campaignId,
  });
}

export function useReport(id: string | undefined) {
  return useQuery({
    queryKey: keys.report(id ?? ""),
    queryFn: ({ signal }) => Reports.detail(id!, signal),
    enabled: !!id,
  });
}

export function useAppeals(status: string | undefined, page: number) {
  return useQuery({
    queryKey: keys.appeals(status, page),
    queryFn: ({ signal }) => Moderation.appeals(status, { page, pageSize: PAGE_SIZE }, signal),
  });
}

export function useAppeal(id: string | undefined) {
  return useQuery({
    queryKey: keys.appeal(id ?? ""),
    queryFn: ({ signal }) => Moderation.appeal(id!, signal),
    enabled: !!id,
  });
}

export function useCampaign(idOrAddress: string | undefined) {
  return useQuery({
    queryKey: keys.campaign(idOrAddress ?? ""),
    queryFn: ({ signal }) => Discovery.campaign(idOrAddress!, signal),
    enabled: !!idOrAddress,
  });
}

/** Invalidate the admin lists after any moderation/approval action. */
export function useInvalidateAdmin() {
  const qc = useQueryClient();
  return () => {
    qc.invalidateQueries({ queryKey: ["pending"] });
    qc.invalidateQueries({ queryKey: ["reports"] });
    qc.invalidateQueries({ queryKey: ["reported-campaigns"] });
    qc.invalidateQueries({ queryKey: ["campaign-reports"] });
    qc.invalidateQueries({ queryKey: ["appeals"] });
    qc.invalidateQueries({ queryKey: ["review"] });
    qc.invalidateQueries({ queryKey: ["campaign"] });
  };
}

// --- Mutations ---
export function useApprove() {
  return useMutation({ mutationFn: (id: string) => Approvals.approve(id) });
}
export function useReject() {
  return useMutation({
    mutationFn: ({ id, reason }: { id: string; reason: string }) => Approvals.reject(id, reason),
  });
}
export function useBan() {
  return useMutation({ mutationFn: (address: string) => Moderation.ban(address) });
}
export function useUnsuspend() {
  return useMutation({ mutationFn: (address: string) => Moderation.unsuspend(address) });
}
export function useOpenAppeal() {
  return useMutation({ mutationFn: (address: string) => Moderation.openAppeal(address) });
}
export function useResolveAppeal() {
  return useMutation({
    mutationFn: ({ id, accept }: { id: string; accept: boolean }) => Moderation.resolveAppeal(id, accept),
  });
}
export function useSuspend() {
  return useMutation({ mutationFn: (address: string) => Moderation.suspend(address) });
}
export function useUpdateReportStatus() {
  return useMutation({
    mutationFn: ({ id, status }: { id: string; status: string }) => Reports.updateStatus(id, status),
  });
}
export function useBulkUpdateReportStatus() {
  return useMutation({
    mutationFn: ({ campaignId, status }: { campaignId: string; status: string }) =>
      Reports.bulkUpdate(campaignId, status),
  });
}
