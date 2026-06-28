using Application.Features.Transactions.Commands.TrackTransaction;
using FluentValidation.TestHelper;

namespace Application.Tests.Features.Transactions
{
    public class TrackTransactionCommandValidatorTests
    {
        private readonly TrackTransactionCommandValidator _validator = new();

        private static readonly string ValidHash = "0x" + new string('a', 64);

        [Fact]
        public void Validate_Valid_NoErrors() =>
            _validator.TestValidate(new TrackTransactionCommand(ValidHash, "donate", "0xfrom", null)).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData("0x123")]            // too short
        [InlineData("deadbeef")]         // no 0x
        [InlineData("")]
        public void Validate_BadHash_HasError(string hash) =>
            _validator.TestValidate(new TrackTransactionCommand(hash, "donate", "0xfrom", null)).ShouldHaveValidationErrorFor(x => x.TxHash);

        [Fact]
        public void Validate_EmptyType_HasError() =>
            _validator.TestValidate(new TrackTransactionCommand(ValidHash, "", "0xfrom", null)).ShouldHaveValidationErrorFor(x => x.Type);
    }
}
