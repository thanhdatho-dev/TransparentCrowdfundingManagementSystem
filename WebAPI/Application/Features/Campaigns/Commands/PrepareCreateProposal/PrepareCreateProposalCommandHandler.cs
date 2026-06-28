using System.Numerics;
using System.Text;
using Application.DTOs.Blockchain;
using Application.Exceptions;
using Application.Interfaces.Blockchain;
using Domain.Constants;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using MediatR;

namespace Application.Features.Campaigns.Commands.PrepareCreateProposal
{
    public class PrepareCreateProposalCommandHandler : IRequestHandler<PrepareCreateProposalCommand, PreparedTransactionDto>
    {
        private readonly IUnitOfWork _uow;
        private readonly ITransactionBuilder _txBuilder;

        public PrepareCreateProposalCommandHandler(IUnitOfWork uow, ITransactionBuilder txBuilder)
        {
            _uow = uow;
            _txBuilder = txBuilder;
        }

        public async Task<PreparedTransactionDto> Handle(PrepareCreateProposalCommand request, CancellationToken ct)
        {
            var campaign = await _uow.Campaigns.GetByAddressAsync(request.Address, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch.", ErrorCodes.CampaignNotFound);

            if (!string.Equals(campaign.CreatorWalletAddress, request.CreatorWallet, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Bạn không phải chủ của chiến dịch này.", ErrorCodes.Forbidden);

            if (string.IsNullOrEmpty(campaign.OnChainAddress))
                throw new BusinessRuleViolationException("Chiến dịch chưa được phát hành on-chain.", ErrorCodes.InvalidCampaignStatus);

            var amount = BigInteger.Parse(request.Amount); // validator guarantees positive integer

            // Mirror the contract's 5–20%-of-target spending-request bound.
            var min = campaign.FundingTarget * 5 / 100;
            var max = campaign.FundingTarget * 20 / 100;
            if (amount < min || amount > max)
                throw new BusinessRuleViolationException(
                    "Số tiền đề xuất chi tiêu phải nằm trong khoảng 5%–20% mục tiêu gây quỹ.", ErrorCodes.InvalidAmount);

            var cids = request.IpfsCids.Select(c => (byte[])Encoding.UTF8.GetBytes(c)).ToList();
            var endAtUnix = (BigInteger)new DateTimeOffset(request.EndAt.ToUniversalTime(), TimeSpan.Zero).ToUnixTimeSeconds();

            return _txBuilder.BuildCreateProposal(campaign.ChainId, campaign.OnChainAddress, cids, amount, endAtUnix);
        }
    }
}
