using Application.Features.Campaigns.Queries.GetCategories;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetCategories
{
    public class GetCategoriesQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetCategoriesQueryHandler _sut;

        public GetCategoriesQueryHandlerTests() => _sut = new GetCategoriesQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_ReturnsAllFiveCategories_WithZeroForMissing()
        {
            IReadOnlyDictionary<CampaignCategory, int> counts =
                new Dictionary<CampaignCategory, int> { [CampaignCategory.Medical] = 3 };
            _uow.Setup(x => x.Campaigns.ListedCategoryCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(counts);

            var result = await _sut.Handle(new GetCategoriesQuery(), CancellationToken.None);

            result.Should().HaveCount(5);
            result.Should().Contain(c => c.Code == "medical" && c.Count == 3);
            result.Should().Contain(c => c.Code == "education" && c.Count == 0);
        }
    }
}
