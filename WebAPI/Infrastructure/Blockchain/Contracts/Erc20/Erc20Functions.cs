using System.Numerics;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;

namespace Infrastructure.Blockchain.Contracts.Erc20
{
    // Typed contract messages for the MockUSDT / ERC20 surface the backend touches.

    [Function("allowance", "uint256")]
    public class AllowanceFunction : FunctionMessage
    {
        [Parameter("address", "owner", 1)] public string Owner { get; set; } = null!;
        [Parameter("address", "spender", 2)] public string Spender { get; set; } = null!;
    }

    [Function("balanceOf", "uint256")]
    public class BalanceOfFunction : FunctionMessage
    {
        [Parameter("address", "account", 1)] public string Account { get; set; } = null!;
    }

    [Function("approve", "bool")]
    public class ApproveFunction : FunctionMessage
    {
        [Parameter("address", "spender", 1)] public string Spender { get; set; } = null!;
        [Parameter("uint256", "amount", 2)] public BigInteger Amount { get; set; }
    }

    // MockUSDT's public test-faucet mint (no access control on the test token).
    [Function("mint")]
    public class MintFunction : FunctionMessage
    {
        [Parameter("address", "to", 1)] public string To { get; set; } = null!;
        [Parameter("uint256", "amount", 2)] public BigInteger Amount { get; set; }
    }
}
