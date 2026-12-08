using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading;

namespace OverlinkProgression;

public static class SandboxProvisioningPolicy
{
    public const string ProjectId = "467bcece-28d8-4091-9b3c-8138c7a02dca";
    public const string EnvironmentId = "ff807509-790a-4ab0-90aa-0b2a9aac70dc";
    public const string RegistryId = "overlink_sandbox_payment_accounts_v1";
    public const string RegistryKey = "accounts";
    public const string LedgerKey = "orders";
    public const int MaxAccounts = int.MaxValue;

    public static void RequireEnvironment(string? projectId, string? environmentId)
    {
        if (projectId != ProjectId || environmentId != EnvironmentId)
            throw new InvalidOperationException("Protected progression requires the approved Sandbox environment.");
    }
}

public sealed class SandboxAccountRegistry
{
    public int StorageVersion { get; set; } = 1;
    public Dictionary<string, SandboxAccountRoute> Accounts { get; set; } = new();
}

public sealed class SandboxAccountRoute
{
    public string PlayerId { get; set; } = "";
    public string LedgerId { get; set; } = "";
}

public sealed class SandboxOrderLedger
{
    public int StorageVersion { get; set; } = 1;
    public string PlayerId { get; set; } = "";
    public string RoutingId { get; set; } = "";
    // Typed payment operations will validate every order before use. Keeping JSON
    // here lets the maintenance tool preserve unknown/newer order fields verbatim.
    public Dictionary<string, JsonElement> Orders { get; set; } = new();
}

public enum ProvisioningAccess { DefaultPlayer, ProtectedPlayer, PrivateCustom }
public sealed record ProvisioningLocation(ProvisioningAccess Access, string Entity, string Key);
public sealed record ProvisioningItem(string Json, string WriteLock);

// Server-side storage only. Sandbox onboarding and the optional migration tool
// share this adapter; callers never supply a target player through a public API.
public interface ISandboxProvisioningStore
{
    Task<ProvisioningItem?> ReadAsync(ProvisioningLocation location);
    Task WriteAsync(ProvisioningLocation location, string json, string? writeLock);
}

public sealed class SandboxAccountProvisioner
{
    private readonly ISandboxProvisioningStore store;
    // Sandbox convenience, NOT a distributed create-if-absent guarantee. Cloud
    // Save has no conditional initial create. Do not promote this to production.
    private static readonly SemaphoreSlim InitializationGate = new(1, 1);

    public SandboxAccountProvisioner(ISandboxProvisioningStore store) => this.store = store;

    public async Task<string> ProvisionAsync(string projectId, string environmentId, string playerId,
        bool writersDisabledAndDrained, bool exclusiveOperator)
    {
        SandboxProvisioningPolicy.RequireEnvironment(projectId, environmentId);
        if (!writersDisabledAndDrained || !exclusiveOperator)
            throw new InvalidOperationException("Provisioning requires disabled/drained writers and a single operator.");
        return await InitializeAsync(playerId);
    }

    public async Task<string> EnsureAsync(string projectId, string environmentId, string playerId)
    {
        SandboxProvisioningPolicy.RequireEnvironment(projectId, environmentId);
        if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Authenticated player is required.");
        await InitializationGate.WaitAsync();
        try { return await InitializeAsync(playerId); }
        finally { InitializationGate.Release(); }
    }

    public async Task EnsureProgressionAsync(string projectId, string environmentId, string playerId)
    {
        SandboxProvisioningPolicy.RequireEnvironment(projectId, environmentId);
        if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Authenticated player is required.");
        var location = new ProvisioningLocation(ProvisioningAccess.ProtectedPlayer,
            playerId, ProtectedProgressionRepository.StateKey);
        var current = await store.ReadAsync(location);
        if (current != null && JsonSerializer.Deserialize<ProtectedProgressionRecord>(current.Json)?.Provisioned == true)
            return;
        await InitializationGate.WaitAsync();
        try { await InitializeProgressionAsync(playerId); }
        finally { InitializationGate.Release(); }
    }

    private async Task<string> InitializeAsync(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Authenticated player is required.");

        var registryLocation = new ProvisioningLocation(ProvisioningAccess.PrivateCustom,
            SandboxProvisioningPolicy.RegistryId, SandboxProvisioningPolicy.RegistryKey);
        var registryItem = await store.ReadAsync(registryLocation);
        var registry = registryItem == null ? new SandboxAccountRegistry()
            : JsonSerializer.Deserialize<SandboxAccountRegistry>(registryItem.Json)
                ?? throw new InvalidOperationException("Registry is empty.");
        if (registry.StorageVersion != 1 || registry.Accounts == null)
            throw new InvalidOperationException("Registry is invalid or incompatible.");
        string? routeId = null;
        foreach (var entry in registry.Accounts)
            if (entry.Value.PlayerId == playerId) routeId = entry.Key;
        if (routeId == null)
        {
            routeId = Guid.NewGuid().ToString("N")[..12];
            if (registry.Accounts.ContainsKey(routeId)) throw new InvalidOperationException("Routing collision; retry provisioning.");
            registry.Accounts.Add(routeId, new SandboxAccountRoute
            {
                PlayerId = playerId,
                LedgerId = "overlink_orders_" + routeId
            });
            // Persist routing BEFORE dependent records, so interrupted provisioning
            // resumes the same ledger. This does not enable runtime access.
            await store.WriteAsync(registryLocation, JsonSerializer.Serialize(registry), registryItem?.WriteLock);
        }
        var route = registry.Accounts[routeId];
        if (route.LedgerId != "overlink_orders_" + routeId)
            throw new InvalidOperationException("Invalid registry ledger binding.");

        // Gameplay initializes independently and never reads this registry/ledger.
        await InitializeProgressionAsync(playerId);
        var ledgerLocation = new ProvisioningLocation(ProvisioningAccess.PrivateCustom,
            route.LedgerId, SandboxProvisioningPolicy.LedgerKey);
        if (await store.ReadAsync(ledgerLocation) == null)
            await store.WriteAsync(ledgerLocation, JsonSerializer.Serialize(new SandboxOrderLedger
                { PlayerId = playerId, RoutingId = routeId }), null);
        var ledgerItem = await store.ReadAsync(ledgerLocation);
        var ledger = ledgerItem == null ? null : JsonSerializer.Deserialize<SandboxOrderLedger>(ledgerItem.Json);
        if (ledger == null || string.IsNullOrWhiteSpace(ledgerItem!.WriteLock)
            || ledger.PlayerId != playerId || ledger.RoutingId != routeId || ledger.StorageVersion != 1)
            throw new InvalidOperationException("Ledger binding verification failed.");
        return routeId;
    }

    private async Task InitializeProgressionAsync(string playerId)
    {
        var progressionLocation = new ProvisioningLocation(ProvisioningAccess.ProtectedPlayer,
            playerId, ProtectedProgressionRepository.StateKey);
        var existing = await store.ReadAsync(progressionLocation);
        ProtectedProgressionRecord record;
        if (existing == null)
        {
            var legacy = await store.ReadAsync(new ProvisioningLocation(ProvisioningAccess.DefaultPlayer,
                playerId, "overlink_progression_v1"));
            var state = legacy == null ? new PlayerState() : JsonSerializer.Deserialize<PlayerState>(legacy.Json)
                ?? throw new InvalidOperationException("Legacy progression is empty.");
            var ownership = await store.ReadAsync(new ProvisioningLocation(ProvisioningAccess.ProtectedPlayer,
                playerId, CloudSaveProtectedProgressionStore.OwnershipKey));
            if (ownership != null)
                state.Owned = JsonSerializer.Deserialize<Dictionary<string, int>>(ownership.Json)
                    ?? throw new InvalidOperationException("Legacy protected ownership is empty.");
            var deck = await store.ReadAsync(new ProvisioningLocation(ProvisioningAccess.ProtectedPlayer,
                playerId, CloudSaveProtectedProgressionStore.BattleDeckKey));
            if (deck != null) state.BattleDeckSnapshot = JsonSerializer.Deserialize<DeckDto>(deck.Json);
            ProgressionOperations.NormalizeState(state);
            record = new ProtectedProgressionRecord { State = state };
            await store.WriteAsync(progressionLocation, JsonSerializer.Serialize(record), null);
        }
        else
        {
            record = JsonSerializer.Deserialize<ProtectedProgressionRecord>(existing.Json)
                ?? throw new InvalidOperationException("Protected progression is empty.");
            if (record.StorageVersion != 1 || record.State == null || record.Revision < 0)
                throw new InvalidOperationException("Protected progression is invalid.");
        }

        var required = new Dictionary<ProvisioningLocation, string>
        {
            [new(ProvisioningAccess.ProtectedPlayer, playerId, CloudSaveProtectedProgressionStore.OwnershipKey)] =
                JsonSerializer.Serialize(record.State.Owned),
            [new(ProvisioningAccess.ProtectedPlayer, playerId, CloudSaveProtectedProgressionStore.BattleDeckKey)] =
                JsonSerializer.Serialize(record.State.BattleDeckSnapshot),
            [new(ProvisioningAccess.ProtectedPlayer, playerId, CloudSaveProtectedProgressionStore.ProjectionRevisionKey)] =
                JsonSerializer.Serialize(record.Revision)
        };
        foreach (var entry in required)
            if (await store.ReadAsync(entry.Key) == null) await store.WriteAsync(entry.Key, entry.Value, null);
        required[progressionLocation] = "";
        foreach (var entry in required)
        {
            var verified = await store.ReadAsync(entry.Key);
            if (verified == null || string.IsNullOrWhiteSpace(verified.WriteLock))
                throw new InvalidOperationException("Account initialization verification failed.");
        }
        if (!record.Provisioned)
        {
            var current = await store.ReadAsync(progressionLocation);
            record.Provisioned = true;
            await store.WriteAsync(progressionLocation, JsonSerializer.Serialize(record), current!.WriteLock);
            var ready = await store.ReadAsync(progressionLocation);
            if (ready == null || string.IsNullOrWhiteSpace(ready.WriteLock)
                || JsonSerializer.Deserialize<ProtectedProgressionRecord>(ready.Json)?.Provisioned != true)
                throw new InvalidOperationException("Account initialization verification failed.");
        }
    }
}
