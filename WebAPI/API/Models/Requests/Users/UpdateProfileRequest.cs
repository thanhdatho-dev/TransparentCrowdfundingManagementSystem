namespace API.Models.Requests.Users
{
    /// <summary>All fields optional; nulls leave the existing value unchanged.</summary>
    public class UpdateProfileRequest
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Bio { get; set; }
    }
}
