using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class PaymentOperationsTests
{
    private const string RequestId = "11111111-1111-4111-8111-111111111111";

    [Test]
    public async Task NotificationRequiresSignatureSecretAndNeverFallsBackToServerKey()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.AcceptNotificationAsync(
            Notification(created.OrderId, fixture.Configuration.ServerKey)));
        var account = await fixture.Repository.ForPlayerAsync("a");
        Assert.That((await fixture.Repository.ReadAsync(account)).Single().NotificationGeneration, Is.Zero);
        Assert.That(await fixture.Operations.AcceptNotificationAsync(Notification(created.OrderId)), Is.True);
        Assert.That((await fixture.Repository.ReadAsync(account)).Single().NotificationGeneration, Is.EqualTo(1));
        Assert.That(fixture.Progression.Record.State.PaymentReceipts, Is.Empty);
    }

    [Test]
    public async Task InvalidSignatureAndUnknownOrderCannotQueueWorkOrGrant()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.AcceptNotificationAsync(
            Notification(created.OrderId).Replace("75000.00", "75001.00")));
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.AcceptNotificationAsync(
            Notification("ols_abcdef012345_99999999999999999999999999999999")));
        var order = (await fixture.Repository.ReadAsync(await fixture.Repository.ForPlayerAsync("a"))).Single();
        Assert.That(order.NotificationGeneration, Is.Zero);
        Assert.That(fixture.Progression.Record.State.PaymentReceipts, Is.Empty);
    }

    [Test]
    public async Task RepeatedFailuresBackOffAndDoNotRetryEarly()
    {
        var fixture = await Fixture.Create();
        fixture.Midtrans.LoseCreateResponse = true;
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        int calls = fixture.Midtrans.CreatedIds.Count;
        await fixture.Restart().CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(fixture.Midtrans.CreatedIds.Count, Is.EqualTo(calls));
        var first = (await fixture.Repository.ReadAsync(await fixture.Repository.ForPlayerAsync("a"))).Single();
        fixture.Now = first.NextAttemptAt;
        await fixture.Restart().CreateAsync("a", "sc-315-v1", RequestId);
        var next = (await fixture.Repository.ReadAsync(await fixture.Repository.ForPlayerAsync("a"))).Single();
        Assert.That(next.NextAttemptAt - fixture.Now, Is.GreaterThan(first.NextAttemptAt - 1000));
        Assert.That(next.LastDiagnostic, Is.EqualTo("verification-or-commit-delayed"));
        Assert.That(next.CreationState, Is.EqualTo("creation-uncertain"));
        Assert.That(created.OrderId, Is.EqualTo(next.OrderId));
    }

    [Test]
    public async Task NotificationArrivingDuringVerificationRemainsDueAfterLeaseCompletes()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 100;
        fixture.Midtrans.Status = "pending";
        fixture.Midtrans.BeforeGet = async () =>
        {
            await fixture.Restart().AcceptNotificationAsync(Notification(created.OrderId));
        };
        await fixture.Operations.CheckAsync("a", created.OrderId);
        var order = (await fixture.Repository.ReadAsync(await fixture.Repository.ForPlayerAsync("a"))).Single();
        Assert.That(order.NotificationGeneration, Is.EqualTo(1));
        Assert.That(order.ProcessedGeneration, Is.Zero);
        Assert.That(order.NextAttemptAt, Is.Zero);
        fixture.Midtrans.Status = "settlement";
        await fixture.Restart().ReconcileAsync(0);
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [TestCase(1, false)]
    [TestCase(1, true)]
    [TestCase(2, false)]
    [TestCase(2, true)]
    [TestCase(3, false)]
    [TestCase(3, true)]
    [TestCase(4, false)]
    [TestCase(4, true)]
    public async Task FailureAtEveryLedgerBoundaryRecoversWithOneGrant(int boundary, bool afterCommit)
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 100;
        fixture.Midtrans.Status = "settlement";
        fixture.Store.FailWriteAt = fixture.Store.Writes + boundary;
        fixture.Store.FailAfterCommit = afterCommit;
        try { await fixture.Operations.CheckAsync("a", created.OrderId); }
        catch (TimeoutException) { /* ambiguous storage response is intentionally retryable */ }
        fixture.Now += 4000;
        fixture.Store.FailWriteAt = -1;
        var repaired = await fixture.Restart().CheckAsync("a", created.OrderId);
        Assert.That(repaired.FulfillmentState, Is.EqualTo("fulfilled"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
        Assert.That(fixture.Progression.Record.State.PaymentReceipts.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task FailedProgressionWriteBeforeCommitLeavesPaidOrderRecoverable()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 100;
        fixture.Midtrans.Status = "settlement";
        fixture.Progression.FailBeforeCommit = true;
        Assert.That((await fixture.Operations.CheckAsync("a", created.OrderId)).FulfillmentState, Is.EqualTo("awaiting-grant"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2400));
        fixture.Now += 4000;
        fixture.Progression.FailBeforeCommit = false;
        Assert.That((await fixture.Restart().CheckAsync("a", created.OrderId)).FulfillmentState, Is.EqualTo("fulfilled"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [TestCase("player", "worker", "issuer", "worker", "issuer")]
    [TestCase(null, "wrong", "issuer", "worker", "issuer")]
    [TestCase(null, "worker", "wrong", "worker", "issuer")]
    [TestCase(null, null, "issuer", "worker", "issuer")]
    [TestCase(null, "worker", "issuer", "", "issuer")]
    [TestCase(null, "worker", "issuer", "worker", "")]
    public void WorkerRejectsPlayersAndMissingOrWrongIdentity(string? player, string? user, string issuer, string expectedUser, string expectedIssuer) =>
        Assert.Throws<InvalidOperationException>(() => PaymentsModule.RequireWorker(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, player, user, issuer, expectedUser, expectedIssuer));

    [Test]
    public void WorkerRequiresApprovedEnvironment()
    {
        Assert.DoesNotThrow(() => PaymentsModule.RequireWorker(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, null, "worker", "issuer", "worker", "issuer"));
        Assert.Throws<InvalidOperationException>(() => PaymentsModule.RequireWorker(SandboxProvisioningPolicy.ProjectId,
            "production", null, "worker", "issuer", "worker", "issuer"));
    }

    private static string Notification(string orderId, string signatureKey = "synthetic-signature-secret") => JsonSerializer.Serialize(new
    {
        order_id = orderId, status_code = "200", gross_amount = "75000.00", currency = "IDR",
        merchant_id = "test-merchant", transaction_id = "txn-1", transaction_status = "settlement",
        signature_key = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(orderId + "20075000.00"
            + signatureKey))).ToLowerInvariant(),
        ignored_customer_details = "must-not-be-stored"
    });

    [Test]
    public async Task NotificationIsDurableAndDeduplicatedBeforeSuccessAndRestartRecovers()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        string payload = Notification(created.OrderId);
        Assert.That(await fixture.Operations.AcceptNotificationAsync(payload), Is.True);
        Assert.That(await fixture.Restart().AcceptNotificationAsync(payload), Is.True);
        var order = (await fixture.Repository.ReadAsync(await fixture.Repository.ForPlayerAsync("a"))).Single();
        Assert.That(order.NotificationGeneration, Is.EqualTo(1));
        Assert.That(order.LastNotificationHash, Is.Not.Empty);
        Assert.That(order.NextAttemptAt, Is.Zero);
        Assert.That(JsonSerializer.Serialize(order), Does.Not.Contain("must-not-be-stored").And.Not.Contain("signature_key"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2400));
        fixture.Midtrans.Status = "settlement";
        var result = await fixture.Restart().ReconcileAsync(0);
        Assert.That(result.ProcessedOrders, Is.EqualTo(1));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [Test]
    public async Task DurableAcceptanceFailureIsNotAcknowledged()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Store.BeforeWrite = () => throw new TimeoutException();
        Assert.ThrowsAsync<TimeoutException>(() => fixture.Operations.AcceptNotificationAsync(Notification(created.OrderId)));
        var order = (await fixture.Repository.ReadAsync(await fixture.Repository.ForPlayerAsync("a"))).Single();
        Assert.That(order.NotificationGeneration, Is.Zero);
        Assert.That(await fixture.Operations.AcceptNotificationAsync(Notification(created.OrderId)), Is.True);
    }

    [Test]
    public async Task MissedNotificationReconciliationFindsPaidOrderWhileClientIsClosed()
    {
        var fixture = await Fixture.Create();
        await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 4000;
        fixture.Midtrans.Status = "settlement";
        Assert.That((await fixture.Restart().ReconcileAsync(0)).ProcessedOrders, Is.EqualTo(1));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
        Assert.That((await fixture.Restart().ReconcileAsync(0)).ProcessedOrders, Is.Zero);
    }

    [Test]
    public async Task RecentOrderResponseIsBoundedAndLedgerLimitDoesNotEvictDeduplication()
    {
        var fixture = await Fixture.Create();
        var account = await fixture.Repository.ForPlayerAsync("a");
        await fixture.Repository.MutateAsync(account, ledger =>
        {
            for (int i = 0; i < PaymentOrderRepository.MaxOrders; i++)
            {
                var order = MidtransVerificationTests.Order(suffix: i.ToString("x32"));
                order.RequestId = Guid.NewGuid().ToString("D");
                order.CreatedAt = i;
                ledger.Add(order.OrderId, order);
            }
            return true;
        });
        var recent = await fixture.Operations.GetOrdersAsync("a");
        Assert.That(recent.Length, Is.EqualTo(20));
        Assert.That(recent.First().CreatedAt, Is.EqualTo(PaymentOrderRepository.MaxOrders - 1));
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId));
        Assert.That((await fixture.Repository.ReadAsync(account)).Length, Is.EqualTo(PaymentOrderRepository.MaxOrders));
    }

    [Test]
    public async Task RepeatedClicksAndRestartReturnSameOrderAndCheckout()
    {
        var fixture = await Fixture.Create();
        var first = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        var second = await fixture.Restart().CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(second.OrderId, Is.EqualTo(first.OrderId));
        Assert.That(second.CheckoutUrl, Is.EqualTo(first.CheckoutUrl));
        Assert.That(fixture.Midtrans.CreatedIds, Has.Count.EqualTo(1));
        Assert.That((await fixture.Operations.GetOrdersAsync("a")).Length, Is.EqualTo(1));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2400));
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.CreateAsync("a", "sc-660-v1", RequestId));
    }

    [Test]
    public async Task SimultaneousSameRequestHasOneExternalCreator()
    {
        var fixture = await Fixture.Create();
        fixture.Midtrans.BeforeCreate = async () =>
        {
            var inFlight = await fixture.Restart().CreateAsync("a", "sc-315-v1", RequestId);
            Assert.That(inFlight.CreationState, Is.EqualTo("creation-uncertain"));
            Assert.That(inFlight.CheckoutUrl, Is.Empty);
        };
        var result = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(result.CheckoutUrl, Is.Not.Empty);
        Assert.That(fixture.Midtrans.CreatedIds, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task LostSnapResponseAnd404StatusReuseSameLogicalOrder()
    {
        var fixture = await Fixture.Create();
        fixture.Midtrans.LoseCreateResponse = true;
        var first = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(first.CreationState, Is.EqualTo("creation-uncertain"));
        Assert.That(first.CheckoutUrl, Is.Empty);
        fixture.Now += 4000;
        fixture.Midtrans.LoseCreateResponse = false;
        var second = await fixture.Restart().CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(second.OrderId, Is.EqualTo(first.OrderId));
        Assert.That(second.CheckoutUrl, Is.Not.Empty);
        Assert.That(fixture.Midtrans.CreatedIds.Distinct().Count(), Is.EqualTo(1));
        Assert.That((await fixture.Operations.GetOrdersAsync("a")).Length, Is.EqualTo(1));
    }

    [Test]
    public async Task LostLedgerResponseBeforeSnapDoesNotCreateNewOrderOnRetry()
    {
        var fixture = await Fixture.Create();
        fixture.Store.LoseWriteResponse = true;
        Assert.ThrowsAsync<TimeoutException>(() => fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId));
        fixture.Store.LoseWriteResponse = false;
        var result = await fixture.Restart().CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(result.OrderId, Does.EndWith(RequestId.Replace("-", "")));
        Assert.That((await fixture.Operations.GetOrdersAsync("a")).Length, Is.EqualTo(1));
        Assert.That(fixture.Midtrans.CreatedIds.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task PaidAfterUncertainCreationIsFulfilledRatherThanRecreated()
    {
        var fixture = await Fixture.Create();
        fixture.Midtrans.LoseCreateResponse = true;
        await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 4000;
        fixture.Midtrans.Status = "settlement";
        var result = await fixture.Restart().CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(result.FulfillmentState, Is.EqualTo("fulfilled"));
        Assert.That(result.CheckoutUrl, Is.Empty);
        Assert.That(fixture.Midtrans.CreatedIds.Count, Is.EqualTo(1));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [Test]
    public async Task ManualCheckAndWorkerUseSameVerifierAndGrantOnlyOnce()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 100;
        fixture.Midtrans.Status = "settlement";
        var result = await fixture.Operations.CheckAsync("a", created.OrderId);
        Assert.That(result.FulfillmentState, Is.EqualTo("fulfilled"));
        fixture.Now += 4000;
        await fixture.Restart().ProcessAsync(await fixture.Repository.ForOrderAsync(created.OrderId), created.OrderId);
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
        Assert.That(fixture.Progression.Record.State.PaymentReceipts.Count, Is.EqualTo(1));
        Assert.That(fixture.Progression.Record.State.Fragments, Is.Zero);
        Assert.That(fixture.Progression.Record.State.StandardPacks, Is.Zero);
        Assert.That(fixture.Progression.Record.State.LoyaltyPacks, Is.Zero);
        Assert.That(fixture.Progression.Record.State.PurchasedPacks, Is.Zero);
    }

    [Test]
    public async Task PaidReceiptRepairsLostCommitResponseAndOrderCompletionFailure()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 100;
        fixture.Midtrans.Status = "settlement";
        fixture.Progression.LoseResponse = true;
        var delayed = await fixture.Operations.CheckAsync("a", created.OrderId);
        Assert.That(delayed.FulfillmentState, Is.EqualTo("awaiting-grant"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
        fixture.Now += 4000;
        fixture.Progression.LoseResponse = false;
        var repaired = await fixture.Restart().CheckAsync("a", created.OrderId);
        Assert.That(repaired.FulfillmentState, Is.EqualTo("fulfilled"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [Test]
    public async Task PendingAfterFulfillmentCannotDowngradeAndRefundRequiresReview()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 100;
        fixture.Midtrans.Status = "settlement";
        await fixture.Operations.CheckAsync("a", created.OrderId);
        fixture.Now += 4000;
        fixture.Midtrans.Status = "pending";
        var late = await fixture.Operations.CheckAsync("a", created.OrderId);
        Assert.That(late.FulfillmentState, Is.EqualTo("fulfilled"));
        Assert.That(late.PaymentState, Is.EqualTo("paid"));
        fixture.Now += 4000;
        fixture.Midtrans.Status = "refund";
        var reversal = await fixture.Operations.CheckAsync("a", created.OrderId);
        Assert.That(reversal.FulfillmentState, Is.EqualTo("needs-review"));
        Assert.That(reversal.PaymentState, Is.EqualTo("reversed"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [Test]
    public async Task OverflowRequiresReviewAndRetainsPaidEvidenceWithoutPartialGrant()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        var record = fixture.Progression.Record;
        record.State.SignalCredits = int.MaxValue;
        fixture.Progression.Json = JsonSerializer.Serialize(record);
        fixture.Midtrans.Status = "settlement";
        for (int i = 0; i < 10; i++)
        {
            fixture.Now += 4000;
            await fixture.Restart().CheckAsync("a", created.OrderId);
        }
        var order = (await fixture.Operations.GetOrdersAsync("a")).Single();
        Assert.That(order.PaymentState, Is.EqualTo("paid"));
        Assert.That(order.FulfillmentState, Is.EqualTo("needs-review"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(int.MaxValue));
        Assert.That(fixture.Progression.Record.State.PaymentReceipts, Is.Empty);
        // Correcting the account's balance under operator procedure allows repair;
        // an eligible fresh independent status makes this recoverable, not erased.
        record.State.SignalCredits = 100;
        fixture.Progression.Json = JsonSerializer.Serialize(record);
        fixture.Now += 4000;
        Assert.That((await fixture.Restart().CheckAsync("a", created.OrderId)).FulfillmentState, Is.EqualTo("fulfilled"));
        Assert.That(fixture.Progression.Record.State.SignalCredits, Is.EqualTo(415));
    }

    [Test]
    public async Task AnotherAccountCannotListResumeOrCheckOrder()
    {
        var fixture = await Fixture.Create();
        var registry = new SandboxAccountRegistry();
        registry.Accounts.Add("abcdef012345", new() { PlayerId = "a", LedgerId = "overlink_orders_abcdef012345" });
        registry.Accounts.Add("000000000000", new() { PlayerId = "b", LedgerId = "overlink_orders_000000000000" });
        fixture.Store.Seed(SandboxProvisioningPolicy.RegistryId, SandboxProvisioningPolicy.RegistryKey, registry);
        fixture.Store.Seed("overlink_orders_000000000000", SandboxProvisioningPolicy.LedgerKey,
            new SandboxOrderLedger { PlayerId = "b", RoutingId = "000000000000" });
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        Assert.That(await fixture.Operations.GetOrdersAsync("b"), Is.Empty);
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.CheckAsync("b", created.OrderId));
        var other = await fixture.Operations.CreateAsync("b", "sc-315-v1", RequestId);
        Assert.That(other.OrderId, Is.Not.EqualTo(created.OrderId));
    }

    [Test]
    public async Task DisabledCheckoutStillAllowsExistingPaymentFulfillment()
    {
        var fixture = await Fixture.Create();
        var created = await fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId);
        fixture.Now += 100;
        fixture.Midtrans.Status = "settlement";
        fixture.Configuration = await Configuration(false);
        var operations = fixture.Restart();
        Assert.ThrowsAsync<InvalidOperationException>(() => operations.CreateAsync("a", "sc-315-v1", Guid.NewGuid().ToString("D")));
        Assert.That((await operations.CheckAsync("a", created.OrderId)).FulfillmentState, Is.EqualTo("fulfilled"));
    }

    [Test]
    public async Task UnknownPackageMalformedRequestOrNoReceiptHeadroomNeverCallsMidtrans()
    {
        var fixture = await Fixture.Create();
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.CreateAsync("a", "fragments", RequestId));
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.CreateAsync("a", "sc-315-v1", "bad-request"));
        var record = fixture.Progression.Record;
        for (int i = 0; i < PaymentCreditGrant.MaxPaymentReceipts; i++) record.State.PaymentReceipts[i.ToString()] = new();
        fixture.Progression.Json = JsonSerializer.Serialize(record);
        Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Operations.CreateAsync("a", "sc-315-v1", RequestId));
        Assert.That(fixture.Midtrans.CreatedIds, Is.Empty);
    }

    private static Task<SandboxPaymentConfiguration> Configuration(bool enabled = true) => SandboxPaymentConfiguration.LoadAsync(
        SandboxProvisioningPolicy.ProjectId, SandboxProvisioningPolicy.EnvironmentId, name => Task.FromResult<string?>(name switch
        {
            SandboxPaymentConfiguration.ServerKeySecret => "SB-Mid-server-test-fixture-not-a-key",
            SandboxPaymentConfiguration.SignatureSecretKeySecret => "synthetic-signature-secret",
            SandboxPaymentConfiguration.MerchantIdSecret => "test-merchant",
            SandboxPaymentConfiguration.EnabledSecret => enabled ? "true" : "false",
            SandboxPaymentConfiguration.ReturnUrlSecret => "https://example.invalid/payments/return",
            _ => null
        }));

    private sealed class Fixture
    {
        public MemoryPaymentStore Store = new();
        public ProgressionStore Progression = new();
        public FakeMidtrans Midtrans = new();
        public SandboxPaymentConfiguration Configuration = null!;
        public long Now = 1000;
        public PaymentOperations Operations = null!;
        public PaymentOrderRepository Repository => new(Store);
        public PaymentOperations Restart() => new(Repository, new(Progression), Midtrans, Configuration,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance, () => Now);
        public static async Task<Fixture> Create()
        {
            var fixture = new Fixture { Configuration = await PaymentOperationsTests.Configuration() };
            fixture.Operations = fixture.Restart();
            return fixture;
        }
    }

    private sealed class FakeMidtrans : IMidtransSandboxClient
    {
        public readonly List<string> CreatedIds = new();
        public bool LoseCreateResponse;
        public string? Status;
        public Func<Task>? BeforeCreate;
        public Func<Task>? BeforeGet;
        public async Task<string> CreateCheckoutAsync(PaymentOrder order, SandboxPaymentConfiguration configuration)
        {
            CreatedIds.Add(order.OrderId);
            var hook = BeforeCreate;
            BeforeCreate = null;
            if (hook != null) await hook();
            if (LoseCreateResponse) throw new TimeoutException();
            return "https://app.sandbox.midtrans.com/snap/v4/redir/fixture-token";
        }
        public async Task<MidtransMessage?> GetStatusAsync(PaymentOrder order, SandboxPaymentConfiguration configuration)
        {
            var hook = BeforeGet;
            BeforeGet = null;
            if (hook != null) await hook();
            return Status == null ? null : new MidtransMessage
            {
                OrderId = order.OrderId, GrossAmount = order.Package.PriceIdr + ".00", Currency = "IDR",
                MerchantId = configuration.MerchantId, TransactionId = "txn-1", Status = Status,
                PaymentType = "credit_card", FraudStatus = "accept", StatusCode = "200"
            };
        }
    }

    private sealed class ProgressionStore : IProtectedProgressionStore
    {
        public string Json = JsonSerializer.Serialize(new ProtectedProgressionRecord { Provisioned = true });
        private string writeLock = "initial";
        public bool LoseResponse;
        public bool FailBeforeCommit;
        public ProtectedProgressionRecord Record => JsonSerializer.Deserialize<ProtectedProgressionRecord>(Json)!;
        public Task<ProtectedProgressionRead?> ReadAsync(string playerId) => Task.FromResult<ProtectedProgressionRead?>(new(Json, writeLock));
        public Task<bool> TryReplaceAsync(string playerId, string json, string readWriteLock)
        {
            if (FailBeforeCommit) throw new TimeoutException();
            if (writeLock != readWriteLock) return Task.FromResult(false);
            Json = json;
            writeLock = Guid.NewGuid().ToString("N");
            if (LoseResponse) throw new TimeoutException();
            return Task.FromResult(true);
        }
    }
}
