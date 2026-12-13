using System.Text;
using Blog.Notifications.Authorization;
using Blog.Notifications.Consumers;
using Blog.Notifications.Hubs;
using Blog.Notifications.Options;
using Blog.Notifications.SignalR;
using Blog.Notifications.Setup;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Same shared MongoDB log store Blog.API writes to
// (learning-notes/notes/49-distributed-tracing-correlation-ids.md) —
// DatabaseType: None by default, so plain `dotnet run` behavior is
// unchanged without Docker.
builder.Services.AddSerilog();
SerilogSetup.AddSerilog(builder.Configuration.GetSection("Logs").Get<LogSetupConfig>()!);
builder.Host.UseSerilog();

var jwtSettings = new JwtSettings();
builder.Configuration.Bind(nameof(JwtSettings), jwtSettings);

var keycloak = builder.Configuration.GetSection("Keycloak").Get<KeycloakSettings>()
    ?? throw new InvalidOperationException("Missing 'Keycloak' configuration section.");

builder.Services
    .AddAuthentication(a =>
    {
        a.DefaultAuthenticateScheme = AuthSchemes.Bearer;
        a.DefaultScheme = AuthSchemes.Bearer;
        a.DefaultChallengeScheme = AuthSchemes.Bearer;
    })
    .AddPolicyScheme(AuthSchemes.Bearer, "Local or Keycloak, by issuer", options =>
    {
        options.ForwardDefaultSelector = context => AuthSchemes.Select(context, keycloak.Authority);
    })
    .AddJwtBearer(AuthSchemes.Keycloak, jwt =>
    {
        jwt.Authority = keycloak.Authority;
        // Only tokens issued for this service (aud=blog-notifications), not every blog-api token.
        jwt.Audience = keycloak.Audience;
        if (!string.IsNullOrEmpty(keycloak.MetadataAddress))
        {
            jwt.MetadataAddress = keycloak.MetadataAddress;
        }
        jwt.RequireHttpsMetadata = keycloak.RequireHttpsMetadata;
        jwt.MapInboundClaims = false;
        jwt.Events = new JwtBearerEvents { OnMessageReceived = AuthSchemes.ReadQueryToken };
    })
    .AddJwtBearer(AuthSchemes.Local, jwt =>
    {
        jwt.SaveToken = true;
        jwt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwtSettings.SigningKey
                ?? throw new InvalidOperationException())),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudiences = jwtSettings.Audiences,
            RequireExpirationTime = false,
            ValidateLifetime = true
        };
        jwt.Audience = jwtSettings.Audiences?[0];
        jwt.ClaimsIssuer = jwtSettings.Issuer;
        jwt.Events = new JwtBearerEvents { OnMessageReceived = AuthSchemes.ReadQueryToken };
    });

builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, UserProfileIdUserIdProvider>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyMethod().AllowAnyHeader().AllowCredentials().SetIsOriginAllowed(_ => true);
    });
});

var rabbitMqHost = builder.Configuration["RabbitMQ:Host"];

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<NewCommentNotificationConsumer>();

    if (!string.IsNullOrEmpty(rabbitMqHost))
    {
        x.UsingRabbitMq((context, cfg) =>
        {
            cfg.Host(rabbitMqHost);
            ConfigureResilience(cfg);
            cfg.ConfigureEndpoints(context);
        });
    }
    else
    {
        x.UsingInMemory((context, cfg) =>
        {
            ConfigureResilience(cfg);
            cfg.ConfigureEndpoints(context);
        });
    }
});

// 9.4 — resilience for the consumer pipeline, not inherently tied to
// RabbitMQ, so applied on both transport branches.
static void ConfigureResilience(IBusFactoryConfigurator cfg)
{
    // Retry a failed consume with a growing delay before giving up and
    // moving the message to its error queue — covers transient failures
    // (a brief hub delivery hiccup, a momentary connection blip) without
    // retrying forever.
    cfg.UseMessageRetry(r => r.Intervals(
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(15)));

    // If the consumer keeps failing well beyond what retry alone can
    // paper over, stop attempting new deliveries for a cooldown window
    // instead of hammering an already-struggling dependency.
    cfg.UseCircuitBreaker(cb =>
    {
        cb.TrackingPeriod = TimeSpan.FromMinutes(1);
        cb.TripThreshold = 15;
        cb.ActiveThreshold = 10;
        cb.ResetInterval = TimeSpan.FromMinutes(5);
    });
}

var app = builder.Build();

// Deliberately no UseHttpsRedirection() — this service is Docker
// HTTP-only by design, same as Blog.API. Redirecting with no HTTPS
// endpoint configured is exactly the bug fixed in
// learning-notes/notes/39-docker-containerization.md; simplest correct
// choice here is to just not add it.
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
// Close a connection when its token expires; the client reconnects with a fresh one (K6).
app.MapHub<MessageHub>("/notification", options => options.CloseOnAuthenticationExpiration = true);

app.Run();
