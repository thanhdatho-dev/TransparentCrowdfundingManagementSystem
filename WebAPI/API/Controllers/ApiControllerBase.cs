using System.Security.Claims;
using Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>Shared helpers for reading identity claims off the authenticated principal.</summary>
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        /// <summary>The caller's verified wallet address (SIWE), or null if unauthenticated.</summary>
        protected string? WalletClaim => User.FindFirst(AuthConstants.WalletClaim)?.Value;

        /// <summary>A stable identifier for an admin actor (wallet preferred, else user id).</summary>
        protected string? ActorId =>
            User.FindFirst(AuthConstants.WalletClaim)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
