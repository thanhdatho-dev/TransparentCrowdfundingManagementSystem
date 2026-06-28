using Application.DTOs.AuthDTOs;
using MediatR;

namespace Application.Features.Auth.Commands.SiweVerify
{
    /// <summary>
    /// Verify a signed SIWE message → issue JWT. Auto-provisions a wallet-only USER on first
    /// login (the 1d wallet-verified gate). [auth A]
    /// </summary>
    public record SiweVerifyCommand(string Message, string Signature) : IRequest<LoginDto>;
}
