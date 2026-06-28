using FluentValidation;

namespace Application.Features.Campaigns.Commands.SubmitAppeal
{
    public class SubmitAppealCommandValidator : AbstractValidator<SubmitAppealCommand>
    {
        public SubmitAppealCommandValidator()
        {
            RuleFor(x => x.Content).NotEmpty().MaximumLength(4000);
            // Supporting documents are optional evidence (media URLs/CIDs); cap count and length.
            RuleFor(x => x.Documents)
                .Must(d => d == null || d.Count <= 10)
                .WithMessage("Chỉ được đính kèm tối đa 10 tài liệu minh chứng.");
            RuleForEach(x => x.Documents).NotEmpty().MaximumLength(500);
        }
    }
}
