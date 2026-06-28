using Application.Features.Campaigns.Commands.PrepareCreateProposal;
using FluentValidation.TestHelper;

namespace Application.Tests.Features.Campaigns.Commands.PrepareCreateProposal
{
    public class PrepareCreateProposalCommandValidatorTests
    {
        private readonly PrepareCreateProposalCommandValidator _validator = new();

        private static PrepareCreateProposalCommand Valid() =>
            new("0xabc", "0xcreator", ["cid1"], "1000000", DateTime.UtcNow.AddDays(2));

        [Fact]
        public void Validate_Valid_NoErrors() => _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

        [Fact]
        public void Validate_NoCids_HasError() =>
            _validator.TestValidate(Valid() with { IpfsCids = [] }).ShouldHaveValidationErrorFor(x => x.IpfsCids);

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("nope")]
        public void Validate_BadAmount_HasError(string amount) =>
            _validator.TestValidate(Valid() with { Amount = amount }).ShouldHaveValidationErrorFor(x => x.Amount);

        [Fact]
        public void Validate_WindowUnder24h_HasError() =>
            _validator.TestValidate(Valid() with { EndAt = DateTime.UtcNow.AddHours(1) }).ShouldHaveValidationErrorFor(x => x.EndAt);
    }
}
