using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using Overlink.PaymentsWebhook;

namespace Overlink.PaymentsWebhook.Tests;

public sealed class UgsPaymentBackendTests
{
    [Test]
    public async Task ExchangeIsEnvironmentScopedAndOnlyTwoFixedFunctionsAreInvoked()
    {
        int exchanges = 0;
        var handler = new Handler(async request =>
        {
            string body = await request.Content!.ReadAsStringAsync();
            if (request.RequestUri!.Host == "services.api.unity.com")
            {
                exchanges++;
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo($"https://services.api.unity.com/auth/v2/token-exchange?projectId={PaymentServiceOptions.ApprovedProject}&environmentId={PaymentServiceOptions.ApprovedEnvironment}"));
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.Content.Headers.ContentType!.MediaType, Is.EqualTo("application/json"));
                using var tokenRequest = JsonDocument.Parse(body);
                Assert.That(tokenRequest.RootElement.GetProperty("scopes").EnumerateArray()
                    .Select(scope => scope.GetString()), Is.EqualTo(new[] { "unity.projects.get" }));
                Assert.That(tokenRequest.RootElement.EnumerateObject().Count(), Is.EqualTo(1));
                Assert.That(request.Headers.Authorization!.Scheme, Is.EqualTo("Basic"));
                return new HttpResponseMessage(HttpStatusCode.Created)
                    { Content = new StringContent("{\"accessToken\":\"synthetic-access-token-not-real\"}") };
            }
            Assert.That(request.RequestUri.Host, Is.EqualTo("cloud-code.services.api.unity.com"));
            Assert.That(request.Headers.GetValues("UnityEnvironment"), Is.EqualTo(new[] { PaymentServiceOptions.ApprovedEnvironment }));
            Assert.That(request.Headers.Authorization!.Scheme, Is.EqualTo("Bearer"));
            Assert.That(body, Does.Not.Contain("synthetic-fixture-secret").And.Not.Contain("playerId"));
            using var json = JsonDocument.Parse(body);
            if (request.RequestUri.AbsolutePath.EndsWith("/AcceptMidtransNotification"))
            {
                Assert.That(json.RootElement.GetProperty("params").GetProperty("payload").GetString(), Is.EqualTo("raw-fixture"));
                return Response("{\"output\":true}");
            }
            Assert.That(request.RequestUri.AbsolutePath, Does.EndWith("/modules/OverlinkProgression/ReconcileTopUpOrders"));
            Assert.That(json.RootElement.GetProperty("params").GetProperty("accountOffset").GetInt32(), Is.EqualTo(3));
            return Response("{\"output\":{\"NextAccountOffset\":4,\"InspectedAccounts\":1,\"ProcessedOrders\":0,\"ReviewOrderIds\":[]}}");
        });
        using var backend = new UgsPaymentBackend(ReconciliationTests.Options(), new HttpClient(handler));
        Assert.That(await backend.AcceptAsync("raw-fixture", default), Is.True);
        Assert.That((await backend.ReconcileAsync(3, default)).NextAccountOffset, Is.EqualTo(4));
        Assert.That(exchanges, Is.EqualTo(1));
    }

    [TestCase(HttpStatusCode.BadRequest)]
    [TestCase(HttpStatusCode.Unauthorized)]
    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    [TestCase(HttpStatusCode.Redirect)]
    [TestCase(HttpStatusCode.InternalServerError)]
    public void AuthFailureNeverCallsCloudCodeOrLeaksBody(HttpStatusCode code)
    {
        int calls = 0;
        using var backend = new UgsPaymentBackend(ReconciliationTests.Options(), new HttpClient(new Handler(request =>
        {
            calls++;
            Assert.That(request.RequestUri!.Host, Is.EqualTo("services.api.unity.com"));
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent("sensitive-upstream-content") });
        })));
        var error = Assert.ThrowsAsync<BackendUnavailableException>(() => backend.AcceptAsync("fixture", default));
        Assert.That(error!.Message, Does.Not.Contain("sensitive-upstream-content"));
        Assert.That(error.Stage, Is.EqualTo("token-exchange"));
        Assert.That(error.HttpStatus, Is.EqualTo((int)code));
        Assert.That(calls, Is.EqualTo(1));
    }

    [TestCase(HttpStatusCode.Unauthorized)]
    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.UnprocessableEntity)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    [TestCase(HttpStatusCode.ServiceUnavailable)]
    public void CloudCodeDenialOrStorageFailureCannotBecomeAcceptance(HttpStatusCode code)
    {
        using var backend = new UgsPaymentBackend(ReconciliationTests.Options(), new HttpClient(new Handler(request =>
            Task.FromResult(request.RequestUri!.Host == "services.api.unity.com"
                ? Response("{\"accessToken\":\"synthetic-access-token-not-real\"}")
                : new HttpResponseMessage(code) { Content = new StringContent("sensitive-module-error") }))));
        var error = Assert.ThrowsAsync<BackendUnavailableException>(() => backend.AcceptAsync("fixture", default));
        Assert.That(error!.Message, Does.Not.Contain("sensitive-module-error"));
        Assert.That(error.Stage, Is.EqualTo("cloud-code"));
        Assert.That(error.HttpStatus, Is.EqualTo((int)code));
    }

    [TestCase("{\"output\":false}", false)]
    [TestCase("{\"output\":\"true\"}", false)]
    [TestCase("{\"output\":true}", true)]
    public async Task OnlyBooleanTrueIsDurableAcceptance(string response, bool expected)
    {
        using var backend = Backend(response);
        Assert.That(await backend.AcceptAsync("fixture", default), Is.EqualTo(expected));
    }

    [TestCase("{}")]
    [TestCase("not-json")]
    [TestCase("[]")]
    public void MalformedBackendEnvelopeIsRetryable(string response)
    {
        using var backend = Backend(response);
        Assert.ThrowsAsync<BackendUnavailableException>(() => backend.AcceptAsync("fixture", default));
    }

    [TestCase("{\"NextAccountOffset\":-1,\"InspectedAccounts\":1,\"ProcessedOrders\":0,\"ReviewOrderIds\":[]}")]
    [TestCase("{\"NextAccountOffset\":0,\"InspectedAccounts\":2,\"ProcessedOrders\":0,\"ReviewOrderIds\":[]}")]
    [TestCase("{\"NextAccountOffset\":0,\"InspectedAccounts\":1,\"ProcessedOrders\":3,\"ReviewOrderIds\":[]}")]
    [TestCase("{\"NextAccountOffset\":0,\"InspectedAccounts\":1,\"ProcessedOrders\":1,\"ReviewOrderIds\":[\"secret-or-log-injection\\n\"]}")]
    public void InvalidScanResponsesCannotDriveUnboundedWorkOrLogs(string output)
    {
        using var backend = Backend("{\"output\":" + output + "}");
        Assert.ThrowsAsync<BackendUnavailableException>(() => backend.ReconcileAsync(0, default));
    }

    [Test]
    public async Task ReconciliationCanContinueBeyondFormerBuyerLimit()
    {
        using var backend = Backend("{\"output\":{\"NextAccountOffset\":101,\"InspectedAccounts\":1,\"ProcessedOrders\":0,\"ReviewOrderIds\":[]}}");
        Assert.That((await backend.ReconcileAsync(100, default)).NextAccountOffset, Is.EqualTo(101));
    }

    [Test]
    public void OversizedResponseFailsWithoutEchoingIt()
    {
        using var backend = Backend(new string('x', 128 * 1024 + 1));
        Assert.ThrowsAsync<BackendUnavailableException>(() => backend.AcceptAsync("fixture", default));
    }

    [TestCase(false, "token-exchange", 400)]
    [TestCase(true, "cloud-code", 422)]
    public async Task WorkerLogsOnlySafeFailureMetadata(bool exchangeSucceeds, string stage, int status)
    {
        using var backend = new UgsPaymentBackend(ReconciliationTests.Options(), new HttpClient(new Handler(request =>
            Task.FromResult(exchangeSucceeds && request.RequestUri!.Host == "services.api.unity.com"
                ? Response("{\"accessToken\":\"synthetic-access-token-not-real\"}")
                : new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent("sensitive-error-body") }))));
        var logger = new CaptureLogger();
        var schedule = new ReconciliationSchedule(backend, ReconciliationTests.Options(),
            new WorkerHealth(new FakeTimeProvider()), logger);
        var before = DateTimeOffset.UtcNow;
        Assert.That(await schedule.TickAsync(default), Is.EqualTo(TimeSpan.FromSeconds(10)));
        Assert.That(logger.Exception, Is.Null);
        Assert.That(logger.Fields["Stage"], Is.EqualTo(stage));
        Assert.That(logger.Fields["HttpStatus"], Is.EqualTo(status));
        Assert.That(logger.Fields["RetrySeconds"], Is.EqualTo(10));
        Assert.That((DateTimeOffset)logger.Fields["AttemptUtc"]!, Is.InRange(before, DateTimeOffset.UtcNow));
        Assert.That(logger.Message, Does.Not.Contain("sensitive-error-body")
            .And.Not.Contain("synthetic-access-token").And.Not.Contain("synthetic-fixture-secret")
            .And.Not.Contain("synthetic-key-id"));
    }

    private sealed class CaptureLogger : ILogger<ReconciliationSchedule>
    {
        public string Message = "";
        public Exception? Exception;
        public Dictionary<string, object?> Fields = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Message = formatter(state, exception);
            Exception = exception;
            Fields = ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(x => x.Key, x => x.Value);
        }
    }

    private static UgsPaymentBackend Backend(string output) => new(ReconciliationTests.Options(), new HttpClient(new Handler(request =>
        Task.FromResult(Response(request.RequestUri!.Host == "services.api.unity.com"
            ? "{\"accessToken\":\"synthetic-access-token-not-real\"}" : output)))));

    private static HttpResponseMessage Response(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };
    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
