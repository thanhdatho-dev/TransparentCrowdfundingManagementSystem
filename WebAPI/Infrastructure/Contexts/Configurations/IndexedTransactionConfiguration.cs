using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class IndexedTransactionConfiguration : IEntityTypeConfiguration<IndexedTransaction>
    {
        public void Configure(EntityTypeBuilder<IndexedTransaction> builder)
        {
            builder.ToTable("Transactions");
            builder.HasKey(t => t.Id);
            builder.Property(t => t.TxHash).HasMaxLength(66).IsRequired();
            builder.Property(t => t.Type).HasMaxLength(32).IsRequired();
            builder.Property(t => t.FromAddress).HasMaxLength(42).IsRequired();
            builder.Property(t => t.CampaignAddress).HasMaxLength(42);

            builder.HasIndex(t => t.TxHash).IsUnique();
            builder.HasIndex(t => t.FromAddress);
        }
    }
}
