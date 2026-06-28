using FluentValidation;

namespace Application.Features.Auth.Commands.Refresh
{
    public class RefreshCommandValidator : AbstractValidator<RefreshCommand>
    {
        public RefreshCommandValidator()
        {
            // Only the cookie's refresh token is required; the rest is optional (see RefreshCommand).
            RuleFor(x => x.UsedRefreshToken)
                .NotEmpty();
        }
    }
}
