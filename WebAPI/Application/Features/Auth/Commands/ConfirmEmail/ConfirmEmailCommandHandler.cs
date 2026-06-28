using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using Domain.ValueObjects;
using MediatR;

namespace Application.Features.Auth.Commands.ConfirmEmail
{
    public class ConfirmEmailCommandHandler : IRequestHandler<ConfirmEmailCommand, Unit>
    {
        private readonly ICacheService _cache;
        private readonly IUnitOfWork _uow;

        public ConfirmEmailCommandHandler(ICacheService cache, IUnitOfWork uow)
        {
            _cache = cache;
            _uow = uow;
        }

        public async Task<Unit> Handle(ConfirmEmailCommand request, CancellationToken ct)
        {
            // Normalize inputs up front so cache lookups match the values written by VerifyEmail,
            // which stores the canonical (lowercased) wallet address and email.
            var wallet = WalletAddress.Create(request.WalletAddress);
            var email = Email.Create(request.Email);

            // Validate email verification context
            if (wallet.Value != await _cache.GetAsync($"email-verify:{email.Value}"))
                throw new BusinessRuleViolationException(
                    "Phiên xác minh email không hợp lệ.",
                    ErrorCodes.Forbidden);

            // Verify OTP
            if (request.OTP != await _cache.GetAsync($"otp:{email.Value}"))
                throw new BusinessRuleViolationException(
                    "Mã OTP không đúng.",
                    ErrorCodes.OTPMismatch);

            // Delete current context and otp in db
            await _cache.DeleteAsync($"otp:{email.Value}");
            await _cache.DeleteAsync($"email-verify:{email.Value}");

            // Wallet-first model: SIWE has almost always already provisioned this account, so we
            // ATTACH+CONFIRM the email on the existing record. Only fall back to creating one if
            // the email flow somehow ran before any SIWE login.
            var existing = await _uow.Users.FindByNameAsync(wallet.Value);
            if (existing is not null)
            {
                existing.ConfirmEmailAddress(email);
                if (!await _uow.Users.UpdateAsync(existing))
                    throw new BusinessRuleViolationException(
                        "Không thể xác nhận email cho tài khoản này.", ErrorCodes.EmailAlreadyUsed);
            }
            else
            {
                var user = User.Register(wallet, email);
                await _uow.Users.CreateAsync(user);
            }

            return Unit.Value;
        }
    }
}
