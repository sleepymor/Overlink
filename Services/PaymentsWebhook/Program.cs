using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Overlink.PaymentsWebhook;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 65536);
// Ingress never logs request bodies, authorization headers or upstream responses.
builder.Logging.AddFilter("Microsoft.AspNetCore.HttpLogging", LogLevel.None);
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Services.AddSingleton(builder.Configuration.GetSection("Payments").Get<PaymentServiceOptions>() ?? new());
builder.Services.AddSingleton<IPaymentBackend, UgsPaymentBackend>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<WorkerHealth>();
builder.Services.AddSingleton<ReconciliationSchedule>();
builder.Services.AddHostedService<ReconciliationWorker>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddTokenBucketLimiter("notifications", limiter =>
    {
        limiter.TokenLimit = 60;
        limiter.TokensPerPeriod = 30;
        limiter.ReplenishmentPeriod = TimeSpan.FromSeconds(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});
var app = builder.Build();
app.UseRateLimiter();
app.MapGet("/health/live", () => Results.Text("alive"));
app.MapGet("/health/ready", (PaymentServiceOptions options, WorkerHealth health) =>
    options.IsValid && health.IsReady ? Results.Text("ready") : Results.StatusCode(503));
app.MapGet("/payments/return", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'none'; frame-ancestors 'none'; base-uri 'none'";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    // No query values are echoed or treated as payment evidence.
    return Results.Content("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Overlink Sandbox</title><h1>Midtrans Sandbox</h1><p>No real money is charged.</p><p>Return to Overlink and choose Check status. This page does not confirm payment or grant Signal Credits.</p></html>", "text/html");
});
app.MapPost("/payments/midtrans/notifications", async (HttpContext context, IPaymentBackend backend, ILogger<Program> logger) =>
{
    if (context.Request.ContentLength > 65536) return Results.StatusCode(413);
    if (context.Request.ContentType?.Split(';')[0].Trim().Equals("application/json", StringComparison.OrdinalIgnoreCase) != true)
        return Results.StatusCode(415);
    string payload;
    try
    {
        using var buffer = new MemoryStream();
        var block = new byte[4096];
        int read;
        while ((read = await context.Request.Body.ReadAsync(block, context.RequestAborted)) > 0)
        {
            if (buffer.Length + read > 65536) return Results.StatusCode(413);
            buffer.Write(block, 0, read);
        }
        payload = new UTF8Encoding(false, true).GetString(buffer.ToArray());
        using var document = JsonDocument.Parse(payload, new JsonDocumentOptions { MaxDepth = 16 });
        if (document.RootElement.ValueKind != JsonValueKind.Object) return Results.BadRequest();
        foreach (string key in new[] { "order_id", "signature_key", "status_code", "gross_amount" })
            if (!document.RootElement.TryGetProperty(key, out var field) || field.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(field.GetString())) return Results.BadRequest();
    }
    catch (BadHttpRequestException) { return Results.StatusCode(413); }
    catch (Exception ex) when (ex is JsonException or DecoderFallbackException or IOException or OperationCanceledException)
    { return Results.BadRequest(); }
    try
    {
        // No local queue. Return 200 ONLY after Cloud Code confirms durable acceptance.
        if (await backend.AcceptAsync(payload, context.RequestAborted)) return Results.Ok();
        logger.LogWarning("payments.notification-not-accepted");
        context.Response.Headers.RetryAfter = "30";
        return Results.StatusCode(503);
    }
    catch (Exception)
    {
        logger.LogWarning("payments.notification-not-accepted");
        context.Response.Headers.RetryAfter = "30";
        return Results.StatusCode(503);
    }
}).RequireRateLimiting("notifications");
app.Run();

public partial class Program { }
