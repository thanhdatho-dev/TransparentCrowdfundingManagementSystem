using Microsoft.AspNetCore.Authorization;

namespace API.Authorization
{
    /// <summary>Requires the caller to be an on-chain donor of the campaign in the route.</summary>
    public class DonorRequirement : IAuthorizationRequirement;
}
