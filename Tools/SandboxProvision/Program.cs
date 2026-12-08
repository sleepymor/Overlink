using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using OverlinkProgression;

// No credentials in arguments/logs. Use a short-lived scoped operator bearer token
// in UGS_PROVISION_BEARER and an approved private backup directory outside the repo.
if (args.Length != 5 || args[3] != "--writers-disabled-and-drained" || args[4] != "--exclusive-operator")
    throw new ArgumentException("Usage: SandboxProvision <approved-player-id> <private-backup-directory> <environment-id> --writers-disabled-and-drained --exclusive-operator");
SandboxProvisioningPolicy.RequireEnvironment(SandboxProvisioningPolicy.ProjectId, args[2]);
string token = Environment.GetEnvironmentVariable("UGS_PROVISION_BEARER")
    ?? throw new InvalidOperationException("UGS_PROVISION_BEARER is required in the process environment.");
string backup = Path.GetFullPath(args[1]);
if (!Directory.Exists(backup)) throw new InvalidOperationException("Create a private backup directory before provisioning.");
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
http.DefaultRequestHeaders.Add("UnityEnvironment", args[2]);
var store = new OperatorStore(http, backup);
await new SandboxAccountProvisioner(store).ProvisionAsync(SandboxProvisioningPolicy.ProjectId, args[2], args[0], true, true);
Console.WriteLine("Provisioning verified. Keep checkout disabled until the deployment acceptance checks pass.");

internal sealed class OperatorStore : ISandboxProvisioningStore
{
    private readonly HttpClient http;
    private readonly string backup;
    public OperatorStore(HttpClient http, string backup) { this.http = http; this.backup = backup; }

    private static string Url(ProvisioningLocation location)
    {
        string entity = Uri.EscapeDataString(location.Entity);
        string path = location.Access switch
        {
            ProvisioningAccess.DefaultPlayer => $"players/{entity}/items",
            ProvisioningAccess.ProtectedPlayer => $"players/{entity}/protected/items",
            ProvisioningAccess.PrivateCustom => $"custom/{entity}/private/items",
            _ => throw new ArgumentOutOfRangeException()
        };
        return $"https://cloud-save.services.api.unity.com/v1/data/projects/{SandboxProvisioningPolicy.ProjectId}/{path}";
    }

    public async Task<ProvisioningItem?> ReadAsync(ProvisioningLocation location)
    {
        using var response = await http.GetAsync(Url(location) + "?keys=" + Uri.EscapeDataString(location.Key));
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Provisioning read failed: HTTP " + (int)response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        foreach (var item in document.RootElement.GetProperty("results").EnumerateArray())
        {
            if (item.GetProperty("key").GetString() != location.Key) continue;
            var value = item.GetProperty("value");
            var loaded = new ProvisioningItem(value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText(),
                item.GetProperty("writeLock").GetString() ?? "");
            using (var stream = new FileStream(Path.Combine(backup, $"{Guid.NewGuid():N}.json"), FileMode.CreateNew, FileAccess.Write))
                await JsonSerializer.SerializeAsync(stream, new { Location = location, Before = loaded });
            return loaded;
        }
        return null;
    }

    public async Task WriteAsync(ProvisioningLocation location, string json, string? writeLock)
    {
        // Back up the original before any write. CreateNew prevents overwriting prior
        // evidence. Backup contains personal/account data: never commit or upload it.
        var before = await ReadAsync(location);
        string filename = Path.Combine(backup, $"{Guid.NewGuid():N}.json");
        using (var stream = new FileStream(filename, FileMode.CreateNew, FileAccess.Write))
            await JsonSerializer.SerializeAsync(stream, new { Location = location, Before = before });
        if (before != null && writeLock == null)
            throw new InvalidOperationException("Refusing unchecked overwrite. Keep writers disabled and investigate.");
        var body = writeLock == null
            ? JsonSerializer.Serialize(new { key = location.Key, value = json })
            : JsonSerializer.Serialize(new { key = location.Key, value = json, writeLock });
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(Url(location), content);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Provisioning write failed: HTTP " + (int)response.StatusCode);
    }
}
