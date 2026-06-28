using Application.DTOs.AuthDTOs;
using MediatR;

namespace Application.Features.Auth.Commands.SiweNonce
{
    /// <summary>Issue a one-time SIWE nonce the frontend embeds in the EIP-4361 message. [auth A]</summary>
    public record GenerateSiweNonceCommand : IRequest<SiweNonceDto>;
}
