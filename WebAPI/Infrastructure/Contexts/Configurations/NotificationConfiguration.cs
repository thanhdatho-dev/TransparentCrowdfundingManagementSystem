using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Contexts.Configurations
{
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.ToTable("Notifications");
            builder.HasKey(n => n.Id);
            builder.Property(n => n.RecipientWallet).HasMaxLength(42).IsRequired();
            builder.Property(n => n.Title).HasMaxLength(200).IsRequired();
            builder.Property(n => n.Message).HasMaxLength(1000).IsRequired();
            builder.Property(n => n.Link).HasMaxLength(300);
            builder.Property(n => n.Type).HasConversion<int>();

            // The hot query: a recipient's unread/newest-first feed.
            builder.HasIndex(n => new { n.RecipientWallet, n.IsRead, n.CreatedAt });
        }
    }
}
