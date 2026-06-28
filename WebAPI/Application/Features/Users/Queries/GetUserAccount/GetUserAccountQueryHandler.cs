using Application.DTOs.AuthDTOs;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using MediatR;

namespace Application.Features.Users.Queries.GetUserAccount
{
    public class GetUserAccountQueryHandler : IRequestHandler<GetUserAccountQuery, UserAccountDto>
    {
        private readonly IUnitOfWork _uow;

        public GetUserAccountQueryHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<UserAccountDto> Handle(GetUserAccountQuery request, CancellationToken ct)
        {
            if (!WalletAddress.TryCreate(request.Address, out var wallet))
                throw new BusinessRuleViolationException("Địa chỉ ví không hợp lệ.", ErrorCodes.InvalidAddress);
            var addr = wallet!.Value;

            // The account row is optional: an address may have on-chain activity without ever
            // registering. We still surface its stats; profile fields stay null in that case.
            var user = await _uow.Users.FindByNameAsync(addr);

            var donatedCount = await _uow.Donations.CountDistinctCampaignsByDonorAsync(addr, ct);
            var totalDonated = await _uow.Donations.TotalDonatedByAsync(addr, ct);
            var (_, createdCount) = await _uow.Campaigns.ListByCreatorAsync(addr, 1, 1, ct);

            return new UserAccountDto
            {
                WalletAddress = addr,
                IsRegistered = user is not null,
                Email = user?.Email?.ToString(),
                EmailConfirmed = user?.EmailConfirmed ?? false,
                FirstName = user?.FirstName,
                LastName = user?.LastName,
                AvatarUrl = user?.AvatarUrl,
                Bio = user?.Bio,
                CampaignsDonatedCount = donatedCount,
                CampaignsCreatedCount = createdCount,
                TotalDonated = totalDonated.ToString()
            };
        }
    }
}
