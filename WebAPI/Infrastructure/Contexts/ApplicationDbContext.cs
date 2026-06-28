using System.Numerics;
using Domain.Entities;
using Infrastructure.Contexts.Configurations;
using Infrastructure.Contexts.Converters;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Contexts
{
    public partial class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<AppUser>(options)
    {
        public DbSet<Campaign> Campaigns => Set<Campaign>();
        public DbSet<CampaignImage> CampaignImages => Set<CampaignImage>();
        public DbSet<Donation> Donations => Set<Donation>();
        public DbSet<Proposal> Proposals => Set<Proposal>();
        public DbSet<Vote> Votes => Set<Vote>();
        public DbSet<Report> Reports => Set<Report>();
        public DbSet<Appeal> Appeals => Set<Appeal>();
        public DbSet<IndexedTransaction> Transactions => Set<IndexedTransaction>();
        public DbSet<IndexerProgress> IndexerProgress => Set<IndexerProgress>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<CampaignUpdate> CampaignUpdates => Set<CampaignUpdate>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // All token amounts are BigInteger in code, DECIMAL(38,0) in SQL Server.
            configurationBuilder.Properties<BigInteger>()
                .HaveConversion<BigIntegerToDecimalConverter>()
                .HaveColumnType("decimal(38,0)");
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Apply crowdfunding configurations explicitly. NOTE: we deliberately do NOT use
            // ApplyConfigurationsFromAssembly — the Domain `User` (UserConfiguration) is
            // intentionally not an EF entity; it maps to Identity's AspNetUsers via mappers.
            builder.ApplyConfiguration(new CampaignConfiguration());
            builder.ApplyConfiguration(new CampaignImageConfiguration());
            builder.ApplyConfiguration(new DonationConfiguration());
            builder.ApplyConfiguration(new ProposalConfiguration());
            builder.ApplyConfiguration(new VoteConfiguration());
            builder.ApplyConfiguration(new ReportConfiguration());
            builder.ApplyConfiguration(new AppealConfiguration());
            builder.ApplyConfiguration(new IndexedTransactionConfiguration());
            builder.ApplyConfiguration(new IndexerProgressConfiguration());
            builder.ApplyConfiguration(new NotificationConfiguration());
            builder.ApplyConfiguration(new CampaignUpdateConfiguration());

            string adminRoleId = "31cb0cfb-5810-48df-b4ac-0a8248e99f3f";
            string creatorRoleId = "7bcfb2d2-2600-4be6-b331-d71d000a6042";
            string userRoleId = "5365b229-f6a8-4fb8-817a-59f8597ff5f4";

            builder.Entity<IdentityRole>().HasData(
                new IdentityRole { Id = adminRoleId, Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = null },
                new IdentityRole { Id = creatorRoleId, Name = "Creator", NormalizedName = "CREATOR", ConcurrencyStamp = null },
                new IdentityRole { Id = userRoleId, Name = "User", NormalizedName = "USER" , ConcurrencyStamp = null }
            );
        }
    }
}
