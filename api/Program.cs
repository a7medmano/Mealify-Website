using System.Threading.RateLimiting;
using Mealify.Api.Data;
using Mealify.Api.Endpoints;
using Mealify.Api.Infrastructure;
using Mealify.Api.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (!string.IsNullOrWhiteSpace(databaseUrl))
        options.UseNpgsql(ConnectionStrings.FromDatabaseUrl(databaseUrl));
    else
        options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=mealify.db");
});

var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS")
                   ?? builder.Configuration["Cors:Origins"]
                   ?? "https://mealify-ng.onrender.com,http://localhost:4400")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddProblemResponses();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = 1;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        // A refusal that says when to come back is the difference between a retry and a bug report.
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        await ErrorHandling.WriteProblem(context.HttpContext, StatusCodes.Status429TooManyRequests,
            "Too many requests", "Too many requests from this address. Wait a moment and try again.");
    };
    // The two public forms. Generous enough that a person typing slowly never sees it, tight enough
    // that a script cannot fill the table.
    options.AddPolicy("write", context => RateLimitPartition.GetFixedWindowLimiter(
        CallerAddress.Of(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(10),
            QueueLimit = 0
        }));
});

var app = builder.Build();

// First: every request gets an id, and every answer says what it was.
app.UseRequestId();

app.UseProblemResponses();
app.UseRouting();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Frame-Options"] = "DENY";
    headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    if (!app.Environment.IsDevelopment())
        headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
    await next();
});

app.UseForwardedHeaders();
app.UseCors();
app.UseRateLimiter();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (string.IsNullOrWhiteSpace(databaseUrl))
        await db.Database.EnsureCreatedAsync();
    else
        await db.Database.MigrateAsync();
    await Seed.InitialiseAsync(db, app.Logger);
    app.Logger.LogInformation("Database ready at {Database} ({Provider})",
        db.Database.GetDbConnection().Database, db.Database.ProviderName);
}

app.MapGet("/api/health", async (AppDbContext db) =>
{
    int dishes, messages, subscribers;
    try
    {
        dishes = await db.MenuItems.CountAsync();
        messages = await db.Messages.CountAsync();
        subscribers = await db.Subscribers.CountAsync();
    }
    catch (Exception) { dishes = messages = subscribers = -1; }
    return Results.Ok(new
    {
        status = "ok",
        dishes,
        messages,
        subscribers,
        storage = string.IsNullOrWhiteSpace(databaseUrl) ? "sqlite" : "postgres",
        timeUtc = DateTime.UtcNow
    });
}).WithTags("Health").WithSummary("Liveness and how many dishes, messages and subscribers are stored");

app.MapApiEndpoints();

app.Use(async (ctx, next) =>
{
    await next();
    if (ctx.Response.StatusCode == StatusCodes.Status404NotFound && !ctx.Response.HasStarted && ctx.GetEndpoint() is null)
    {
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
            title = "Not found",
            status = StatusCodes.Status404NotFound,
            detail = $"No endpoint matches {ctx.Request.Method} {ctx.Request.Path}.",
            instance = ctx.Request.Path.Value,
            traceId = ctx.TraceIdentifier
        }));
    }
});

app.Run();

// The test project hosts the API in process; this makes the top-level Program visible to it.
public partial class Program { }

/// <summary>
/// Who the request came from, for the rate limiter's partition key.
///
/// Cloudflare sits in front of this service, so the socket address is the edge, not the visitor:
/// keying on it put every visitor in one bucket, where thirty requests a minute from anybody locked
/// everybody else out. The visitor's address is the header Cloudflare sets, and the first hop of
/// X-Forwarded-For is the fallback for a deployment without it.
/// </summary>
public static class CallerAddress
{
    public static string Of(HttpContext context)
    {
        var cloudflare = context.Request.Headers["CF-Connecting-IP"].ToString();
        if (!string.IsNullOrWhiteSpace(cloudflare)) return cloudflare.Trim();

        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwarded)) return forwarded.Split(',')[0].Trim();

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
