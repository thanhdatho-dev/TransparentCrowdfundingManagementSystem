using API.Controllers;
using API.Models.Requests.Campaigns;
using Application.DTOs.Blockchain;
using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Features.Campaigns.Commands.FileReport;
using Application.Features.Campaigns.Commands.PrepareVote;
using Application.Features.Campaigns.Queries.GetCampaignDonations;
using Application.Features.Campaigns.Queries.GetCurrentProposal;
using Application.DTOs.ModerationDTOs;
using Domain.Constants;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;

namespace Api.Tests.Controllers
{
    public class CampaignsControllerTests
    {
        private const string Wallet = "0x3333333333333333333333333333333333333333";
        private const string Address = "0x2222222222222222222222222222222222222222";

        private readonly Mock<ISender> _sender = new();
        private readonly CampaignsController _sut;

        public CampaignsControllerTests()
        {
            _sut = new CampaignsController(_sender.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        private void SetWallet(string wallet) =>
            _sut.ControllerContext.HttpContext.User =
                new ClaimsPrincipal(new ClaimsIdentity([new Claim(AuthConstants.WalletClaim, wallet)], "Test"));

        [Fact]
        public async Task GetDonations_Public_ReturnsOk()
        {
            _sender.Setup(x => x.Send(It.IsAny<GetCampaignDonationsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResultDto<DonationDto>());

            var result = await _sut.GetDonations(Address, 1, 20, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task GetCurrentProposal_NullResult_StillReturnsOk()
        {
            _sender.Setup(x => x.Send(It.IsAny<GetCurrentProposalQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ProposalDto?)null);

            var result = await _sut.GetCurrentProposal(Address, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task FileReport_NoWallet_ReturnsUnauthorized()
        {
            var result = await _sut.FileReport(Address, new FileReportRequest { Reason = "x" }, CancellationToken.None);

            result.Should().BeOfType<UnauthorizedResult>();
        }

        [Fact]
        public async Task FileReport_Authenticated_SendsReporterWallet()
        {
            SetWallet(Wallet);
            _sender.Setup(x => x.Send(It.IsAny<FileReportCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReportDto());

            var result = await _sut.FileReport(Address, new FileReportRequest { Reason = "fraud" }, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<FileReportCommand>(c => c.ReporterWallet == Wallet && c.Address == Address), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task PrepareVote_Authenticated_SendsVoterAndProposalId()
        {
            SetWallet(Wallet);
            _sender.Setup(x => x.Send(It.IsAny<PrepareVoteCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new PreparedTransactionDto());

            var result = await _sut.PrepareVote(Address, 7, new PrepareVoteRequest { IsFor = true }, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<PrepareVoteCommand>(c => c.VoterWallet == Wallet && c.OnChainProposalId == 7 && c.IsFor), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
