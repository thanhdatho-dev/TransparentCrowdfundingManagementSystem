using API.Controllers;
using API.Models.Requests.Admin;
using Application.DTOs.Blockchain;
using Application.DTOs.CampaignDTOs;
using Application.DTOs.Common;
using Application.Features.Admin.Commands.ApproveCampaign;
using Application.Features.Admin.Commands.BanCampaign;
using Application.Features.Admin.Commands.RejectCampaign;
using Application.Features.Admin.Queries.GetPendingCampaigns;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Api.Tests.Controllers
{
    public class AdminControllerTests
    {
        private readonly Mock<ISender> _sender = new();
        private readonly AdminController _sut;

        public AdminControllerTests()
        {
            _sut = new AdminController(_sender.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        [Fact]
        public async Task GetPending_ReturnsOk()
        {
            _sender.Setup(x => x.Send(It.IsAny<GetPendingCampaignsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResultDto<CampaignSummaryDto>());

            var result = await _sut.GetPending(null, null, 1, 20, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task Approve_SendsCommandWithId()
        {
            var id = Guid.NewGuid();
            _sender.Setup(x => x.Send(It.IsAny<ApproveCampaignCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(Unit.Value);

            var result = await _sut.Approve(id, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<ApproveCampaignCommand>(c => c.CampaignId == id), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Reject_SendsReason()
        {
            var id = Guid.NewGuid();
            _sender.Setup(x => x.Send(It.IsAny<RejectCampaignCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(Unit.Value);

            var result = await _sut.Reject(id, new RejectCampaignRequest { Reason = "spam" }, CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>();
            _sender.Verify(x => x.Send(It.Is<RejectCampaignCommand>(c => c.CampaignId == id && c.Reason == "spam"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Ban_ReturnsTxHashResult()
        {
            _sender.Setup(x => x.Send(It.IsAny<BanCampaignCommand>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OwnerTxResultDto { TxHash = "0xdead" });

            var result = await _sut.Ban("0x2222222222222222222222222222222222222222", CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>()
                .Which.Value.Should().BeOfType<OwnerTxResultDto>()
                .Which.TxHash.Should().Be("0xdead");
        }
    }
}
