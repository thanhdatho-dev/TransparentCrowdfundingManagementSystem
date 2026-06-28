using Application.DTOs.AuthDTOs;
using MediatR;

namespace Application.Features.Auth.Commands.Refresh
{
    // Refresh is driven by the HttpOnly cookie alone, so it works on page reload and after the
    // access token has expired. Jti + access token are optional — present only when the caller
    // still holds a live access token, in which case its jti is blacklisted on rotation.
    public record RefreshCommand(
        string UsedRefreshToken,
        string? TokenJti = null,
        string? UsedAccessToken = null) : IRequest<TokenDto>;
}
