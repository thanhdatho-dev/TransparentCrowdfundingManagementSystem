using Application.Features.Transactions.Commands.TrackTransaction;
using Application.Features.Transactions.Queries.GetTransactionStatus;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions.DomainExceptions;
using Domain.Interfaces.Repositories;
using FluentAssertions;
using Moq;

namespace Application.Tests.Features.Transactions
{
    public class TrackTransactionTests
    {
        private readonly Mock<IUnitOfWork> _uow = new();

        [Fact]
        public async Task Track_NewHash_PersistsPendingTx()
        {
            _uow.Setup(x => x.Transactions.GetByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((IndexedTransaction?)null);
            var sut = new TrackTransactionCommandHandler(_uow.Object);

            await sut.Handle(new TrackTransactionCommand("0xAbC", "donate", "0xFrom", "0xCampaign"), CancellationToken.None);

            _uow.Verify(x => x.Transactions.AddAsync(It.Is<IndexedTransaction>(t =>
                t.TxHash == "0xabc" && t.Status == TransactionStatus.PENDING && t.Type == "donate")), Times.Once);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Track_ExistingHash_IsIdempotentNoOp()
        {
            _uow.Setup(x => x.Transactions.GetByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new IndexedTransaction { TxHash = "0xabc" });
            var sut = new TrackTransactionCommandHandler(_uow.Object);

            await sut.Handle(new TrackTransactionCommand("0xabc", "donate", "0xFrom", null), CancellationToken.None);

            _uow.Verify(x => x.Transactions.AddAsync(It.IsAny<IndexedTransaction>()), Times.Never);
            _uow.Verify(x => x.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task GetStatus_Tracked_ReturnsDto()
        {
            var tx = new IndexedTransaction { TxHash = "0xabc", Type = "vote", Status = TransactionStatus.CONFIRMED, FromAddress = "0xfrom" };
            _uow.Setup(x => x.Transactions.GetByHashAsync("0xabc", It.IsAny<CancellationToken>())).ReturnsAsync(tx);
            var sut = new GetTransactionStatusQueryHandler(_uow.Object);

            var result = await sut.Handle(new GetTransactionStatusQuery("0xabc"), CancellationToken.None);

            result.Status.Should().Be("CONFIRMED");
            result.Type.Should().Be("vote");
        }

        [Fact]
        public async Task GetStatus_NotTracked_Throws()
        {
            _uow.Setup(x => x.Transactions.GetByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((IndexedTransaction?)null);
            var sut = new GetTransactionStatusQueryHandler(_uow.Object);

            var act = () => sut.Handle(new GetTransactionStatusQuery("0xabc"), CancellationToken.None);

            await act.Should().ThrowAsync<EntityNotFoundException>();
        }
    }
}
