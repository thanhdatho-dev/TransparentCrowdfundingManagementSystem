using Application.Interfaces.Blockchain;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Blockchain;
using Infrastructure.Blockchain.Indexing;
using Infrastructure.Blockchain.Services;
using Infrastructure.Blockchain.Workers;
using Infrastructure.Contexts;
using Infrastructure.Identity;
using Infrastructure.Options;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Infrastructure.Services.Notifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nethereum.Web3;
using StackExchange.Redis;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
        {
            // Database
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            // Identity
            services.AddIdentity<AppUser, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedEmail = true;
            })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            // Redis. Use the configured connection string (not a hardcoded host) and don't abort on
            // a failed initial connect — the multiplexer retries in the background, so a Redis blip
            // or a not-yet-started Redis doesn't take down the app; it heals when Redis returns.
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var conn = configuration.GetConnectionString("Redis") ?? "localhost:6379";
                var config = ConfigurationOptions.Parse(conn);
                config.AbortOnConnectFail = false;
                return ConnectionMultiplexer.Connect(config);
            });

            // Configurations
            services.Configure<MailSettings>(configuration.GetSection("MailSettings"));
            services.Configure<JWT>(configuration.GetSection("JWT"));
            services.Configure<Web3Options>(configuration.GetSection("Web3"));
            // Mirror the primary chain (Chains[0]) into the flat fields so services not yet made
            // per-campaign keep reading the primary chain. New code uses IChainRegistry (per-chain).
            services.PostConfigure<Web3Options>(o =>
            {
                var p = o.Chains.FirstOrDefault();
                if (p is null) return;
                o.RpcUrl = p.RpcUrl;
                o.ChainId = p.ChainId;
                o.UsdtAddress = p.UsdtAddress;
                o.PlatformAddress = p.PlatformAddress;
                o.ConfirmationBlocks = p.ConfirmationBlocks;
                o.StartBlock = p.StartBlock;
                o.MaxBlockRange = p.MaxBlockRange;
            });

            // Repositories
            services.AddScoped(typeof(IGenericRepositoryAsync<>), typeof(GenericRepositoryAsync<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ICampaignRepository, CampaignRepository>();
            services.AddScoped<IDonationRepository, DonationRepository>();
            services.AddScoped<IProposalRepository, ProposalRepository>();
            services.AddScoped<IModerationRepository, ModerationRepository>();
            services.AddScoped<ITransactionRepository, TransactionRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<ICampaignUpdateRepository, CampaignUpdateRepository>();

            // Services
            services.AddScoped<ICacheService, CacheService>();
            services.AddScoped<IEmailService, EmailService>();

            // Notifications: centralized fan-out service (singleton) + a channel-backed email queue
            // drained by a background sender, so notification work never blocks or fails a request.
            services.AddSingleton<EmailQueue>();
            services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueue>());
            services.AddHostedService<EmailDispatchBackgroundService>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IWalletSignatureVerifier, WalletSignatureVerifier>();
            services.AddScoped<ISiweMessageValidator, SiweMessageValidator>();

            // Blockchain (Nethereum). Web3 clients are thread-safe & stateless → singletons.
            // ChainRegistry holds one read client + owner account per configured chain.
            services.AddSingleton<IChainRegistry, ChainRegistry>();
            services.AddSingleton<IChainQueryService, ChainQueryService>();
            services.AddSingleton<ITransactionBuilder, TransactionBuilder>();
            services.AddSingleton<IOwnerTransactionService, OwnerTransactionService>();
            services.AddSingleton<IChainSyncReader, ChainSyncReader>();

            // Indexer: constructed per chain per cycle by the hosted poller (needs the scoped
            // DbContext + a ChainContext, so it's new'd up rather than DI-resolved).
            services.AddScoped<IndexerProgressStore>();
            services.AddHostedService<IndexerBackgroundService>();

            // Chain reconciler: view-call sync of linked campaigns (authoritative aggregates).
            services.AddScoped<ChainReconciler>();
            services.AddHostedService<ChainSyncBackgroundService>();

            // Moderation: 24h auto-suspend worker (owner-signed on-chain suspend).
            services.AddHostedService<AutoSuspendBackgroundService>();

            return services;
        }
    }
}
