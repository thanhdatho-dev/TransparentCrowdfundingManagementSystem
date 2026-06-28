using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
    {
        public void Configure(EntityTypeBuilder<Proposal> builder)
        {
            builder.ToTable("Proposals");
            builder.HasKey(p => p.Id);
            builder.Property(p => p.IpfsCidsJson).IsRequired();

            builder.HasIndex(p => new { p.CampaignId, p.OnChainProposalId }).IsUnique();

            builder.HasMany(p => p.Votes)
                .WithOne(v => v.Proposal)
                .HasForeignKey(v => v.ProposalId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
