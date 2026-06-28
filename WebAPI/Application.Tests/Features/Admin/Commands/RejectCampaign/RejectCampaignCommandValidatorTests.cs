using Application.Features.Admin.Commands.RejectCampaign;
using FluentValidation.TestHelper;

namespace Application.Tests.Features.Admin.Commands.RejectCampaign
{
    public class RejectCampaignCommandValidatorTests
    {
        private readonly RejectCampaignCommandValidator _validator = new();

        [Fact]
        public void Validate_WithReason_NoErrors() =>
            _validator.TestValidate(new RejectCampaignCommand(Guid.NewGuid(), "admin", "reason")).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Validate_EmptyReason_HasError(string? reason) =>
            _validator.TestValidate(new RejectCampaignCommand(Guid.NewGuid(), "admin", reason!)).ShouldHaveValidationErrorFor(x => x.Reason);
    }
}
