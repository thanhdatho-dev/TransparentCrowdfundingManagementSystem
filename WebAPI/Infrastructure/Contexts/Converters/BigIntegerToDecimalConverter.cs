using System.Numerics;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Contexts.Converters
{
    /// <summary>
    /// Maps a <see cref="BigInteger"/> (used for all 6-decimal token amounts) to a SQL Server
    /// <c>DECIMAL(38,0)</c>. Realistic USDT amounts sit far below <see cref="decimal"/>'s ~7.9e28
    /// ceiling, so the round-trip is lossless for this domain.
    /// </summary>
    public sealed class BigIntegerToDecimalConverter : ValueConverter<BigInteger, decimal>
    {
        public BigIntegerToDecimalConverter()
            : base(v => (decimal)v, v => new BigInteger(v))
        {
        }
    }
}
