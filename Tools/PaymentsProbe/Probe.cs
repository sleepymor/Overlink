using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace OverlinkPaymentsProbe;

public sealed class ModuleConfig : ICloudCodeSetup
{
    public void Setup(ICloudCodeConfig config) =>
        config.Dependencies.AddSingleton<IGameApiClient>(GameApiClient.Create());
}

// Deploy separately, only for task 5.2. Does not access progression or payments.
public sealed class Probe
{
    [CloudCodeFunction("ProbeProtectedWriteLock")]
    public async Task<ProbeResult> ProbeProtectedWriteLock(IExecutionContext context, IGameApiClient api)
    {
        if (context.ProjectId != "467bcece-28d8-4091-9b3c-8138c7a02dca"
            || context.EnvironmentId != "ff807509-790a-4ab0-90aa-0b2a9aac70dc"
            || string.IsNullOrWhiteSpace(context.PlayerId) || string.IsNullOrWhiteSpace(context.ServiceToken))
            throw new InvalidOperationException("Probe requires an authenticated Overlink testing account.");

        // A unique diagnostic key, never an authoritative key. The sole unchecked
        // initialization here is NOT evidence of conditional creation support.
        string key = "payment_probe_" + Guid.NewGuid().ToString("N");
        var cloud = api.CloudSaveData;
        await cloud.SetProtectedItemAsync(context, context.ServiceToken!, context.ProjectId!, context.PlayerId!,
            new SetItemBody(key, "initial"));
        var loaded = await cloud.GetProtectedItemsAsync(context, context.ServiceToken!, context.ProjectId!,
            context.PlayerId!, new List<string> { key });
        var item = loaded.Data.Results.Single(x => x.Key == key);
        if (string.IsNullOrWhiteSpace(item.WriteLock)) throw new InvalidOperationException("No read lock returned.");
        string readLock = item.WriteLock;
        await cloud.SetProtectedItemAsync(context, context.ServiceToken!, context.ProjectId!, context.PlayerId!,
            new SetItemBody(key, "committed", readLock));
        bool rejected = false;
        try
        {
            await cloud.SetProtectedItemAsync(context, context.ServiceToken!, context.ProjectId!, context.PlayerId!,
                new SetItemBody(key, "stale", readLock));
        }
        catch (ApiException ex) when (ex.Response.StatusCode == HttpStatusCode.Conflict)
        {
            rejected = true;
        }
        var final = await cloud.GetProtectedItemsAsync(context, context.ServiceToken!, context.ProjectId!,
            context.PlayerId!, new List<string> { key });
        return new ProbeResult
        {
            DiagnosticKey = key,
            StaleWriteRejected = rejected,
            CommittedValuePreserved = final.Data.Results.Single(x => x.Key == key).Value?.ToString() == "committed"
        };
    }
}

public sealed class ProbeResult
{
    public string DiagnosticKey { get; set; } = "";
    public bool StaleWriteRejected { get; set; }
    public bool CommittedValuePreserved { get; set; }
}
