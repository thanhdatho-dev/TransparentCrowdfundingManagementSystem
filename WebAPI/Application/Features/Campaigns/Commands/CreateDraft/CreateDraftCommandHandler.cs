using System.Numerics;
using Application.Common;
using Application.DTOs.CampaignDTOs;
using Application.Interfaces.Blockchain;
using Application.Mappers;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.CreateDraft
{
    public class CreateDraftCommandHandler : IRequestHandler<CreateDraftCommand, CampaignDetailDto>
    {
        // Platform pulls a 5% deposit fee of the funding target at publish (DEPOSIT_FEE on-chain).
        private const int DepositFeePercent = 5;

        private readonly IUnitOfWork _uow;
        private readonly IChainQueryService _chain;

        public CreateDraftCommandHandler(IUnitOfWork uow, IChainQueryService chain)
        {
            _uow = uow;
            _chain = chain;
        }

        public async Task<CampaignDetailDto> Handle(CreateDraftCommand request, CancellationToken ct)
        {
            var category = CampaignCategoryCodes.TryParse(request.Category)!.Value; // validated
            var target = BigInteger.Parse(request.FundingTarget);

            // Server-side guard mirroring the create form: the creator must hold enough USDT to back
            // the 5% deposit for this target — i.e. balance >= target * 5%. Blocks anyone bypassing the
            // UI from drafting a goal they could never publish (the deposit transferFrom would revert).
            var fee = target * DepositFeePercent / 100;
            var balance = await _chain.GetUsdtBalanceAsync(request.ChainId, request.CreatorWallet, ct);
            if (balance < fee)
                throw new BusinessRuleViolationException(
                    $"Số dư USDT không đủ để ký quỹ 5% cho mục tiêu này. Mục tiêu tối đa với số dư hiện tại là "
                    + $"{FormatUsdt(balance * 100 / DepositFeePercent)} USDT.",
                    ErrorCodes.InsufficientBalance);

            var campaign = Campaign.CreateDraft(
                request.CreatorWallet, request.Title, request.Description, category, target, request.EndAt.ToUniversalTime(), request.ChainId);

            if (request.ImageUrls.Count > 0)
                campaign.ReplaceImages(request.ImageUrls);

            await _uow.Campaigns.AddAsync(campaign);
            await _uow.SaveChangesAsync();

            return campaign.ToDetail(DateTime.UtcNow);
        }

        // Base units (6-decimal) → whole-USDT display, e.g. 20_000_000000 → "20,000".
        private static string FormatUsdt(BigInteger baseUnits) =>
            (baseUnits / OnChainConstants.OneUsdt).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
