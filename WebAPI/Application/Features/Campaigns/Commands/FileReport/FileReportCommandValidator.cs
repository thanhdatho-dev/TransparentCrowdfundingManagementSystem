using FluentValidation;

namespace Application.Features.Campaigns.Commands.FileReport
{
    public class FileReportCommandValidator : AbstractValidator<FileReportCommand>
    {
        public FileReportCommandValidator()
        {
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(2000);
        }
    }
}
