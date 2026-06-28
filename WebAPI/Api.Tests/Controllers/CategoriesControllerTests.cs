using API.Controllers;
using Application.DTOs.CampaignDTOs;
using Application.Features.Campaigns.Queries.GetCategories;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Api.Tests.Controllers
{
    public class CategoriesControllerTests
    {
        [Fact]
        public async Task GetCategories_ReturnsOkWithList()
        {
            var sender = new Mock<ISender>();
            IReadOnlyList<CategoryCountDto> categories = [new() { Code = "medical", Count = 1 }];
            sender.Setup(x => x.Send(It.IsAny<GetCategoriesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(categories);
            var sut = new CategoriesController(sender.Object);

            var result = await sut.GetCategories(CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeAssignableTo<IReadOnlyList<CategoryCountDto>>();
        }
    }
}
