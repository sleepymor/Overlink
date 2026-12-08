using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class ProgressionOperationsTests
{
    [Test]
    public async Task PackDebitRacingCreditMutationPreservesBothAndDeduplicatesPurchase()
    {
        var (store, repository, operations) = Create();
        store.BeforeWrite = (_, _) => repository.MutateAsync("a", state => state.SignalCredits += 315);
        await operations.PurchasePack("a", 1, "purchase-1");
        await operations.PurchasePack("a", 1, "purchase-1");
        PlayerState state = store.State("a");
        Assert.That(state.SignalCredits, Is.EqualTo(2615));
        Assert.That(state.StandardPacks, Is.EqualTo(1));
        Assert.That(state.PurchasedPacks, Is.EqualTo(1));
        Assert.That(state.PurchaseReceipts.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task TwoStalePackPurchasesDoNotRestoreSpentCredits()
    {
        var (store, _, operations) = Create();
        store.BeforeWrite = (_, _) => operations.PurchasePack("a", 1, "purchase-2");
        await operations.PurchasePack("a", 1, "purchase-1");
        Assert.That(store.State("a").SignalCredits, Is.EqualTo(2200));
        Assert.That(store.State("a").StandardPacks, Is.EqualTo(2));
        Assert.That(store.State("a").PurchaseReceipts.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task StaleDeckSaveCannotOverwriteCreditMutation()
    {
        var (store, repository, operations) = Create();
        await operations.GrantStarter("a", "fsti");
        var deck = store.State("a").Decks.Single();
        deck.Name = "Renamed";
        store.BeforeWrite = (_, _) => repository.MutateAsync("a", state => state.SignalCredits += 315);
        await operations.SaveDeck("a", deck);
        Assert.That(store.State("a").SignalCredits, Is.EqualTo(2715));
        Assert.That(store.State("a").Decks.Single().Name, Is.EqualTo("Renamed"));
    }

    [Test]
    public async Task StarterConflictUsesSameRollAndGrantOnce()
    {
        var (store, repository, operations) = Create();
        Dictionary<string, int>? firstRoll = null;
        store.BeforeWrite = (_, json) =>
        {
            firstRoll = JsonSerializer.Deserialize<ProtectedProgressionRecord>(json)!.State.Owned;
            return repository.MutateAsync("a", state => ++state.Wins);
        };
        await operations.GrantStarter("a", "fsti");
        Assert.That(store.State("a").Owned, Is.EquivalentTo(firstRoll));
        Assert.That(store.State("a").Wins, Is.EqualTo(1));
        var owned = store.State("a").Owned;
        await operations.GrantStarter("a", "frti");
        Assert.That(store.State("a").Owned, Is.EquivalentTo(owned));
        Assert.That(store.State("a").Decks.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task BackfillConflictDoesNotReplaceNewCredits()
    {
        var (store, repository, operations) = Create();
        await repository.MutateAsync("a", state => { state.StarterGranted = true; return state.SignalCredits = 0; });
        store.BeforeWrite = (_, _) => repository.MutateAsync("a", state => state.SignalCredits += 315);
        await operations.GetState("a");
        Assert.That(store.State("a").SignalCredits, Is.EqualTo(315));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task PackOpeningConflictKeepsRollAndRecomputesDuplicateFragments(bool loyalty)
    {
        var (store, repository, operations) = Create();
        await repository.MutateAsync("a", state => { state.StandardPacks = 1; return state.LoyaltyPacks = 1; });
        string[]? rolled = null;
        store.BeforeWrite = (_, json) =>
        {
            var attempt = JsonSerializer.Deserialize<ProtectedProgressionRecord>(json)!.State;
            rolled = (loyalty ? attempt.LastLoyaltyPack : attempt.LastPack).Select(x => x.Id).ToArray();
            return repository.MutateAsync("a", state =>
            {
                foreach (string id in rolled) state.Owned[id] = 1;
                return state.SignalCredits += 315;
            });
        };
        CloudStateResponse result = loyalty
            ? await operations.OpenLoyaltyPack("a", "opening-1")
            : await operations.OpenPack("a", 1, "opening-1");
        Assert.That((loyalty ? result.LoyaltyPack : result.Pack).Select(x => x.Id), Is.EqualTo(rolled));
        Assert.That(result.FragmentsAwarded, Is.GreaterThanOrEqualTo(25));
        Assert.That(store.State("a").SignalCredits, Is.EqualTo(2715));
        if (loyalty) await operations.OpenLoyaltyPack("a", "opening-1");
        else await operations.OpenPack("a", 1, "opening-1");
        Assert.That(store.State("a").Owned.Values.Sum(), Is.EqualTo(rolled!.Distinct().Count() + 5));
        Assert.That(store.State("a").PackOpenReceipts.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task AiResultConflictPreservesCreditsAndAwardsOnce()
    {
        var (store, repository, operations) = Create();
        store.BeforeWrite = (_, _) => repository.MutateAsync("a", state => state.SignalCredits += 315);
        await operations.ReportMatch("a", "match-1", "win", true);
        await operations.ReportMatch("a", "match-1", "win", true);
        Assert.That(store.State("a").Xp, Is.EqualTo(30));
        Assert.That(store.State("a").Wins, Is.EqualTo(1));
        Assert.That(store.State("a").SignalCredits, Is.EqualTo(2715));
        Assert.That(store.State("a").MatchHistory.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task PvpRequiresReciprocalAgreementAndDoesNotDuplicate()
    {
        var (store, repository, operations) = Create();
        store.Seed("b");
        await operations.ReportMatch("a", "match-1", "win", false, "b");
        Assert.That(store.State("a").Xp, Is.Zero);
        Assert.That(store.State("b").Xp, Is.Zero);
        store.BeforeWrite = (_, _) => repository.MutateAsync("a", state => state.SignalCredits += 315);
        await operations.ReportMatch("b", "match-1", "loss", false, "a");
        await operations.ReportMatch("a", "match-1", "win", false, "b");
        Assert.That(store.State("a").Xp, Is.EqualTo(30));
        Assert.That(store.State("b").Xp, Is.EqualTo(10));
        Assert.That(store.State("a").SignalCredits, Is.EqualTo(2715));
        Assert.That(store.State("a").MatchHistory.Count, Is.EqualTo(1));
        Assert.That(store.State("b").MatchHistory.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task InterruptedPvpPairCanRepairFromCommittedReciprocalProof()
    {
        var (store, _, operations) = Create();
        store.Seed("b");
        await operations.ReportMatch("a", "match-1", "win", false, "b");
        // b's claim commits, then a's award commits, then b's award loses its response.
        store.BeforeWrite = (_, _) =>
        {
            store.BeforeWrite = (_, _) =>
            {
                store.BeforeWrite = (_, _) => throw new TimeoutException();
                return Task.CompletedTask;
            };
            return Task.CompletedTask;
        };
        Assert.ThrowsAsync<TimeoutException>(() => operations.ReportMatch("b", "match-1", "loss", false, "a"));
        Assert.That(store.State("a").Wins, Is.EqualTo(1));
        Assert.That(store.State("b").Losses, Is.Zero);
        await operations.ReportMatch("b", "match-1", "loss", false, "a");
        Assert.That(store.State("a").Wins, Is.EqualTo(1));
        Assert.That(store.State("b").Losses, Is.EqualTo(1));
    }

    private static (MultiStore, ProtectedProgressionRepository, ProgressionOperations) Create()
    {
        var store = new MultiStore();
        store.Seed("a");
        var repository = new ProtectedProgressionRepository(store);
        return (store, repository, new ProgressionOperations(repository));
    }

    private sealed class MultiStore : IProtectedProgressionStore
    {
        private readonly Dictionary<string, ProtectedProgressionRead> records = new();
        public Func<string, string, Task>? BeforeWrite;
        public void Seed(string player) => records.Add(player,
            new ProtectedProgressionRead(JsonSerializer.Serialize(new ProtectedProgressionRecord { Provisioned = true }), Guid.NewGuid().ToString("N")));
        public PlayerState State(string player) => JsonSerializer.Deserialize<ProtectedProgressionRecord>(records[player].Json)!.State;
        public Task<ProtectedProgressionRead?> ReadAsync(string playerId) =>
            Task.FromResult(records.TryGetValue(playerId, out var value) ? value : null);
        public async Task<bool> TryReplaceAsync(string playerId, string json, string readWriteLock)
        {
            var hook = BeforeWrite;
            BeforeWrite = null;
            if (hook != null) await hook(playerId, json);
            if (records[playerId].WriteLock != readWriteLock) return false;
            records[playerId] = new ProtectedProgressionRead(json, Guid.NewGuid().ToString("N"));
            return true;
        }
    }
}
