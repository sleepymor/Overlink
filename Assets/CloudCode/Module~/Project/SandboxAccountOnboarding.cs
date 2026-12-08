using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace OverlinkProgression;

// Automatic initialization for this test environment only. Existing protected
// progression is never replaced by a blank state or re-imported legacy edits.
public static class SandboxAccountOnboarding
{
    public static Task EnsureProgressionAsync(IExecutionContext context, IGameApiClient api, string playerId) =>
        new SandboxAccountProvisioner(new CloudSaveSandboxOnboardingStore(context, api))
            .EnsureProgressionAsync(context.ProjectId!, context.EnvironmentId!, playerId);

    public static Task<string> EnsureAsync(IExecutionContext context, IGameApiClient api, string playerId) =>
        new SandboxAccountProvisioner(new CloudSaveSandboxOnboardingStore(context, api))
            .EnsureAsync(context.ProjectId!, context.EnvironmentId!, playerId);
}

internal sealed class CloudSaveSandboxOnboardingStore : ISandboxProvisioningStore
{
    private readonly IExecutionContext context;
    private readonly IGameApiClient api;

    public CloudSaveSandboxOnboardingStore(IExecutionContext context, IGameApiClient api)
    {
        SandboxProvisioningPolicy.RequireEnvironment(context.ProjectId, context.EnvironmentId);
        if (string.IsNullOrWhiteSpace(context.ServiceToken)) throw new InvalidOperationException("Server context required.");
        this.context = context;
        this.api = api;
    }

    public async Task<ProvisioningItem?> ReadAsync(ProvisioningLocation location)
    {
        var keys = new List<string> { location.Key };
        try
        {
            var response = location.Access switch
            {
                ProvisioningAccess.DefaultPlayer => await api.CloudSaveData.GetItemsAsync(context,
                    context.ServiceToken!, context.ProjectId!, location.Entity, keys),
                ProvisioningAccess.ProtectedPlayer => await api.CloudSaveData.GetProtectedItemsAsync(context,
                    context.ServiceToken!, context.ProjectId!, location.Entity, keys),
                ProvisioningAccess.PrivateCustom => await api.CloudSaveData.GetPrivateCustomItemsAsync(context,
                    context.ServiceToken!, context.ProjectId!, location.Entity, keys),
                _ => throw new ArgumentOutOfRangeException()
            };
            var item = response.Data.Results.SingleOrDefault(x => x.Key == location.Key);
            return item == null ? null : new(item.Value?.ToString() ?? "", item.WriteLock);
        }
        catch (ApiException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound) { return null; }
    }

    public async Task WriteAsync(ProvisioningLocation location, string json, string? writeLock)
    {
        // Recheck absent items to avoid knowingly overwriting an existing record.
        // This is not an atomic create; the limitation is accepted for Sandbox.
        if (writeLock == null && await ReadAsync(location) != null)
            throw new ProgressionConflictException();
        var body = writeLock == null ? new SetItemBody(location.Key, json)
            : new SetItemBody(location.Key, json, writeLock);
        switch (location.Access)
        {
            case ProvisioningAccess.ProtectedPlayer:
                await api.CloudSaveData.SetProtectedItemAsync(context, context.ServiceToken!, context.ProjectId!, location.Entity, body);
                break;
            case ProvisioningAccess.PrivateCustom:
                await api.CloudSaveData.SetPrivateCustomItemAsync(context, context.ServiceToken!, context.ProjectId!, location.Entity, body);
                break;
            default: throw new InvalidOperationException("Onboarding never writes legacy player data.");
        }
    }
}
