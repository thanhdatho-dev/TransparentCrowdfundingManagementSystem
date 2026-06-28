using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class DonationConfiguration : IEntityTypeConfiguration<Donation>
    {
        public void Configure(EntityTypeBuilder<Donation> builder)
        {
            builder.ToTable("Donations");
            builder.HasKey(d => d.Id);
            builder.Property(d => d.CampaignAddress).HasMaxLength(42).IsRequired();
            builder.Property(d => d.DonorWalletAddress).HasMaxLength(42).IsRequired();
            builder.Property(d => d.TxHash).HasMaxLength(66).IsRequired();

            // Idempotency scoped per campaign (chain-specific) so (tx, log) can't collide across chains.
            builder.HasIndex(d => new { d.CampaignId, d.TxHash, d.LogIndex }).IsUnique();
            builder.HasIndex(d => d.CampaignId);
            builder.HasIndex(d => d.DonorWalletAddress);
        }
    }
}
