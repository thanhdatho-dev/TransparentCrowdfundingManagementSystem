using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetPublishAllowance
{
    public class GetPublishAllowanceQueryHandler : IRequestHandler<GetPublishAllowanceQuery, AllowanceDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly IChainQueryService _chain;
        private readonly ITransactionBuilder _txBuilder;

        public GetPublishAllowanceQueryHandler(IUnitOfWork uow, IChainQueryService chain, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _chain = chain;
            _txBuilder = txBuilder;
        }

        public async Task<AllowanceDto> Handle(GetPublishAllowanceQuery request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByIdAsync(request.DraftId, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            var fee = campaign.FundingTarget * 5 / 100;
            var allowance = await _chain.GetAllowanceAsync(
                request.ChainId, request.CreatorWallet, _txBuilder.PlatformAddress(request.ChainId), ct);

            return new AllowanceDto
            {
                Required = fee.ToString(),
                Current = allowance.ToString(),
                NeedsApproval = allowance < fee
            };
        }
    }
}
