using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class CampaignImageConfiguration : IEntityTypeConfiguration<CampaignImage>
    {
        public void Configure(EntityTypeBuilder<CampaignImage> builder)
        {
            builder.ToTable("CampaignImages");
            builder.HasKey(i => i.Id);
            builder.Property(i => i.Url).HasMaxLength(2048).IsRequired();
            builder.HasIndex(i => i.CampaignId);
        }
    }
}
