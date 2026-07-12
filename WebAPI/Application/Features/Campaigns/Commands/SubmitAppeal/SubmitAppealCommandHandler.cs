using Application.DTOs.ModerationDTOs;
using Application.Exceptions;
using Application.Mappers;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.SubmitAppeal
{
    public class SubmitAppealCommandHandler : IRequestHandler<SubmitAppealCommand, AppealDto>
    {
        private readonly IUnitOfWork _uow;

        public SubmitAppealCommandHandler(IUnitOfWork uow) => _uow = uow;

        public async Task<AppealDto> Handle(SubmitAppealCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            // Appealable while in the admin's 24h window (UNDER_APPEAL) OR once suspended — a suspension
            // is a reversible web2 hide the creator may contest at any time (esp. when an admin suspends
            // directly, without ever opening an appeal window).
            var status = campaign.ModerationStatus;
            if (status != CampaignModerationStatus.UNDER_APPEAL && status != CampaignModerationStatus.SUSPENDED)
                throw new BusinessRuleViolationException(
                    "Chiến dịch này hiện không thể kháng nghị.", ErrorCodes.InvalidCampaignStatus);
            // The deadline only gates the pre-suspension window; SUSPENDED has no deadline.
            if (status == CampaignModerationStatus.UNDER_APPEAL
                && campaign.AppealDeadline is { } deadline && DateTime.UtcNow > deadline)
                throw new BusinessRuleViolationException(
                    "Thời hạn kháng nghị đã kết thúc.", ErrorCodes.InvalidCampaignStatus);

            if (await _uow.Moderation.AppealExistsForCampaignAsync(campaign.Id, ct))
                throw new BusinessRuleViolationException(
                    "Chiến dịch này đã có một kháng nghị được gửi trước đó.", ErrorCodes.AlreadyExists);

            var appeal = Appeal.Create(campaign.Id, request.CreatorWallet, request.Content, request.Documents, campaign.Title);
            await _uow.Moderation.AddAppealAsync(appeal);
            await _uow.SaveChangesAsync();

            var dto = appeal.ToDto();
            dto.CampaignAddress = campaign.OnChainAddress;
            dto.AppealDeadline = campaign.AppealDeadline;
            return dto;
        }
    }
}
