using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class CampaignConfiguration : IEntityTypeConfiguration<Campaign>
    {
        public void Configure(EntityTypeBuilder<Campaign> builder)
        {
            builder.ToTable("Campaigns");
            builder.HasKey(c => c.Id);

            builder.Property(c => c.Title).HasMaxLength(200).IsRequired();
            builder.Property(c => c.Description).HasMaxLength(8000).IsRequired();
            builder.Property(c => c.CreatorWalletAddress).HasMaxLength(42).IsRequired();
            builder.Property(c => c.OnChainAddress).HasMaxLength(42);
            builder.Property(c => c.RejectionReason).HasMaxLength(1000);
            builder.Property(c => c.ReviewedBy).HasMaxLength(450);
            builder.Property(c => c.CreatedBy).HasMaxLength(42);
            builder.Property(c => c.LastModifiedBy).HasMaxLength(450).IsRequired(false);

            // Unique per (chain, clone address) — clone addresses are only unique within a chain.
            builder.HasIndex(c => new { c.ChainId, c.OnChainAddress }).IsUnique().HasFilter("[OnChainAddress] IS NOT NULL");
            builder.HasIndex(c => c.CreatorWalletAddress);
            builder.HasIndex(c => c.Web2Status);
            builder.HasIndex(c => c.Category);

            builder.HasMany(c => c.Images)
                .WithOne(i => i.Campaign)
                .HasForeignKey(i => i.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Donations)
                .WithOne(d => d.Campaign)
                .HasForeignKey(d => d.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Proposals)
                .WithOne(p => p.Campaign)
                .HasForeignKey(p => p.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
