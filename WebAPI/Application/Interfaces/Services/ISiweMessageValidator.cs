namespace Application.Interfaces.Services
{
    public class SiweValidationResult
    {
        public bool IsValid { get; init; }
        public string Address { get; init; } = string.Empty;
        public string Nonce { get; init; } = string.Empty;
        public DateTime? ExpiresAt { get; init; }

        public static SiweValidationResult Invalid() => new() { IsValid = false };
    }

    /// <summary>Parses an EIP-4361 (SIWE) message and verifies its personal_sign signature.</summary>
    public interface ISiweMessageValidator
    {
        SiweValidationResult Validate(string message, string signature);
    }
}
