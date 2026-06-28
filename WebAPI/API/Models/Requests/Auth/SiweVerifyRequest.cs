namespace API.Models.Requests.Auth
{
    /// <summary>The signed EIP-4361 (SIWE) message and its signature.</summary>
    public record SiweVerifyRequest(string Message, string Signature);
}
