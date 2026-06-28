using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class TransactionRepository(ApplicationDbContext context) : ITransactionRepository
    {
        private readonly ApplicationDbContext _context = context;

        public async Task AddAsync(IndexedTransaction transaction) =>
            await _context.Transactions.AddAsync(transaction).ConfigureAwait(false);

        public Task<IndexedTransaction?> GetByHashAsync(string txHash, CancellationToken ct = default)
        {
            var hash = txHash.ToLowerInvariant();
            return _context.Transactions.FirstOrDefaultAsync(t => t.TxHash == hash, ct);
        }

        public void Update(IndexedTransaction transaction) => _context.Transactions.Update(transaction);
    }
}
