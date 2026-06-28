using Application.DTOs.AuthDTOs;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Users.Commands.UpdateProfile
{
    public class UpdateProfileCommandHandler : IRequestHandler<UpdateProfileCommand, UserAccountDto>
    {
        private readonly IUnitOfWork _uow;

        public UpdateProfileCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<UserAccountDto> Handle(UpdateProfileCommand request, CancellationToken ct)
        {
            var user = await _uow.Users.FindByNameAsync(request.Wallet)
                ?? throw new EntityNotFoundException("Không tìm thấy tài khoản.", ErrorCodes.NotFound);

            user.UpdateProfile(request.FirstName, request.LastName, request.AvatarUrl, request.Bio);

            if (!await _uow.Users.UpdateAsync(user))
                throw new BusinessRuleViolationException("Không thể cập nhật hồ sơ.", ErrorCodes.ValidationError);

            var addr = user.WalletAddress.Value;
            var donatedCount = await _uow.Donations.CountDistinctCampaignsByDonorAsync(addr, ct);
            var totalDonated = await _uow.Donations.TotalDonatedByAsync(addr, ct);
            var (_, createdCount) = await _uow.Campaigns.ListByCreatorAsync(addr, 1, 1, ct);

            return new UserAccountDto
            {
                WalletAddress = addr,
                IsRegistered = true,
                Email = user.Email?.ToString(),
                EmailConfirmed = user.EmailConfirmed,
                FirstName = user.FirstName,
                LastName = user.LastName,
                AvatarUrl = user.AvatarUrl,
                Bio = user.Bio,
                CampaignsDonatedCount = donatedCount,
                CampaignsCreatedCount = createdCount,
                TotalDonated = totalDonated.ToString()
            };
        }
    }
}
