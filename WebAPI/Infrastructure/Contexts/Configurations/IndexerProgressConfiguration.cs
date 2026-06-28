using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class IndexerProgressConfiguration : IEntityTypeConfiguration<IndexerProgress>
    {
        public void Configure(EntityTypeBuilder<IndexerProgress> builder)
        {
            builder.ToTable("IndexerProgress");
            builder.HasKey(p => p.ProcessorKey);
            builder.Property(p => p.ProcessorKey).HasMaxLength(100);
        }
    }
}
