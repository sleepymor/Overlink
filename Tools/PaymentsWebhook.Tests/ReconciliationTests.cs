using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using Overlink.PaymentsWebhook;

namespace Overlink.PaymentsWebhook.Tests;

public sealed class ReconciliationTests
{
    internal static PaymentServiceOptions Options() => new()
    {
        ProjectId = PaymentServiceOptions.ApprovedProject, EnvironmentId = PaymentServiceOptions.ApprovedEnvironment,
        KeyId = "synthetic-key-id", SecretKey = "synthetic-fixture-secret", ReconcileSeconds = 5
    };

    [Test]
    public async Task RestartRescansDurableWorkFromZeroAndEachTickProcessesOnePage()
    {
        var backend = new StubBackend();
        var health = new WorkerHealth(new FakeTimeProvider());
        ReconciliationSchedule Create() => new(backend, Options(), health, NullLogger<ReconciliationSchedule>.Instance);
        var first = Create();
        Assert.That(await first.TickAsync(default), Is.EqualTo(TimeSpan.FromSeconds(5)));
        await first.TickAsync(default);
        Assert.That(backend.Offsets, Is.EqualTo(new[] { 0, 1 }));
        // Actual records/leases are held by the backend; losing the cursor only
        // revisits the beginning and cannot lose or locally fabricate work.
        await Create().TickAsync(default);
        Assert.That(backend.Offsets, Is.EqualTo(new[] { 0, 1, 0 }));
        Assert.That(health.IsReady, Is.True);
    }

    [Test]
    public async Task RepeatedFailureBackoffIsBoundedAndRecoveryResetsIt()
    {
        var backend = new StubBackend { OnReconcile = _ => throw new BackendUnavailableException() };
        var health = new WorkerHealth(new FakeTimeProvider());
        var schedule = new ReconciliationSchedule(backend, Options(), health, NullLogger<ReconciliationSchedule>.Instance);
        var delays = new List<double>();
        for (int i = 0; i < 9; i++) delays.Add((await schedule.TickAsync(default)).TotalSeconds);
        Assert.That(delays, Is.EqualTo(new[] { 10d, 20, 40, 80, 160, 300, 300, 300, 300 }));
        Assert.That(backend.Offsets, Has.All.EqualTo(0));
        Assert.That(health.IsReady, Is.False);
        backend.OnReconcile = _ => Task.FromResult(new ReconciliationResult(1, 1, 0, Array.Empty<string>()));
        Assert.That(await schedule.TickAsync(default), Is.EqualTo(TimeSpan.FromSeconds(5)));
        Assert.That(health.IsReady, Is.True);
        backend.OnReconcile = _ => throw new BackendUnavailableException();
        Assert.That(await schedule.TickAsync(default), Is.EqualTo(TimeSpan.FromSeconds(10)));
    }

    [Test]
    public async Task HealthExpiresWithoutSuccessfulAuthorizedReconciliation()
    {
        var time = new FakeTimeProvider();
        var health = new WorkerHealth(time);
        Assert.That(health.IsReady, Is.False);
        health.Succeeded();
        Assert.That(health.IsReady, Is.True);
        time.Advance(TimeSpan.FromSeconds(120));
        Assert.That(health.IsReady, Is.False);
        var backend = new StubBackend();
        var schedule = new ReconciliationSchedule(backend, new(), health, NullLogger<ReconciliationSchedule>.Instance);
        await schedule.TickAsync(default);
        Assert.That(health.IsReady, Is.False);
        Assert.That(backend.Offsets, Is.Empty);
    }

    [TestCase("project")]
    [TestCase("environment")]
    [TestCase("key")]
    [TestCase("secret")]
    [TestCase("interval")]
    public async Task InvalidConfigurationNeverCallsUgs(string field)
    {
        var options = Options();
        switch (field)
        {
            case "project": options.ProjectId = "production"; break;
            case "environment": options.EnvironmentId = "production"; break;
            case "key": options.KeyId = ""; break;
            case "secret": options.SecretKey = ""; break;
            default: options.ReconcileSeconds = 0; break;
        }
        var backend = new StubBackend();
        var health = new WorkerHealth(new FakeTimeProvider());
        await new ReconciliationSchedule(backend, options, health, NullLogger<ReconciliationSchedule>.Instance).TickAsync(default);
        Assert.That(backend.Offsets, Is.Empty);
        Assert.That(health.IsReady, Is.False);
    }
}
