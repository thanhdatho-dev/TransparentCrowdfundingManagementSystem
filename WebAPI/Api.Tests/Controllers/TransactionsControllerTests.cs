using API.Controllers;
using API.Models.Requests.Transactions;
using Application.DTOs.Blockchain;
using Application.Features.Transactions.Commands.TrackTransaction;
using Application.Features.Transactions.Queries.GetTransactionStatus;
using Domain.Constants;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;

namespace Api.Tests.Controllers
{
    public class TransactionsControllerTests
    {
        private const string Wallet = "0x1111111111111111111111111111111111111111";

        private readonly Mock<ISender> _sender = new();
        private readonly TransactionsController _sut;

        public TransactionsControllerTests()
        {
            _sut = new TransactionsController(_sender.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        private void SetWallet(string wallet) =>
            _sut.ControllerContext.HttpContext.User =
                new ClaimsPrincipal(new ClaimsIdentity([new Claim(AuthConstants.WalletClaim, wallet)], "Test"));

        [Fact]
        public async Task Track_NoIdentity_ReturnsUnauthorized()
        {
            var result = await _sut.Track(new TrackTransactionRequest { TxHash = "0xabc", Type = "donate" }, CancellationToken.None);

            result.Should().BeOfType<UnauthorizedResult>();
        }

        [Fact]
        public async Task Track_Authenticated_SendsCommandWithFrom()
        {
            SetWallet(Wallet);
            _sender.Setup(x => x.Send(It.IsAny<TrackTransactionCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(Unit.Value);

            var result = await _sut.Track(new TrackTransactionRequest { TxHash = "0xabc", Type = "donate", CampaignAddress = "0x2" }, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<TrackTransactionCommand>(c => c.FromAddress == Wallet && c.Type == "donate"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetStatus_Public_ReturnsOk()
        {
            _sender.Setup(x => x.Send(It.IsAny<GetTransactionStatusQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TransactionStatusDto { TxHash = "0xabc", Type = "donate", Status = "PENDING", FromAddress = "0xfrom" });

            var result = await _sut.GetStatus("0xabc", CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
        }
    }
}
