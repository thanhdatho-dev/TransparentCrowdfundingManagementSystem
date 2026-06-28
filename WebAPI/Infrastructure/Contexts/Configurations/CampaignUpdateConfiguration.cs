using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class CampaignUpdateConfiguration : IEntityTypeConfiguration<CampaignUpdate>
    {
        public void Configure(EntityTypeBuilder<CampaignUpdate> builder)
        {
            builder.ToTable("CampaignUpdates");
            builder.HasKey(u => u.Id);
            builder.Property(u => u.AuthorWallet).HasMaxLength(42).IsRequired();
            builder.Property(u => u.Title).HasMaxLength(200).IsRequired();
            builder.Property(u => u.Body).HasMaxLength(8000).IsRequired();

            builder.HasOne(u => u.Campaign)
                .WithMany()
                .HasForeignKey(u => u.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(u => u.CampaignId);
        }
    }
}
