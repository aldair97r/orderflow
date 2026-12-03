using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OrderFlow.Api.Auth;
using OrderFlow.Api.Common;
using OrderFlow.Api.Orders;
using OrderFlow.BuildingBlocks.Application;
using OrderFlow.Ordering.Application;
using OrderFlow.Ordering.Infrastructure;
using StackExchange.Redis;
using OrderFlow.Api.Realtime;

var builder = WebApplication.CreateBuilder(args);

var postgres = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Postgres.");
var redis = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Redis.");
var rabbitMq = builder.Configuration.GetConnectionString("RabbitMq")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:RabbitMq.");

// ---------- Transversal ----------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx => ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var options = ConfigurationOptions.Parse(redis);
    options.AbortOnConnectFail = false;
    return ConnectionMultiplexer.Connect(options);
});

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddNpgSql(postgres, tags: ["ready"])
    .AddRedis(redis, tags: ["ready"]);

// ---------- Módulos ----------
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(OrderingApplication.Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(OrderingApplication.Assembly, includeInternalTypes: true);
builder.Services.AddOrderingInfrastructure(postgres);
builder.Services.AddRealtime(redis, rabbitMq);

// ---------- Auth ----------
builder.Services.AddDbContext<AuthDbContext>(options => options
    .UseNpgsql(postgres, npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, AuthDbContext.Schema))
    .UseSnakeCaseNamingConvention());
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<TokenService>();

builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        bearer.MapInboundClaims = false; // "sub" sigue llamándose "sub"
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Value.Issuer,
            ValidAudience = jwt.Value.Audience,
            IssuerSigningKey = TokenService.SigningKey(jwt.Value),
            NameClaimType = AuthClaims.Subject,
            RoleClaimType = AuthClaims.Role,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        // Un navegador no puede poner cabeceras en un WebSocket: SignalR envía el token en la query.
        // Solo se acepta en /hubs, para no aceptar tokens en la URL en el resto de la API.
        bearer.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"].ToString();
                if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    ctx.Token = token;
                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Roles.Customer, p => p.RequireRole(Roles.Customer))
    .AddPolicy(Roles.StoreManager, p => p.RequireRole(Roles.StoreManager).RequireClaim(AuthClaims.StoreId));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = c => c.Tags.Contains("live") });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });
app.MapAuthEndpoints();
app.MapOrderEndpoints();
app.MapHub<OrderHub>("/hubs/orders");

if (app.Environment.IsDevelopment())
    await DevSeeder.SeedAsync(app.Services, app.Configuration);

await app.RunAsync();