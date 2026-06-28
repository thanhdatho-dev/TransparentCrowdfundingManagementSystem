using System.Numerics;
using Application.Common;
using Application.DTOs.CampaignDTOs;
using Domain.Entities;

namespace Application.Mappers
{
    public static class CampaignMappers
    {
        public static CampaignSummaryDto ToSummary(this Campaign c, DateTime utcNow) => new()
        {
            Id = c.Id,
            Address = c.OnChainAddress,
            ChainId = c.ChainId,
            Title = c.Title,
            Category = c.Category.Code(),
            CreatorWalletAddress = c.CreatorWalletAddress,
            Status = c.DisplayStatus(utcNow).ToString(),
            State = c.EffectiveState(utcNow).ToString(),
            FundingTarget = c.FundingTarget.ToString(),
            FundedAmount = c.FundedAmount.ToString(),
            ProgressPercent = Progress(c.FundedAmount, c.FundingTarget),
            DonorCount = c.DonorCount,
            EndAt = c.EndAt,
            CoverImageUrl = c.Images.OrderBy(i => i.SortOrder).FirstOrDefault()?.Url
        };

        public static CampaignDetailDto ToDetail(this Campaign c, DateTime utcNow) => new()
        {
            Id = c.Id,
            Address = c.OnChainAddress,
            ChainId = c.ChainId,
            Title = c.Title,
            Description = c.Description,
            Category = c.Category.Code(),
            CreatorWalletAddress = c.CreatorWalletAddress,
            Status = c.DisplayStatus(utcNow).ToString(),
            Web2Status = c.Web2Status.ToString(),
            ModerationStatus = c.ModerationStatus.ToString(),
            State = c.EffectiveState(utcNow).ToString(),
            ChainState = c.ChainState.ToString(),
            FundingTarget = c.FundingTarget.ToString(),
            FundedAmount = c.FundedAmount.ToString(),
            SpentAmount = c.SpentAmount.ToString(),
            ProgressPercent = Progress(c.FundedAmount, c.FundingTarget),
            QuorumPercent = c.QuorumPercent,
            DonorCount = c.DonorCount,
            ProposalCount = c.ProposalCount,
            StartAt = c.StartAt,
            EndAt = c.EndAt,
            SpendingDeadline = c.SpendingDeadline,
            PublishedAt = c.PublishedAt,
            Images = c.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).ToList()
        };

        private static double Progress(BigInteger funded, BigInteger target)
        {
            if (target <= BigInteger.Zero) return 0;
            var pct = (double)funded / (double)target * 100d;
            return Math.Round(Math.Min(pct, 100d), 2);
        }
    }
}
