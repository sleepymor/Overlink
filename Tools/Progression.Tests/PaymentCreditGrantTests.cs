using System;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class PaymentCreditGrantTests
{
    private static readonly VerifiedPaymentGrant Grant = new("order-1", "transaction-1", "sc-315-v1", 315);

    [Test]
    public async Task DuplicateGrantLeavesOtherEntitlementsUnchanged()
    {
        var store = new Store();
        var repository = new ProtectedProgressionRepository(store);
        var grant = new PaymentCreditGrant(repository);
        Assert.That(await grant.ApplyAsync("a", Grant), Is.True);
        Assert.That(await grant.ApplyAsync("a", Grant), Is.False);
        var state = store.Record.State;
        Assert.That(state.SignalCredits, Is.EqualTo(2715));
        Assert.That(state.PaymentReceipts.Count, Is.EqualTo(1));
        Assert.That(state.Fragments, Is.Zero);
        Assert.That(state.PurchasedPacks, Is.Zero);
        Assert.That(state.StandardPacks, Is.Zero);
        Assert.That(state.LoyaltyPacks, Is.Zero);
        Assert.That(state.LoyaltyGranted, Is.Zero);
        Assert.That(state.Owned, Is.Empty);
    }

    [Test]
    public async Task ConcurrentDuplicateReappliesReceiptCheck()
    {
        var store = new Store();
        var grant = new PaymentCreditGrant(new ProtectedProgressionRepository(store));
        store.BeforeWrite = async () => { Assert.That(await grant.ApplyAsync("a", Grant), Is.True); };
        Assert.That(await grant.ApplyAsync("a", Grant), Is.False);
        Assert.That(store.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [Test]
    public async Task LostCommitResponseCanBeRetriedWithoutAnotherGrant()
    {
        var store = new Store { LoseResponse = true };
        var grant = new PaymentCreditGrant(new ProtectedProgressionRepository(store));
        Assert.ThrowsAsync<TimeoutException>(() => grant.ApplyAsync("a", Grant));
        store.LoseResponse = false;
        Assert.That(await grant.ApplyAsync("a", Grant), Is.False);
        Assert.That(store.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    [Test]
    public async Task ReceiptSurvivesRoutinePurchaseHistoryTrimmingAndRestart()
    {
        var store = new Store();
        var repository = new ProtectedProgressionRepository(store);
        await new PaymentCreditGrant(repository).ApplyAsync("a", Grant);
        await repository.MutateAsync("a", state => state.SignalCredits = 20000);
        var operations = new ProgressionOperations(repository);
        for (int i = 0; i < 130; i++) await operations.PurchasePack("a", 1, "purchase-" + i);
        Assert.That(store.Record.State.PurchaseReceipts.Count, Is.EqualTo(128));
        Assert.That(await new PaymentCreditGrant(new ProtectedProgressionRepository(store)).ApplyAsync("a", Grant), Is.False);
        Assert.That(store.Record.State.SignalCredits, Is.EqualTo(7000));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void InvalidGrantNeverWrites(int total)
    {
        var store = new Store();
        Assert.ThrowsAsync<InvalidOperationException>(() => new PaymentCreditGrant(new ProtectedProgressionRepository(store))
            .ApplyAsync("a", Grant with { TotalCredits = total }));
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public void OverflowLeavesBalanceAndReceiptUnchanged()
    {
        var store = new Store();
        var record = store.Record;
        record.State.SignalCredits = int.MaxValue;
        store.Json = JsonSerializer.Serialize(record);
        Assert.ThrowsAsync<OverflowException>(() => new PaymentCreditGrant(new ProtectedProgressionRepository(store)).ApplyAsync("a", Grant));
        Assert.That(store.Record.State.PaymentReceipts, Is.Empty);
        Assert.That(store.Record.State.SignalCredits, Is.EqualTo(int.MaxValue));
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public void ReceiptCountAndByteBudgetFailWithoutPartialGrant()
    {
        var store = new Store();
        var record = store.Record;
        for (int i = 0; i < PaymentCreditGrant.MaxPaymentReceipts; i++) record.State.PaymentReceipts["old-" + i] = new();
        store.Json = JsonSerializer.Serialize(record);
        var grant = new PaymentCreditGrant(new ProtectedProgressionRepository(store));
        Assert.ThrowsAsync<InvalidOperationException>(() => grant.ApplyAsync("a", Grant));
        Assert.That(store.Writes, Is.Zero);
        record.State.PaymentReceipts.Clear();
        record.State.StarterFaction = new string('x', ProtectedProgressionRepository.MaxRecordBytes);
        store.Json = JsonSerializer.Serialize(record);
        Assert.ThrowsAsync<InvalidOperationException>(() => grant.ApplyAsync("a", Grant));
        Assert.That(store.Record.State.PaymentReceipts, Is.Empty);
        Assert.That(store.Writes, Is.Zero);
    }

    [Test]
    public async Task SameOrderWithDifferentGrantRequiresReview()
    {
        var store = new Store();
        var grant = new PaymentCreditGrant(new ProtectedProgressionRepository(store));
        await grant.ApplyAsync("a", Grant);
        Assert.ThrowsAsync<InvalidOperationException>(() => grant.ApplyAsync("a", Grant with { TotalCredits = 660 }));
        Assert.That(store.Record.State.SignalCredits, Is.EqualTo(2715));
    }

    private sealed class Store : IProtectedProgressionStore
    {
        public string Json = JsonSerializer.Serialize(new ProtectedProgressionRecord { Provisioned = true });
        private string writeLock = "initial";
        public ProtectedProgressionRecord Record => JsonSerializer.Deserialize<ProtectedProgressionRecord>(Json)!;
        public Func<Task>? BeforeWrite;
        public bool LoseResponse;
        public int Writes;
        public Task<ProtectedProgressionRead?> ReadAsync(string playerId) => Task.FromResult<ProtectedProgressionRead?>(new(Json, writeLock));
        public async Task<bool> TryReplaceAsync(string playerId, string json, string readWriteLock)
        {
            Writes++;
            var hook = BeforeWrite;
            BeforeWrite = null;
            if (hook != null) await hook();
            if (readWriteLock != writeLock) return false;
            Json = json;
            writeLock = Guid.NewGuid().ToString("N");
            if (LoseResponse) throw new TimeoutException();
            return true;
        }
    }
}
