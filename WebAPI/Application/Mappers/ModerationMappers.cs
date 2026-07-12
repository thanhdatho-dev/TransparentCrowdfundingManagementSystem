using System.Text.Json;
using Application.DTOs.ModerationDTOs;
using Domain.Entities;
using Domain.ReadModels;

namespace Application.Mappers
{
    /// <summary>Maps moderation entities (reports, appeals) to their API DTOs.</summary>
    public static class ModerationMappers
    {
        public static ReportedCampaignDto ToDto(this ReportedCampaignSummary s) => new()
        {
            CampaignId = s.CampaignId,
            CampaignAddress = s.CampaignAddress,
            CampaignTitle = s.CampaignTitle,
            ModerationStatus = s.ModerationStatus.ToString(),
            TotalReports = s.TotalReports,
            OpenCount = s.OpenCount,
            ReviewingCount = s.ReviewingCount,
            ResolvedCount = s.ResolvedCount,
            RejectedCount = s.RejectedCount,
            DistinctReporters = s.DistinctReporters,
            LatestReportAt = s.LatestReportAt
        };

        public static ReportDto ToDto(this Report r) => new()
        {
            Id = r.Id,
            CampaignId = r.CampaignId,
            CampaignAddress = r.Campaign?.OnChainAddress,
            ReporterWalletAddress = r.ReporterWalletAddress,
            Reason = r.Reason,
            Documents = DeserializeDocuments(r.DocumentsJson),
            Status = r.Status.ToString(),
            CreatedAt = r.CreatedAt
        };

        /// <summary>Anonymized report view for the creator's appeal — accusation only, no reporter.</summary>
        public static ReportReasonDto ToReasonDto(this Report r) => new()
        {
            Reason = r.Reason,
            Documents = DeserializeDocuments(r.DocumentsJson),
            Status = r.Status.ToString(),
            CreatedAt = r.CreatedAt
        };

        public static AppealDto ToDto(this Appeal a) => new()
        {
            Id = a.Id,
            CampaignId = a.CampaignId,
            CampaignAddress = a.Campaign?.OnChainAddress,
            CampaignTitle = a.Campaign?.Title,
            CreatorWalletAddress = a.CreatorWalletAddress,
            Content = a.Content,
            Documents = DeserializeDocuments(a.DocumentsJson),
            Status = a.Status.ToString(),
            CreatedAt = a.CreatedAt,
            AppealDeadline = a.Campaign?.AppealDeadline
        };

        private static List<string> DeserializeDocuments(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return [];
            try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
            catch { return []; }
        }
    }
}
