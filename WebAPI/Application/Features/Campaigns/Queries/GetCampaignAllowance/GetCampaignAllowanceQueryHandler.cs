using System.Numerics;
using Application.DTOs.Blockchain;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Queries.GetCampaignAllowance
{
    public class GetCampaignAllowanceQueryHandler : IRequestHandler<GetCampaignAllowanceQuery, AllowanceDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly IChainQueryService _chain;

        public GetCampaignAllowanceQueryHandler(IUnitOfWork uow, IChainQueryService chain)
        {
            _uow = uow;
            _chain = chain;
        }

        public async Task<AllowanceDto> Handle(GetCampaignAllowanceQuery request, CancellationToken ct)
        {
            var campaign = request.Address.ToLowerInvariant();
            var donor = request.Donor.ToLowerInvariant();

            // Allowance must be read on the campaign's own chain.
            var record = await _uow.Campaigns.GetByAddressAsync(campaign, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            // The campaign clone is the ERC20 spender for donations.
            var allowance = await _chain.GetAllowanceAsync(record.ChainId, donor, campaign, ct);

            // With a target amount we can say precisely; without one, an approve is needed
            // whenever the donor has granted nothing yet.
            var hasAmount = BigInteger.TryParse(request.Amount, out var required) && required > BigInteger.Zero;
            var needsApproval = hasAmount ? allowance < required : allowance <= BigInteger.Zero;

            return new AllowanceDto
            {
                Required = hasAmount ? required.ToString() : "0",
                Current = allowance.ToString(),
                NeedsApproval = needsApproval
            };
        }
    }
}
