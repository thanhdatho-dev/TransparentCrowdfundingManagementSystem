using Application.Features.Campaigns.Commands.CreateDraft;
using FluentValidation.TestHelper;

namespace Application.Tests.Features.Campaigns.Commands.CreateDraft
{
    public class CreateDraftCommandValidatorTests
    {
        private readonly CreateDraftCommandValidator _validator = new();

        private static CreateDraftCommand Valid() => new(
            "0x1111111111111111111111111111111111111111", "Title", "Story", "medical",
            "100000000", DateTime.UtcNow.AddDays(30), [], Domain.Constants.OnChainConstants.SepoliaChainId);

        [Fact]
        public void Validate_ValidCommand_HasNoErrors()
        {
            _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_UnknownCategory_HasError()
        {
            var result = _validator.TestValidate(Valid() with { Category = "weather" });
            result.ShouldHaveValidationErrorFor(x => x.Category);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("abc")]
        [InlineData("50000000")]  // 50 USDT — below the 100 USDT contract minimum
        [InlineData("99999999")]  // 99.99 USDT — just below the minimum
        public void Validate_NonPositiveUnparsableOrBelowMinTarget_HasError(string target)
        {
            var result = _validator.TestValidate(Valid() with { FundingTarget = target });
            result.ShouldHaveValidationErrorFor(x => x.FundingTarget);
        }

        [Fact]
        public void Validate_EndAtTooSoon_HasError()
        {
            var result = _validator.TestValidate(Valid() with { EndAt = DateTime.UtcNow.AddHours(1) });
            result.ShouldHaveValidationErrorFor(x => x.EndAt);
        }

        [Fact]
        public void Validate_EndAtTooFar_HasError()
        {
            var result = _validator.TestValidate(Valid() with { EndAt = DateTime.UtcNow.AddDays(120) });
            result.ShouldHaveValidationErrorFor(x => x.EndAt);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(137)]
        public void Validate_UnsupportedChain_HasError(int chainId)
        {
            var result = _validator.TestValidate(Valid() with { ChainId = chainId });
            result.ShouldHaveValidationErrorFor(x => x.ChainId);
        }

        [Theory]
        [InlineData(11155111)] // Sepolia
        [InlineData(80002)]    // Polygon Amoy
        public void Validate_SupportedChain_NoError(int chainId)
        {
            var result = _validator.TestValidate(Valid() with { ChainId = chainId });
            result.ShouldNotHaveValidationErrorFor(x => x.ChainId);
        }
    }
}
