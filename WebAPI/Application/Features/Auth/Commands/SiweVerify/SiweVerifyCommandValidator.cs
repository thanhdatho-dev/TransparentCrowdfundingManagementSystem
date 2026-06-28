using FluentValidation;

namespace Application.Features.Auth.Commands.SiweVerify
{
    public class SiweVerifyCommandValidator : AbstractValidator<SiweVerifyCommand>
    {
        public SiweVerifyCommandValidator()
        {
            RuleFor(x => x.Message).NotEmpty();
            RuleFor(x => x.Signature).NotEmpty();
        }
    }
}
