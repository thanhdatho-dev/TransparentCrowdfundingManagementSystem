using Application.Interfaces.Services;
using Nethereum.Siwe.Core;

namespace Infrastructure.Services
{
    /// <summary>
    /// Parses the EIP-4361 message with Nethereum.Siwe and verifies the signature via the
    /// shared message-signer recovery. Nonce freshness/expiry is enforced by the caller.
    /// </summary>
    public class SiweMessageValidator(IWalletSignatureVerifier signatureVerifier) : ISiweMessageValidator
    {
        private readonly IWalletSignatureVerifier _signatureVerifier = signatureVerifier;

        public SiweValidationResult Validate(string message, string signature)
        {
            SiweMessage siwe;
            try
            {
                siwe = SiweMessageParser.Parse(message);
            }
            catch
            {
                return SiweValidationResult.Invalid();
            }

            if (string.IsNullOrWhiteSpace(siwe.Address) || string.IsNullOrWhiteSpace(siwe.Nonce))
                return SiweValidationResult.Invalid();

            // The signed payload is the full SIWE string (personal_sign); recover + compare.
            if (!_signatureVerifier.VerifySignature(message, signature, siwe.Address))
                return SiweValidationResult.Invalid();

            DateTime? expiresAt = DateTime.TryParse(siwe.ExpirationTime, out var exp) ? exp.ToUniversalTime() : null;

            return new SiweValidationResult
            {
                IsValid = true,
                Address = siwe.Address,
                Nonce = siwe.Nonce,
                ExpiresAt = expiresAt
            };
        }
    }
}
