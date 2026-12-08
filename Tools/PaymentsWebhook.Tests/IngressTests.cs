using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using Overlink.PaymentsWebhook;

namespace Overlink.PaymentsWebhook.Tests;

public sealed class IngressTests
{
    private const string Payload = "{\"order_id\":\"fixture-order\",\"status_code\":\"200\",\"gross_amount\":\"75000.00\",\"signature_key\":\"synthetic-not-a-signature\"}";

    [TestCase("not-json", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("[]", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("{}", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("{\"order_id\":1}", "application/json", HttpStatusCode.BadRequest)]
    [TestCase(Payload, "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task MalformedRequestsNeverReachBackend(string body, string type, HttpStatusCode expected)
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        using var response = await client.PostAsync("/payments/midtrans/notifications", new StringContent(body, Encoding.UTF8, type));
        Assert.That(response.StatusCode, Is.EqualTo(expected));
        Assert.That(app.Backend.Accepted, Is.Empty);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task OversizedDeclaredAndStreamingRequestsAreRejected(bool streaming)
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        byte[] bytes = Encoding.UTF8.GetBytes(new string('x', 65537));
        using HttpContent content = streaming ? new UnknownLengthContent(bytes) : new ByteArrayContent(bytes);
        content.Headers.ContentType = new("application/json");
        using var response = await client.PostAsync("/payments/midtrans/notifications", content);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge));
        Assert.That(app.Backend.Accepted, Is.Empty);
    }

    [Test]
    public async Task InvalidUtf8NeverReachesBackend()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        using var content = new ByteArrayContent(new byte[] { 0xff, 0xfe, 0xc0 });
        content.Headers.ContentType = new("application/json");
        Assert.That((await client.PostAsync("/payments/midtrans/notifications", content)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(app.Backend.Accepted, Is.Empty);
    }

    [Test]
    public async Task AcknowledgementWaitsForDurableAcceptanceAndDuplicatesAreForwarded()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var committed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        app.Backend.OnAccept = _ => { entered.TrySetResult(); return committed.Task; };
        Task<HttpResponseMessage> pending = client.PostAsync("/payments/midtrans/notifications", new StringContent(Payload, Encoding.UTF8, "application/json"));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.That(pending.IsCompleted, Is.False);
        committed.SetResult(true);
        Assert.That((await pending).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await client.PostAsync("/payments/midtrans/notifications", new StringContent(Payload, Encoding.UTF8, "application/json"))).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(app.Backend.Accepted, Is.EqualTo(new[] { Payload, Payload }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task StorageOrAuthorizationFailureReturnsRetryableFailureWithoutEchoingDetails(bool throws)
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        app.Backend.OnAccept = _ => throws ? throw new InvalidOperationException("sensitive-upstream-content") : Task.FromResult(false);
        using var response = await client.PostAsync("/payments/midtrans/notifications", new StringContent(Payload, Encoding.UTF8, "application/json"));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(response.Headers.RetryAfter!.Delta, Is.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Not.Contain("sensitive-upstream-content").And.Not.Contain("signature"));
        Assert.That(string.Join("\n", app.Logs.Messages), Does.Contain("payments.notification-not-accepted")
            .And.Not.Contain("sensitive-upstream-content").And.Not.Contain("synthetic-not-a-signature"));
    }

    [Test]
    public async Task ReturnPageIgnoresSuccessAndScriptParametersAndHasNoGrantAction()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        using var response = await client.GetAsync("/payments/return?transaction_status=settlement&order_id=attacker-value&x=%3Cscript%3E");
        string html = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("Sandbox").And.Contain("does not confirm payment").And.Not.Contain("attacker-value").And.Not.Contain("<script>"));
        Assert.That(response.Headers.CacheControl!.NoStore, Is.True);
        Assert.That(app.Backend.Accepted, Is.Empty);
    }

    [Test]
    public async Task MissingConfigurationIsNotReadyAndDoesNotExposeSecrets()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        Assert.That((await client.GetAsync("/health/live")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var response = await client.GetAsync("/health/ready");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Not.Contain("Secret").And.Not.Contain("Key"));
    }

    [Test]
    public async Task ReadinessRequiresRecentBackendSuccessEvenWithValidConfiguration()
    {
        using var app = new TestApp { Options = ReconciliationTests.Options() };
        using var client = app.CreateClient();
        Assert.That((await client.GetAsync("/health/ready")).StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        app.Services.GetRequiredService<WorkerHealth>().Succeeded();
        Assert.That((await client.GetAsync("/health/ready")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        app.Clock.Advance(TimeSpan.FromSeconds(120));
        Assert.That((await client.GetAsync("/health/ready")).StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    }

    [Test]
    public async Task BurstLimitReturns429RatherThanQueueingUnboundedBackendCalls()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        // Hold responses so the bucket cannot depend on slow upstream throughput.
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        app.Backend.OnAccept = _ => release.Task;
        var pending = Enumerable.Range(0, 80).Select(_ => client.PostAsync("/payments/midtrans/notifications",
            new StringContent(Payload, Encoding.UTF8, "application/json"))).ToArray();
        try
        {
            Task<HttpResponseMessage> rejected = await Task.WhenAny(pending).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That((await rejected).StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        }
        finally { release.TrySetResult(true); }
        await Task.WhenAll(pending);
    }

    private sealed class TestApp : WebApplicationFactory<Program>
    {
        public readonly StubBackend Backend = new();
        public readonly CaptureLogs Logs = new();
        public readonly FakeTimeProvider Clock = new();
        public PaymentServiceOptions Options = new();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IHostedService>();
                services.RemoveAll<IPaymentBackend>();
                services.RemoveAll<PaymentServiceOptions>();
                services.AddSingleton<IPaymentBackend>(Backend);
                services.AddSingleton(Options);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);
                services.AddSingleton<ILoggerProvider>(Logs);
            });
        }
    }

    private sealed class UnknownLengthContent(byte[] bytes) : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(bytes).AsTask();
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
    }
}

internal sealed class CaptureLogs : ILoggerProvider
{
    public readonly System.Collections.Concurrent.ConcurrentQueue<string> Messages = new();
    public ILogger CreateLogger(string name) => new Capture(this);
    public void Dispose() { }
    private sealed class Capture(CaptureLogs owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> format)
        {
            owner.Messages.Enqueue(format(state, exception));
            if (exception != null) owner.Messages.Enqueue(exception.ToString());
        }
    }
}

internal sealed class StubBackend : IPaymentBackend
{
    public readonly System.Collections.Concurrent.ConcurrentQueue<string> Accepted = new();
    public readonly System.Collections.Concurrent.ConcurrentQueue<int> Offsets = new();
    public Func<string, Task<bool>> OnAccept = _ => Task.FromResult(true);
    public Func<int, Task<ReconciliationResult>> OnReconcile = offset => Task.FromResult(new ReconciliationResult(offset + 1, 1, 0, Array.Empty<string>()));
    public Task<bool> AcceptAsync(string payload, CancellationToken token) { Accepted.Enqueue(payload); return OnAccept(payload); }
    public Task<ReconciliationResult> ReconcileAsync(int offset, CancellationToken token) { Offsets.Enqueue(offset); return OnReconcile(offset); }
}
