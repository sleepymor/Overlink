using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace OverlinkProgression;

// The envelope is server storage, not a new client DTO. Sandbox onboarding creates
// it before entry; mutations in this repository still require read-time locks.
public sealed class ProtectedProgressionRecord
{
    public int StorageVersion { get; set; } = 1;
    public long Revision { get; set; }
    public bool Provisioned { get; set; }
    public PlayerState State { get; set; } = new();
}

public sealed record ProtectedProgressionRead(string Json, string WriteLock);

public interface IProtectedProgressionStore
{
    Task<ProtectedProgressionRead?> ReadAsync(string playerId);

    // false means a write-lock conflict ONLY. Timeouts, permissions and quota failures
    // must propagate: their commit outcome is not necessarily known.
    Task<bool> TryReplaceAsync(string playerId, string json, string readWriteLock);
}

public sealed class ProvisioningRequiredException : InvalidOperationException
{
    public ProvisioningRequiredException() : base("Sandbox account provisioning is required.") { }
}

public sealed class ProgressionConflictException : InvalidOperationException
{
    public ProgressionConflictException() : base("Progression changed concurrently. Please retry the operation.") { }
}

public sealed class ProtectedProgressionRepository
{
    public const string StateKey = "overlink_progression_protected_v1";
    public const int DefaultMaxAttempts = 5;
    // Leave headroom for projections and other protected keys in the 5 MB access class.
    public const int MaxRecordBytes = 2 * 1024 * 1024;
    private readonly IProtectedProgressionStore store;
    private readonly int maxAttempts;
    private readonly Func<string, Task>? afterCommit;

    public ProtectedProgressionRepository(IProtectedProgressionStore store, int maxAttempts = DefaultMaxAttempts,
        Func<string, Task>? afterCommit = null)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
        if (maxAttempts < 1 || maxAttempts > 10) throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        this.maxAttempts = maxAttempts;
        this.afterCommit = afterCommit;
    }

    public async Task<ProtectedProgressionRecord> ReadAsync(string playerId)
    {
        var loaded = await ReadLockedAsync(playerId);
        return loaded.Record;
    }

    // The callback can run more than once. It must have no external side effects;
    // capture random rolls/time once per logical operation before entering this loop.
    // Only the final successful attempt's result is returned to the caller.
    public async Task<TResult> MutateAsync<TResult>(string playerId,
        Func<PlayerState, TResult> mutation)
    {
        if (mutation == null) throw new ArgumentNullException(nameof(mutation));
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            var loaded = await ReadLockedAsync(playerId);
            TResult result = mutation(loaded.Record.State);
            loaded.Record.Revision = checked(loaded.Record.Revision + 1);
            string json = JsonSerializer.Serialize(loaded.Record);
            if (System.Text.Encoding.UTF8.GetByteCount(json) > MaxRecordBytes)
                throw new InvalidOperationException("Protected progression storage budget exceeded; operator review required.");
            if (await store.TryReplaceAsync(playerId, json, loaded.WriteLock))
            {
                if (afterCommit != null) await afterCommit(playerId);
                return result;
            }
        }
        throw new ProgressionConflictException();
    }

    private async Task<(ProtectedProgressionRecord Record, string WriteLock)> ReadLockedAsync(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player is required.", nameof(playerId));
        ProtectedProgressionRead? loaded = await store.ReadAsync(playerId);
        if (loaded == null || string.IsNullOrWhiteSpace(loaded.WriteLock))
            throw new ProvisioningRequiredException();
        // Invalid JSON/version is corrupt or incompatible storage, not an empty account.
        using var document = JsonDocument.Parse(loaded.Json);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("StorageVersion", out _)
            || !document.RootElement.TryGetProperty("Revision", out _)
            || !document.RootElement.TryGetProperty("State", out var state)
            || state.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Protected progression envelope is incomplete.");
        var record = JsonSerializer.Deserialize<ProtectedProgressionRecord>(loaded.Json);
        if (record == null || record.StorageVersion != 1 || record.Revision < 0 || record.State == null)
            throw new InvalidOperationException("Protected progression is invalid or incompatible.");
        if (!record.Provisioned) throw new ProvisioningRequiredException();
        return (record, loaded.WriteLock);
    }
}

public sealed record ProgressionProjectionSnapshot(ProtectedProgressionRecord Record,
    IReadOnlyDictionary<string, string> ReadLocks, string AuthoritativeJson);

public interface IProgressionProjectionStore
{
    Task<ProgressionProjectionSnapshot> ReadProjectionAsync(string playerId);
    Task<bool> TryProjectAsync(string playerId, ProgressionProjectionSnapshot snapshot);
}

public sealed class ProgressionProjectionRepair
{
    private readonly IProgressionProjectionStore store;
    public ProgressionProjectionRepair(IProgressionProjectionStore store) => this.store = store;

    public async Task RepairAsync(string playerId)
    {
        for (int attempt = 0; attempt < ProtectedProgressionRepository.DefaultMaxAttempts; attempt++)
        {
            // Fetch current authority AND projection locks anew after every conflict.
            var snapshot = await store.ReadProjectionAsync(playerId);
            if (!snapshot.Record.Provisioned) throw new ProvisioningRequiredException();
            if (snapshot.Record.StorageVersion != 1 || snapshot.Record.Revision < 0 || snapshot.Record.State == null)
                throw new InvalidOperationException("Invalid projection source.");
            if (await store.TryProjectAsync(playerId, snapshot)) return;
        }
        throw new ProgressionConflictException();
    }
}

public sealed class CloudSaveProtectedProgressionStore : IProtectedProgressionStore, IProgressionProjectionStore
{
    public const string OwnershipKey = "overlink_owned_v1";
    public const string BattleDeckKey = "overlink_battle_deck_v1";
    public const string ProjectionRevisionKey = "overlink_projection_revision_v1";
    private readonly IExecutionContext context;
    private readonly IGameApiClient api;

    public CloudSaveProtectedProgressionStore(IExecutionContext context, IGameApiClient api)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        SandboxProvisioningPolicy.RequireEnvironment(context.ProjectId, context.EnvironmentId);
        if (string.IsNullOrWhiteSpace(context.ServiceToken) || string.IsNullOrWhiteSpace(context.ProjectId))
            throw new InvalidOperationException("Server context is required for protected progression.");
    }

    public async Task<ProtectedProgressionRead?> ReadAsync(string playerId)
    {
        var response = await api.CloudSaveData.GetProtectedItemsAsync(context, context.ServiceToken!,
            context.ProjectId!, playerId, new List<string> { ProtectedProgressionRepository.StateKey });
        var item = response.Data.Results.SingleOrDefault(x => x.Key == ProtectedProgressionRepository.StateKey);
        return item == null ? null : new ProtectedProgressionRead(item.Value?.ToString() ?? "", item.WriteLock);
    }

    public async Task<bool> TryReplaceAsync(string playerId, string json, string readWriteLock)
    {
        if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player is required.", nameof(playerId));
        if (string.IsNullOrWhiteSpace(readWriteLock)) throw new ProvisioningRequiredException();
        try
        {
            await api.CloudSaveData.SetProtectedItemAsync(context, context.ServiceToken!, context.ProjectId!,
                playerId, new SetItemBody(ProtectedProgressionRepository.StateKey, json, readWriteLock));
            return true;
        }
        catch (ApiException ex) when (ex.Response.StatusCode == HttpStatusCode.Conflict)
        {
            return false;
        }
    }

    // Repair using the CURRENT authoritative revision, not the state an earlier
    // request happened to commit. The envelope lock guards this entire atomic batch.
    public async Task RepairProjectionsAsync(string playerId)
    {
        await new ProgressionProjectionRepair(this).RepairAsync(playerId);
    }

    public async Task<ProgressionProjectionSnapshot> ReadProjectionAsync(string playerId)
    {
        var response = await api.CloudSaveData.GetProtectedItemsAsync(context, context.ServiceToken!,
            context.ProjectId!, playerId, new List<string>
            {
                    ProtectedProgressionRepository.StateKey, OwnershipKey, BattleDeckKey, ProjectionRevisionKey
            });
        var items = response.Data.Results.ToDictionary(x => x.Key);
        string[] required = { ProtectedProgressionRepository.StateKey, OwnershipKey, BattleDeckKey, ProjectionRevisionKey };
        if (required.Any(key => !items.ContainsKey(key) || string.IsNullOrWhiteSpace(items[key].WriteLock)))
            throw new ProvisioningRequiredException();
        string json = items[ProtectedProgressionRepository.StateKey].Value?.ToString() ?? "";
        var record = JsonSerializer.Deserialize<ProtectedProgressionRecord>(json)
            ?? throw new InvalidOperationException("Protected progression is empty.");
        return new(record, items.ToDictionary(x => x.Key, x => x.Value.WriteLock), json);
    }

    public async Task<bool> TryProjectAsync(string playerId, ProgressionProjectionSnapshot snapshot)
    {
        var record = snapshot.Record;
        var locks = snapshot.ReadLocks;
        if (locks.Values.Any(string.IsNullOrWhiteSpace)) throw new ProvisioningRequiredException();
        var body = new SetItemBatchBody(new List<SetItemBody>
            {
                new(ProtectedProgressionRepository.StateKey, snapshot.AuthoritativeJson, locks[ProtectedProgressionRepository.StateKey]),
                new(OwnershipKey, JsonSerializer.Serialize(record.State.Owned), locks[OwnershipKey]),
                new(BattleDeckKey, JsonSerializer.Serialize(string.IsNullOrWhiteSpace(record.State.BattleDeckId)
                    ? null : record.State.BattleDeckSnapshot), locks[BattleDeckKey]),
                new(ProjectionRevisionKey, record.Revision, locks[ProjectionRevisionKey])
            });
        try
        {
            await api.CloudSaveData.SetProtectedItemBatchAsync(context, context.ServiceToken!, context.ProjectId!, playerId, body);
            return true;
        }
        catch (ApiException ex) when (ex.Response.StatusCode == HttpStatusCode.Conflict) { return false; }
    }
}
