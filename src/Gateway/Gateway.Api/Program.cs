using System.Text.RegularExpressions;
using Gateway.Api.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console());

builder.Services.AddGatewayCors(builder.Configuration);
builder.Services.AddGatewayRateLimiting(builder.Configuration);
builder.Services.AddHealthChecks();
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

// Services expose resources at their root, so a catch-all route would also reach their
// infrastructure endpoints. Those must never be public.
var internalPaths = new Regex(
    @"^/api/[^/]+/(health|\.well-known|openapi|scalar)(/|$)",
    RegexOptions.IgnoreCase | RegexOptions.Compiled);

app.UseSerilogRequestLogging();
app.UseRouting();

// CORS must answer preflight requests before the rate limiter sees them.
app.UseCors();
app.UseRateLimiter();

app.Use((context, next) =>
{
    if (internalPaths.IsMatch(context.Request.Path.Value ?? string.Empty))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }

    return next(context);
});

app.MapGet("/", () => Results.Ok(new { service = "gateway", status = "running" }));
app.MapHealthChecks("/health");
app.MapReverseProxy();

app.Run();