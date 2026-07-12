using FluentValidation;

namespace Application.Features.Campaigns.Commands.FileReport
{
    public class FileReportCommandValidator : AbstractValidator<FileReportCommand>
    {
        public FileReportCommandValidator()
        {
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(2000);
            // Supporting evidence is optional (image/PDF URLs or CIDs); cap count and length.
            RuleFor(x => x.Documents)
                .Must(d => d == null || d.Count <= 10)
                .WithMessage("Chỉ được đính kèm tối đa 10 tài liệu minh chứng.");
            RuleForEach(x => x.Documents).NotEmpty().MaximumLength(500);
        }
    }
}
