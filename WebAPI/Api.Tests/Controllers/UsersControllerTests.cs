using API.Controllers;
using API.Models.Requests.Users;
using Application.DTOs.AuthDTOs;
using Application.Features.Users.Commands.UpdateProfile;
using Application.Features.Users.Queries.GetUserAccount;
using Domain.Constants;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;

namespace Api.Tests.Controllers
{
    public class UsersControllerTests
    {
        private const string Wallet = "0x1111111111111111111111111111111111111111";

        private readonly Mock<ISender> _sender = new();
        private readonly UsersController _sut;

        public UsersControllerTests()
        {
            _sut = new UsersController(_sender.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        private void SetWallet(string wallet) =>
            _sut.ControllerContext.HttpContext.User =
                new ClaimsPrincipal(new ClaimsIdentity([new Claim(AuthConstants.WalletClaim, wallet)], "Test"));

        [Fact]
        public async Task GetAccount_Public_ReturnsOk()
        {
            _sender.Setup(x => x.Send(It.IsAny<GetUserAccountQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserAccountDto { WalletAddress = Wallet });

            var result = await _sut.GetAccount(Wallet, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task UpdateMe_NoWallet_ReturnsUnauthorized()
        {
            var result = await _sut.UpdateMe(new UpdateProfileRequest(), CancellationToken.None);

            result.Should().BeOfType<UnauthorizedResult>();
        }

        [Fact]
        public async Task UpdateMe_Authenticated_SendsWalletAndFields()
        {
            SetWallet(Wallet);
            _sender.Setup(x => x.Send(It.IsAny<UpdateProfileCommand>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserAccountDto());

            var result = await _sut.UpdateMe(new UpdateProfileRequest { FirstName = "Ada" }, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<UpdateProfileCommand>(c => c.Wallet == Wallet && c.FirstName == "Ada"), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
