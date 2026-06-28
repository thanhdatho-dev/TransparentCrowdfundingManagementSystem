using Application.DTOs.Notifications;
using Application.Interfaces.Realtime;
using Application.Interfaces.Services;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Contexts;
using Infrastructure.Identity;
using Infrastructure.Services.Notifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests.Services
{
    /// <summary>
    /// Behavioural tests for the centralized notification fan-out. The headline case: a web3 donor
    /// with no email gets an in-app notification only — never an email, and never an error.
    /// </summary>
    public class NotificationServiceTests
    {
        private const string WalletWithEmail = "0x1111111111111111111111111111111111111111";
        private const string WalletNoEmail = "0x2222222222222222222222222222222222222222";

        private sealed class RecordingRealtime : INotificationRealtime
        {
            public List<string> Pushed { get; } = [];
            public Task PushAsync(string wallet, NotificationDto n, CancellationToken ct = default)
            {
                Pushed.Add(wallet);
                return Task.CompletedTask;
            }
        }

        private static ServiceProvider BuildProvider(out RecordingRealtime realtime, out EmailQueue queue)
        {
            realtime = new RecordingRealtime();
            queue = new EmailQueue();

            var dbName = $"noti-{Guid.NewGuid()}"; // one shared in-memory store across all scopes
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
            services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(dbName));
            services.AddIdentityCore<AppUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            services.AddSingleton<INotificationRealtime>(realtime);
            services.AddSingleton<EmailQueue>(queue);
            services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueue>());
            services.AddSingleton<INotificationService, NotificationService>();
            return services.BuildServiceProvider();
        }

        private static async Task SeedUsersAsync(ServiceProvider sp)
        {
            using var scope = sp.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            (await users.CreateAsync(new AppUser
            {
                UserName = WalletWithEmail,
                Email = "donor@example.com",
                EmailConfirmed = true
            })).Succeeded.Should().BeTrue();
            (await users.CreateAsync(new AppUser
            {
                UserName = WalletNoEmail, // wallet-only: no email
                EmailConfirmed = false
            })).Succeeded.Should().BeTrue();
        }

        private static NotificationContent SampleContent() => new(
            NotificationType.NewProposal, "New proposal", "A campaign opened a proposal.", "/campaigns/0xabc");

        [Fact]
        public async Task NotifyAsync_DonorWithoutEmail_PersistsWebNotiButQueuesNoEmail_AndDoesNotThrow()
        {
            var sp = BuildProvider(out var realtime, out var queue);
            await SeedUsersAsync(sp);
            var service = sp.GetRequiredService<INotificationService>();

            // Notify both wallets; one has an email, one does not.
            var act = async () => await service.NotifyAsync([WalletWithEmail, WalletNoEmail], SampleContent());
            await act.Should().NotThrowAsync();

            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Both recipients get an in-app notification...
            (await db.Notifications.CountAsync()).Should().Be(2);
            (await db.Notifications.CountAsync(n => n.RecipientWallet == WalletNoEmail)).Should().Be(1);

            // ...but only the wallet WITH an email is queued an email.
            var queued = Drain(queue);
            queued.Should().ContainSingle();
            queued[0].To.Should().Be("donor@example.com");
        }

        [Fact]
        public async Task NotifyAsync_DeduplicatesRecipients()
        {
            var sp = BuildProvider(out _, out _);
            await SeedUsersAsync(sp);
            var service = sp.GetRequiredService<INotificationService>();

            await service.NotifyAsync([WalletNoEmail, WalletNoEmail, WalletNoEmail.ToUpperInvariant()], SampleContent());

            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            (await db.Notifications.CountAsync()).Should().Be(1);
        }

        private static List<EmailMessage> Drain(EmailQueue queue)
        {
            var list = new List<EmailMessage>();
            while (queue.Reader.TryRead(out var m)) list.Add(m);
            return list;
        }
    }
}
