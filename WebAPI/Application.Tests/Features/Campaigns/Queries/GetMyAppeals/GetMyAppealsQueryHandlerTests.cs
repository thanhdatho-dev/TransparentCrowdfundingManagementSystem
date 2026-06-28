using Application.Features.Campaigns.Queries.GetMyAppeals;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Campaigns.Queries.GetMyAppeals
{
    public class GetMyAppealsQueryHandlerTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();
        private readonly GetMyAppealsQueryHandler _sut;

        public GetMyAppealsQueryHandlerTests() => _sut = new GetMyAppealsQueryHandler(_uow.Object);

        [Fact]
        public async Task Handle_ReturnsCreatorAppeals()
        {
            var appeal = Appeal.Create(Guid.NewGuid(), CampaignBuilder.Creator, "content", null, "Title");
            _uow.Setup(x => x.Moderation.ListAppealsByCreatorAsync(CampaignBuilder.Creator, It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyList<Appeal>)[appeal]);

            var result = await _sut.Handle(new GetMyAppealsQuery(CampaignBuilder.Creator), CancellationToken.None);

            result.Should().ContainSingle().Which.Content.Should().Be("content");
        }
    }
}
