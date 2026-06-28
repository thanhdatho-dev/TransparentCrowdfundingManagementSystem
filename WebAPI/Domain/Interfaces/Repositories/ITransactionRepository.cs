using Domain.Entities;

namespace Domain.Interfaces.Repositories
{
    public interface ITransactionRepository
    {
        Task AddAsync(IndexedTransaction transaction);
        Task<IndexedTransaction?> GetByHashAsync(string txHash, CancellationToken ct = default);
        void Update(IndexedTransaction transaction);
    }
}
