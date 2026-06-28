using Domain.Entities;
using Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Blockchain.Indexing
{
    /// <summary>SQL-backed block-progress repository: one row per processor key.</summary>
    public class IndexerProgressStore(ApplicationDbContext context)
    {
        private readonly ApplicationDbContext _context = context;

        public async Task<long?> GetLastProcessedBlockAsync(string key, CancellationToken ct = default)
        {
            var row = await _context.IndexerProgress.AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProcessorKey == key, ct).ConfigureAwait(false);
            return row?.LastProcessedBlock;
        }

        public async Task SaveProgressAsync(string key, long block, DateTime utcNow, CancellationToken ct = default)
        {
            var row = await _context.IndexerProgress
                .FirstOrDefaultAsync(p => p.ProcessorKey == key, ct).ConfigureAwait(false);

            if (row is null)
            {
                row = new IndexerProgress { ProcessorKey = key };
                _context.IndexerProgress.Add(row);
            }

            row.LastProcessedBlock = block;
            row.UpdatedAt = utcNow;
            await _context.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }
}
