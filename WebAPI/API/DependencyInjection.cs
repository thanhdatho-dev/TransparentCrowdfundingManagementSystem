using API.OpenApiTransformers;
using Infrastructure.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.RateLimiting;

namespace API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApi(
        this IServiceCollection services,
        IConfiguration configuration)
        {
            // Controllers
            services.AddControllers();

            // SignalR realtime (hub + the notifier the indexer pushes through).
            services.AddSignalR();
            services.AddSingleton<Application.Interfaces.Realtime.IRealtimeNotifier, Realtime.CampaignRealtimeNotifier>();
            // Per-user notification push: identify SignalR users by their wallet claim so the
            // service can target Clients.User(wallet).
            services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider, Realtime.WalletUserIdProvider>();
            services.AddSingleton<Application.Interfaces.Realtime.INotificationRealtime, Realtime.NotificationRealtime>();

            // Media storage. When a Pinata JWT is configured, uploads are pinned to IPFS (the
            // transparency path: content-addressed, verifiable, and what proposal CIDs reference
            // on-chain). With no JWT, fall back to local disk under wwwroot/uploads for dev.
            services.Configure<PinataOptions>(configuration.GetSection("Pinata"));
            var pinata = configuration.GetSection("Pinata").Get<PinataOptions>();
            if (pinata?.IsConfigured == true)
            {
                services.AddHttpClient<Services.PinataMediaStorage>((sp, client) =>
                {
                    var opt = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<PinataOptions>>().Value;
                    client.BaseAddress = new Uri(opt.ApiUrl);
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", opt.JwtToken);
                    client.Timeout = TimeSpan.FromSeconds(100);
                })
                // Dev machines here sit behind a TLS-intercepting proxy/AV that breaks .NET's cert
                // chain validation on fresh handshakes; relax it in Development only so pinning works.
                .ConfigurePrimaryHttpMessageHandler(sp =>
                {
                    var handler = new HttpClientHandler();
                    if (sp.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
                        handler.ServerCertificateCustomValidationCallback =
                            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
                    return handler;
                });
                services.AddScoped<Application.Interfaces.Services.IMediaStorage>(
                    sp => sp.GetRequiredService<Services.PinataMediaStorage>());
            }
            else
            {
                services.AddScoped<Application.Interfaces.Services.IMediaStorage, Services.LocalMediaStorage>();
            }

            // Draft images always stage to local disk (ITempMediaStorage), regardless of the IPFS
            // config — they are promoted to permanent IPFS storage only when the campaign is published.
            services.AddScoped<Application.Interfaces.Services.ITempMediaStorage, Services.LocalMediaStorage>();

            // OpenAPI
            services.AddOpenApi(options =>
                options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

            // JWT Authentication
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                options.DefaultScheme =
                options.DefaultForbidScheme =
                options.DefaultChallengeScheme =
                options.DefaultSignOutScheme =
                options.DefaultSignInScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidIssuer = configuration["JWT:Issuer"],
                    ValidAudience = configuration["JWT:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["JWT:SigningKey"]!))
                };

                // SignalR can't set Authorization headers on the WebSocket handshake, so the client
                // passes the JWT via ?access_token=… on the notification hub. Lift it into the request.
                options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/notifications"))
                            context.Token = accessToken;
                        return Task.CompletedTask;
                    }
                };
            });

            // Authorization policies (API spec guards: [wallet] [email] [creator] [donor] [admin]).
            services.AddHttpContextAccessor();
            services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, Authorization.DonorAuthorizationHandler>();
            services.AddAuthorization(options =>
            {
                options.AddPolicy(Authorization.AuthPolicies.Wallet, p => p
                    .RequireAuthenticatedUser()
                    .RequireAssertion(ctx => ctx.User.HasClaim(c =>
                        c.Type == Domain.Constants.AuthConstants.WalletVerifiedClaim &&
                        string.Equals(c.Value, "true", StringComparison.OrdinalIgnoreCase))));

                options.AddPolicy(Authorization.AuthPolicies.Email, p => p
                    .RequireAuthenticatedUser()
                    .RequireAssertion(ctx => ctx.User.HasClaim(c =>
                        c.Type == Domain.Constants.AuthConstants.EmailVerifiedClaim &&
                        string.Equals(c.Value, "true", StringComparison.OrdinalIgnoreCase))));

                options.AddPolicy(Authorization.AuthPolicies.Admin, p => p.RequireRole("Admin"));
                options.AddPolicy(Authorization.AuthPolicies.Creator, p => p.RequireRole("Creator", "Admin"));
                options.AddPolicy(Authorization.AuthPolicies.Donor, p => p
                    .RequireAuthenticatedUser()
                    .AddRequirements(new Authorization.DonorRequirement()));
            });

            // CORS. When "Cors:AllowedOrigins" is configured, lock to those origins AND allow
            // credentials so the HttpOnly refresh-token cookie flows to the SPA. With no origins
            // configured we fall back to a wide-open dev policy (bearer-only; no cookies cross-site).
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.AllowAnyHeader();
                    policy.AllowAnyMethod();
                    if (allowedOrigins is { Length: > 0 })
                        policy.WithOrigins(allowedOrigins).AllowCredentials();
                    else
                        policy.AllowAnyOrigin();
                });
            });

            // Rate Limiter
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Opt-in policy: only endpoints decorated with [EnableRateLimiting("fixed")]
                // are throttled. There is intentionally no GlobalLimiter, so the rest of the
                // API is unthrottled.
                options.AddFixedWindowLimiter("fixed", opt =>
                {
                    opt.PermitLimit = 4;
                    opt.Window = TimeSpan.FromSeconds(12);
                    opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                    opt.QueueLimit = 2;
                });
            });

            return services;
        }
    }
}
