using System.Text.RegularExpressions;
using FluentValidation;

namespace Application.Features.Transactions.Commands.TrackTransaction
{
    public partial class TrackTransactionCommandValidator : AbstractValidator<TrackTransactionCommand>
    {
        public TrackTransactionCommandValidator()
        {
            RuleFor(x => x.TxHash)
                .Must(h => TxHashRegex().IsMatch(h))
                .WithMessage("tx hash phải là chuỗi 32 byte bắt đầu bằng 0x.");
            RuleFor(x => x.Type).NotEmpty().MaximumLength(40);
            RuleFor(x => x.FromAddress).NotEmpty();
        }

        [GeneratedRegex("^0x[a-fA-F0-9]{64}$")]
        private static partial Regex TxHashRegex();
    }
}
