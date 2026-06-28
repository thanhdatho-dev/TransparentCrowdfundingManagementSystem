using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class AppealConfiguration : IEntityTypeConfiguration<Appeal>
    {
        public void Configure(EntityTypeBuilder<Appeal> builder)
        {
            builder.ToTable("Appeals");
            builder.HasKey(a => a.Id);
            builder.Property(a => a.CreatorWalletAddress).HasMaxLength(42).IsRequired();
            builder.Property(a => a.Content).HasMaxLength(4000).IsRequired();
            builder.Property(a => a.DocumentsJson).HasDefaultValue("[]").IsRequired();

            builder.HasOne(a => a.Campaign)
                .WithMany()
                .HasForeignKey(a => a.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(a => a.CampaignId);
        }
    }
}
