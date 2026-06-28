using API.Controllers;
using API.Models.Requests.Campaigns;
using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Features.Campaigns.Commands.CreateDraft;
using Application.Features.Campaigns.Commands.LinkCampaign;
using Application.Features.Campaigns.Commands.SubmitDraft;
using Application.Features.Campaigns.Queries.GetMyCampaigns;
using Domain.Constants;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;

namespace Api.Tests.Controllers
{
    public class CampaignManagementControllerTests
    {
        private const string Wallet = "0x1111111111111111111111111111111111111111";

        private readonly Mock<ISender> _sender = new();
        private readonly CampaignManagementController _sut;

        public CampaignManagementControllerTests()
        {
            _sut = new CampaignManagementController(_sender.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        private void SetWallet(string wallet)
        {
            var identity = new ClaimsIdentity([new Claim(AuthConstants.WalletClaim, wallet)], "Test");
            _sut.ControllerContext.HttpContext.User = new ClaimsPrincipal(identity);
        }

        [Fact]
        public async Task CreateDraft_Authenticated_SendsCommandWithWalletAndReturnsOk()
        {
            SetWallet(Wallet);
            _sender.Setup(x => x.Send(It.IsAny<CreateDraftCommand>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CampaignDetailDto());
            var req = new CreateDraftRequest { Title = "T", Description = "D", Category = "medical", FundingTarget = "100000000", EndAt = DateTime.UtcNow.AddDays(30) };

            var result = await _sut.CreateDraft(req, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<CreateDraftCommand>(c => c.CreatorWallet == Wallet && c.Title == "T"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateDraft_NoWallet_ReturnsUnauthorized()
        {
            var result = await _sut.CreateDraft(new CreateDraftRequest(), CancellationToken.None);

            result.Should().BeOfType<UnauthorizedResult>();
        }

        [Fact]
        public async Task GetMine_Authenticated_SendsQueryWithWallet()
        {
            SetWallet(Wallet);
            _sender.Setup(x => x.Send(It.IsAny<GetMyCampaignsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResultDto<CampaignSummaryDto>());

            var result = await _sut.GetMine(1, 20, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<GetMyCampaignsQuery>(q => q.CreatorWallet == Wallet), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task SubmitDraft_NoWallet_ReturnsUnauthorized()
        {
            var result = await _sut.SubmitDraft(Guid.NewGuid(), CancellationToken.None);

            result.Should().BeOfType<UnauthorizedResult>();
        }

        [Fact]
        public async Task Link_Authenticated_SendsCommand()
        {
            SetWallet(Wallet);
            _sender.Setup(x => x.Send(It.IsAny<LinkCampaignCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(Unit.Value);
            var req = new LinkCampaignRequest { DraftId = Guid.NewGuid(), CloneAddress = "0x2222222222222222222222222222222222222222" };

            var result = await _sut.Link(req, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<LinkCampaignCommand>(c => c.CreatorWallet == Wallet && c.DraftId == req.DraftId), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
