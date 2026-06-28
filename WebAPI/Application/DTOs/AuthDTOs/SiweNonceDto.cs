namespace Application.DTOs.AuthDTOs
{
    public class SiweNonceDto
    {
        public string Nonce { get; set; } = null!;
        public DateTime IssuedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
    }
}
