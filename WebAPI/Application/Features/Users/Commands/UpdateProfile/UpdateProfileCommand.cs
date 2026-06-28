using Application.DTOs.AuthDTOs;
using MediatR;

namespace Application.Features.Users.Commands.UpdateProfile
{
    /// <summary>Edit the caller's own profile (name, avatar, bio). Null fields stay unchanged. [offchain, auth]</summary>
    public record UpdateProfileCommand(
        string Wallet,
        string? FirstName,
        string? LastName,
        string? AvatarUrl,
        string? Bio) : IRequest<UserAccountDto>;
}
