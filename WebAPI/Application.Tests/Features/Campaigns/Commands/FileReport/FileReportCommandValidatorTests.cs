using Application.Features.Campaigns.Commands.FileReport;
using FluentValidation.TestHelper;

namespace Application.Tests.Features.Campaigns.Commands.FileReport
{
    public class FileReportCommandValidatorTests
    {
        private readonly FileReportCommandValidator _validator = new();

        [Fact]
        public void Validate_ValidReason_NoErrors() =>
            _validator.TestValidate(new FileReportCommand("0xabc", "0xdef", "valid reason"))
                .ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Validate_EmptyReason_HasError(string? reason) =>
            _validator.TestValidate(new FileReportCommand("0xabc", "0xdef", reason!))
                .ShouldHaveValidationErrorFor(x => x.Reason);
    }
}
