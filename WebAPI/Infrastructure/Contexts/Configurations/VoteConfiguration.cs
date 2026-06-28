using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class VoteConfiguration : IEntityTypeConfiguration<Vote>
    {
        public void Configure(EntityTypeBuilder<Vote> builder)
        {
            builder.ToTable("Votes");
            builder.HasKey(v => v.Id);
            builder.Property(v => v.VoterWalletAddress).HasMaxLength(42).IsRequired();
            builder.Property(v => v.TxHash).HasMaxLength(66).IsRequired();

            // One vote per (proposal, voter).
            builder.HasIndex(v => new { v.ProposalId, v.VoterWalletAddress }).IsUnique();
            // CampaignId is a denormalized lookup column only (FK relationship lives on Proposal
            // to avoid SQL Server multiple-cascade-path conflicts).
            builder.HasIndex(v => v.CampaignId);
        }
    }
}
