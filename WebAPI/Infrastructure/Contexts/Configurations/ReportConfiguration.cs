using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class ReportConfiguration : IEntityTypeConfiguration<Report>
    {
        public void Configure(EntityTypeBuilder<Report> builder)
        {
            builder.ToTable("Reports");
            builder.HasKey(r => r.Id);
            builder.Property(r => r.ReporterWalletAddress).HasMaxLength(42).IsRequired();
            builder.Property(r => r.Reason).HasMaxLength(2000).IsRequired();
            builder.Property(r => r.DocumentsJson).HasDefaultValue("[]").IsRequired();

            builder.HasOne(r => r.Campaign)
                .WithMany()
                .HasForeignKey(r => r.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(r => r.CampaignId);
            builder.HasIndex(r => r.Status);
        }
    }
}
