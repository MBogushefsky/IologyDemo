using System.Globalization;
using System.IO.Compression;
using System.Threading.RateLimiting;
using HealthChecks.UI.Client;
using IologyDemo.Api.Middleware;
using IologyDemo.Api.Services;
using IologyDemo.Application;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.OpenApi;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(opts =>
{
    opts.AddServerHeader = false;
    // Tight cap on request body — every endpoint accepts only small JSON payloads (auth creds,
    // product CRUD, order placement). 64 KB is generous for any legitimate request while
    // cutting the DoS surface dramatically vs. Kestrel's 30 MB default.
    opts.Limits.MaxRequestBodySize = 64 * 1024;
});

builder.Host.UseSerilog((context, services, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .WriteTo.Console(
        outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] [cid:{CorrelationId}] {Message:lj}{NewLine}{Exception}",
        formatProvider: CultureInfo.InvariantCulture));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, requireHttpsMetadata: !builder.Environment.IsDevelopment());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUserService>();

builder.Services.AddControllers();

builder.Services.AddProblemDetails();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddResponseCompression(options =>
{
    // BREACH-class attacks rely on enabling compression over authenticated TLS responses.
    // Keep disabled-over-HTTPS by default; opt-in via config if a proxy already terminates TLS.
    options.EnableForHttps = false;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);

string defaultConnection = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Default connection string missing.");

builder.Services.AddHealthChecks()
    .AddSqlServer(
        connectionString: defaultConnection,
        name: "database",
        tags: ["ready"]);

string[] corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (Array.Exists(corsOrigins, o => o == "*"))
{
    // Combining wildcard origin with AllowCredentials would expose the API to credentialled
    // requests from any site. Fail fast rather than ship a misconfigured policy.
    throw new InvalidOperationException(
        "Wildcard '*' is not allowed as a CORS origin: the API uses credentials. Configure explicit origins.");
}
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (corsOrigins.Length == 0)
        {
            return;
        }
        policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddRequestTimeouts(options =>
{
    // Default — applies to every endpoint that doesn't opt out. 30s is well beyond any legitimate
    // handler (typical responses are sub-second) and protects against slow-handler thread
    // exhaustion when a downstream dependency hangs.
    options.DefaultPolicy = new()
    {
        Timeout = TimeSpan.FromSeconds(30),
        TimeoutStatusCode = StatusCodes.Status503ServiceUnavailable,
    };
    options.AddPolicy("short", TimeSpan.FromSeconds(10));
    options.AddPolicy("long", TimeSpan.FromSeconds(60));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = static async (context, token) =>
    {
        // Hint to well-behaved clients (and CDNs/proxies) when they can retry. Window is
        // fixed at 60 s for both policies below, so this header is a safe upper bound.
        context.HttpContext.Response.Headers.RetryAfter = "60";
        context.HttpContext.Response.ContentType = "application/problem+json";
        // Prevent any intermediary from caching the 429 and serving it to a different client
        // after their rate window resets — a real risk behind a shared CDN/proxy.
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        await context.HttpContext.Response.WriteAsync(
            "{\"type\":\"https://datatracker.ietf.org/doc/html/rfc6585#section-4\","
            + "\"title\":\"Too Many Requests\",\"status\":429,"
            + "\"detail\":\"Rate limit exceeded. Retry after the window resets.\"}",
            token).ConfigureAwait(false);
    };
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 200,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
});

builder.Services.AddOpenApi("v1", opts =>
{
    opts.AddDocumentTransformer((document, _, _) =>
    {
        document.Info = new()
        {
            Title = "IologyDemo API",
            Version = "v1",
            Description = "Demo C# backend showcasing Clean Architecture, CQRS, EF Core, JWT auth.",
        };
        // Declare the JWT bearer scheme so Swagger UI and generated clients know how to authenticate.
        OpenApiSecurityScheme bearer = new()
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Name = "Authorization",
            Description = "JWT access token issued by /api/auth/login. Format: `Bearer <token>`.",
        };
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal);
        document.Components.SecuritySchemes["bearerAuth"] = bearer;
        return Task.CompletedTask;
    });
});

WebApplication app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<RequestBodySizeLimitMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseResponseCompression();

app.UseSecurityHeaders(policy => policy
    .AddDefaultSecurityHeaders()
    .AddStrictTransportSecurityMaxAgeIncludeSubDomains()
    .RemoveServerHeader());

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.json");
}

app.UseRouting();
app.UseRequestTimeouts();
if (app.Configuration.GetValue("RateLimiting:Enabled", true))
{
    app.UseRateLimiter();
}
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    // Liveness probe — host is up. Excludes external dependencies so a slow DB doesn't kill the pod.
    Predicate = static _ => false,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
}).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    // Readiness probe — all critical dependencies (database) are reachable.
    Predicate = static check => check.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
}).AllowAnonymous();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
}).AllowAnonymous();

app.MapControllers();

await app.RunAsync().ConfigureAwait(false);

// Public partial Program type exists so WebApplicationFactory<Program> in integration tests can
// reference the host. The protected constructor satisfies Sonar S1118 / CA1052 without forcing
// `static` (which would conflict with the partial top-level entry point).
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design", "S1118", Justification = "Top-level program with implicit Main; ctor is unused by design.")]
public partial class Program
{
    protected Program() { }
}
