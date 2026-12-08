using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class SandboxProvisioningTests
{
    [Test]
    public void BaselineClientRemainsSupportedWithoutAPaymentSceneVersionBump()
    {
        var module = new ProgressionModule(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<ProgressionModule>.Instance);
        var version = module.CheckClientVersion("2026.12.1");
        Assert.That(version.Supported, Is.True);
        Assert.That(version.MinimumVersion, Is.EqualTo("2026.12.1"));
    }

    [Test]
    public async Task PlayerWithoutPaymentSceneCanInitializeGrantStarterAndPlayWithoutPaymentStorage()
    {
        var store = new Store { DenyPaymentStorage = true };
        var onboarding = new SandboxAccountProvisioner(store);
        await onboarding.EnsureProgressionAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        var operations = new ProgressionOperations(new ProtectedProgressionRepository(store));
        await operations.GetState("a");
        await operations.GrantStarter("a", "fsti");
        var deck = await operations.GetOwnBattleDeck("a");
        deck.Name = "Still playable";
        await operations.SaveDeck("a", deck);
        await operations.PurchasePack("a", 1, "old-client-pack-1");
        await operations.OpenPack("a", 1, "old-client-open-1");
        await operations.ReportMatch("a", "old-client-match-1", "win", true);
        await onboarding.EnsureProgressionAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        Assert.That(store.Record.State.StarterGranted, Is.True);
        Assert.That(store.Record.State.Wins, Is.EqualTo(1));
        Assert.That(store.Record.State.Decks.Single().Name, Is.EqualTo("Still playable"));
        Assert.That(store.Items.Keys.All(x => x.Access != ProvisioningAccess.PrivateCustom), Is.True);
    }

    [Test]
    public async Task ExistingPlayerMigratesAutomaticallyWithoutPaymentSetupOrReimport()
    {
        var store = new Store { DenyPaymentStorage = true };
        var legacyLocation = new ProvisioningLocation(ProvisioningAccess.DefaultPlayer, "a", "overlink_progression_v1");
        store.Seed(legacyLocation, new PlayerState { StarterGranted = true, SignalCredits = 123, Wins = 7,
            Owned = new() { ["card_fsti_001"] = 2 } });
        var onboarding = new SandboxAccountProvisioner(store);
        await onboarding.EnsureProgressionAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        store.Seed(legacyLocation, new PlayerState { SignalCredits = 999999 });
        await onboarding.EnsureProgressionAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        Assert.That(store.Record.State.SignalCredits, Is.EqualTo(123));
        Assert.That(store.Record.State.Wins, Is.EqualTo(7));
        Assert.That(store.Record.State.Owned["card_fsti_001"], Is.EqualTo(2));
    }

    [Test]
    public async Task AnySandboxPlayerCanInitializePaymentsWithoutManualApproval()
    {
        var store = new Store();
        var onboarding = new SandboxAccountProvisioner(store);
        string route = await onboarding.EnsureAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        Assert.That(store.Record.Provisioned, Is.True);
        int writes = store.Writes;
        Assert.That(await onboarding.EnsureAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a"), Is.EqualTo(route));
        Assert.That(store.Writes, Is.EqualTo(writes));
        Assert.That(store.Items.ContainsKey(new(ProvisioningAccess.PrivateCustom,
            "overlink_orders_" + route, SandboxProvisioningPolicy.LedgerKey)), Is.True);
    }

    [Test]
    public async Task PaymentFailureDoesNotBlockExistingOrNewGameplay()
    {
        var store = new Store { DenyPaymentStorage = true };
        var onboarding = new SandboxAccountProvisioner(store);
        Assert.ThrowsAsync<InvalidOperationException>(() => onboarding.EnsureAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a"));
        await onboarding.EnsureProgressionAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        var operations = new ProgressionOperations(new ProtectedProgressionRepository(store));
        await operations.GrantStarter("a", "fpb");
        Assert.That((await operations.GetOwnBattleDeck("a")).Faction, Is.EqualTo("fpb"));
    }

    [Test]
    public void AutomaticOnboardingStillRejectsOtherEnvironmentsBeforeReadingStorage()
    {
        var store = new Store();
        var onboarding = new SandboxAccountProvisioner(store);
        Assert.ThrowsAsync<InvalidOperationException>(() => onboarding.EnsureAsync(
            SandboxProvisioningPolicy.ProjectId, "production", "a"));
        Assert.ThrowsAsync<InvalidOperationException>(() => onboarding.EnsureProgressionAsync(
            SandboxProvisioningPolicy.ProjectId, "production", "a"));
        Assert.That(store.Reads, Is.Zero);
    }

    [Test]
    public async Task AutomaticPaymentSetupPreservesAlreadyPlayingAccountAndPaidReceipts()
    {
        var store = new Store();
        var onboarding = new SandboxAccountProvisioner(store);
        await onboarding.EnsureProgressionAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        var operations = new ProgressionOperations(new ProtectedProgressionRepository(store));
        await operations.GrantStarter("a", "frti");
        var record = store.Record;
        record.State.SignalCredits = 2715;
        record.State.PaymentReceipts["existing-receipt"] = new();
        store.Seed(Store.Progression, record);
        string before = store.Items[Store.Progression].Json;
        await onboarding.EnsureAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        Assert.That(store.Items[Store.Progression].Json, Is.EqualTo(before));
        Assert.That((await operations.GetOwnBattleDeck("a")).Faction, Is.EqualTo("frti"));
    }

    [Test]
    public async Task AutomaticPaymentSetupDoesNotImposeFormerHundredBuyerWhitelist()
    {
        var store = new Store();
        var registry = new SandboxAccountRegistry();
        for (int i = 0; i < 100; i++)
        {
            string route = i.ToString("x12");
            registry.Accounts.Add(route, new() { PlayerId = "other-" + i, LedgerId = "overlink_orders_" + route });
        }
        var location = new ProvisioningLocation(ProvisioningAccess.PrivateCustom,
            SandboxProvisioningPolicy.RegistryId, SandboxProvisioningPolicy.RegistryKey);
        store.Seed(location, registry);
        await new SandboxAccountProvisioner(store).EnsureAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a");
        Assert.That(JsonSerializer.Deserialize<SandboxAccountRegistry>(store.Items[location].Json)!.Accounts.Count,
            Is.EqualTo(101));
    }

    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(false, false)]
    public void RequiresExclusiveMaintenance(bool drained, bool exclusive)
    {
        var store = new Store();
        Assert.ThrowsAsync<InvalidOperationException>(() => Provision(store, drained, exclusive));
        Assert.That(store.Items, Is.Empty);
    }

    [Test]
    public void ProductionEnvironmentDeniedBeforeStorageAccess()
    {
        var store = new Store();
        Assert.ThrowsAsync<InvalidOperationException>(() => new SandboxAccountProvisioner(store)
            .ProvisionAsync(SandboxProvisioningPolicy.ProjectId, "production", "a", true, true));
        Assert.That(store.Reads, Is.Zero);
    }

    [Test]
    public async Task MigrationPreservesLegacyFieldsButUsesExistingProtectedOwnership()
    {
        var store = new Store();
        var legacy = new PlayerState
        {
            StarterGranted = true, SignalCredits = 123, Fragments = 12, StandardPacks = 3, PurchasedPacks = 17,
            StarterFaction = "fsti", Owned = new() { ["card_fsti_001"] = 2 },
            Decks = new() { new DeckDto { Id = "draft", Name = "Draft", Faction = "fsti" } }, ActiveDeckId = "draft"
        };
        store.Seed(new(ProvisioningAccess.DefaultPlayer, "a", "overlink_progression_v1"), legacy);
        store.Seed(new(ProvisioningAccess.ProtectedPlayer, "a", CloudSaveProtectedProgressionStore.OwnershipKey),
            new Dictionary<string, int> { ["card_fsti_001"] = 3 });
        await Provision(store);
        var record = store.Record;
        Assert.That(record.Provisioned, Is.True);
        Assert.That(record.State.SignalCredits, Is.EqualTo(123));
        Assert.That(record.State.Fragments, Is.EqualTo(12));
        Assert.That(record.State.PurchasedPacks, Is.EqualTo(17));
        Assert.That(record.State.StandardPacks, Is.EqualTo(3));
        Assert.That(record.State.Owned["card_fsti_001"], Is.EqualTo(3));
        Assert.That(record.State.ActiveDeckId, Is.EqualTo("draft"));
        Assert.That(record.State.Decks[0].Name, Is.EqualTo("Draft"));
    }

    [Test]
    public async Task RepeatedProvisioningNeverReimportsLegacyOrResetsPaidState()
    {
        var store = new Store();
        string route = await Provision(store);
        var record = store.Record;
        record.State.SignalCredits += 315;
        store.Seed(Store.Progression, record);
        store.Seed(new(ProvisioningAccess.DefaultPlayer, "a", "overlink_progression_v1"), new PlayerState { SignalCredits = 999999 });
        string before = store.Items[Store.Progression].Json;
        int writes = store.Writes;
        Assert.That(await Provision(store), Is.EqualTo(route));
        Assert.That(store.Items[Store.Progression].Json, Is.EqualTo(before));
        Assert.That(store.Writes, Is.EqualTo(writes));
    }

    [Test]
    public async Task InterruptedProvisioningResumesSameLedgerWithoutResettingProgression()
    {
        var store = new Store { FailWriteNumber = 3 };
        Assert.ThrowsAsync<TimeoutException>(() => Provision(store));
        Assert.That(store.Record.Provisioned, Is.False);
        string original = store.Items[Store.Progression].Json;
        store.FailWriteNumber = -1;
        string route = await Provision(store);
        Assert.That(store.Record.Provisioned, Is.True);
        Assert.That(store.Record.State.SignalCredits, Is.EqualTo(JsonSerializer.Deserialize<ProtectedProgressionRecord>(original)!.State.SignalCredits));
        Assert.That(store.Items.ContainsKey(new(ProvisioningAccess.PrivateCustom, "overlink_orders_" + route, SandboxProvisioningPolicy.LedgerKey)), Is.True);
    }

    [Test]
    public void MissingVerificationLockDoesNotPublishReadyMarker()
    {
        var store = new Store { ReturnEmptyLock = true };
        Assert.ThrowsAsync<InvalidOperationException>(() => Provision(store));
        Assert.That(store.Record.Provisioned, Is.False);
    }

    private static Task<string> Provision(Store store, bool drained = true, bool exclusive = true) =>
        new SandboxAccountProvisioner(store).ProvisionAsync(SandboxProvisioningPolicy.ProjectId,
            SandboxProvisioningPolicy.EnvironmentId, "a", drained, exclusive);

    private sealed class Store : ISandboxProvisioningStore, IProtectedProgressionStore
    {
        public static readonly ProvisioningLocation Progression = new(ProvisioningAccess.ProtectedPlayer, "a", ProtectedProgressionRepository.StateKey);
        public readonly Dictionary<ProvisioningLocation, ProvisioningItem> Items = new();
        public int Writes;
        public int Reads;
        public int FailWriteNumber = -1;
        public bool ReturnEmptyLock;
        public bool DenyPaymentStorage;
        public ProtectedProgressionRecord Record => JsonSerializer.Deserialize<ProtectedProgressionRecord>(Items[Progression].Json)!;
        public void Seed(ProvisioningLocation location, object value) => Items[location] = new(JsonSerializer.Serialize(value), Guid.NewGuid().ToString("N"));
        public Task<ProvisioningItem?> ReadAsync(ProvisioningLocation location)
        {
            if (DenyPaymentStorage && location.Access == ProvisioningAccess.PrivateCustom)
                throw new InvalidOperationException("Payment storage unavailable.");
            Reads++;
            Items.TryGetValue(location, out var value);
            return Task.FromResult(value == null ? null : ReturnEmptyLock ? value with { WriteLock = "" } : value);
        }
        public Task WriteAsync(ProvisioningLocation location, string json, string? writeLock)
        {
            if (++Writes == FailWriteNumber) throw new TimeoutException();
            if (Items.TryGetValue(location, out var old) && old.WriteLock != writeLock)
                throw new InvalidOperationException("Unchecked/stale overwrite.");
            Items[location] = new(json, Guid.NewGuid().ToString("N"));
            return Task.CompletedTask;
        }

        async Task<ProtectedProgressionRead?> IProtectedProgressionStore.ReadAsync(string playerId)
        {
            var item = await ReadAsync(new(ProvisioningAccess.ProtectedPlayer, playerId, ProtectedProgressionRepository.StateKey));
            return item == null ? null : new(item.Json, item.WriteLock);
        }

        async Task<bool> IProtectedProgressionStore.TryReplaceAsync(string playerId, string json, string readWriteLock)
        {
            var location = new ProvisioningLocation(ProvisioningAccess.ProtectedPlayer, playerId, ProtectedProgressionRepository.StateKey);
            if (!Items.TryGetValue(location, out var current) || current.WriteLock != readWriteLock) return false;
            await WriteAsync(location, json, readWriteLock);
            return true;
        }
    }
}
