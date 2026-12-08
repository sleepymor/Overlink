using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace OverlinkProgression;

public sealed class PaymentOrder
{
    public string OrderId { get; set; } = "";
    public string RequestId { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string EnvironmentId { get; set; } = "";
    public string MerchantId { get; set; } = "";
    public TopUpPackage Package { get; set; } = null!;
    public string Currency { get; set; } = "IDR";
    public string CreationState { get; set; } = "creating";
    public string CheckoutUrl { get; set; } = "";
    public string PaymentState { get; set; } = "created";
    public string FulfillmentState { get; set; } = "not-ready";
    public string TransactionId { get; set; } = "";
    public long CreatedAt { get; set; }
    public long NextAttemptAt { get; set; }
    public int Attempts { get; set; }
    public string LeaseId { get; set; } = "";
    public long LeaseUntil { get; set; }
    public long NotificationGeneration { get; set; }
    public long ProcessedGeneration { get; set; }
    public string LastNotificationHash { get; set; } = "";
    public string NotificationTransactionId { get; set; } = "";
    public string LastDiagnostic { get; set; } = "";
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed record PaymentAccount(string RoutingId, string PlayerId, string LedgerId);
public sealed record PrivatePaymentItem(string Json, string WriteLock);

public interface IPrivatePaymentStore
{
    Task<PrivatePaymentItem?> ReadAsync(string customId, string key);
    Task<bool> TryReplaceAsync(string customId, string key, string json, string readWriteLock);
}

// Onboarding creates the account ledger; every order mutation then uses the lock
// from its original read. The registry discovers work, not approved buyers.
public sealed class PaymentOrderRepository
{
    public const int MaxOrders = 200; // below the permanent protected receipt budget
    public const int MaxLedgerBytes = 512 * 1024;
    private static readonly Regex RoutePattern = new("^[0-9a-f]{12}$", RegexOptions.CultureInvariant);
    private static readonly Regex OrderPattern = new("^ols_([0-9a-f]{12})_([0-9a-f]{32})$", RegexOptions.CultureInvariant);
    private readonly IPrivatePaymentStore store;
    public PaymentOrderRepository(IPrivatePaymentStore store) => this.store = store;

    public static string RoutingId(string orderId)
    {
        var match = OrderPattern.Match(orderId ?? "");
        if (!match.Success) throw new InvalidOperationException("Unknown Sandbox order.");
        return match.Groups[1].Value;
    }

    public async Task<PaymentAccount[]> AccountsAsync(int offset = 0, int count = 10)
    {
        if (offset < 0 || count < 1 || count > 10) throw new ArgumentOutOfRangeException();
        var item = await store.ReadAsync(SandboxProvisioningPolicy.RegistryId, SandboxProvisioningPolicy.RegistryKey);
        if (item == null) return Array.Empty<PaymentAccount>();
        if (string.IsNullOrWhiteSpace(item.WriteLock)) throw new ProvisioningRequiredException();
        var registry = JsonSerializer.Deserialize<SandboxAccountRegistry>(item.Json);
        if (registry == null || registry.StorageVersion != 1 || registry.Accounts == null
            || registry.Accounts.Count > SandboxProvisioningPolicy.MaxAccounts)
            throw new InvalidOperationException("Invalid payment account registry.");
        var accounts = registry.Accounts.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x =>
        {
            if (!RoutePattern.IsMatch(x.Key) || x.Value == null || string.IsNullOrWhiteSpace(x.Value.PlayerId)
                || x.Value.LedgerId != "overlink_orders_" + x.Key)
                throw new InvalidOperationException("Invalid payment account route.");
            return new PaymentAccount(x.Key, x.Value.PlayerId, x.Value.LedgerId);
        }).ToArray();
        if (accounts.Select(x => x.PlayerId).Distinct(StringComparer.Ordinal).Count() != accounts.Length)
            throw new InvalidOperationException("Ambiguous payment account registry.");
        return accounts.Skip(offset).Take(count).ToArray();
    }

    public async Task<PaymentAccount> ForPlayerAsync(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId)) throw new InvalidOperationException("Authenticated player required.");
        for (int offset = 0; offset < SandboxProvisioningPolicy.MaxAccounts; offset += 10)
        {
            var accounts = await AccountsAsync(offset);
            var match = accounts.SingleOrDefault(x => x.PlayerId == playerId);
            if (match != null) return match;
            if (accounts.Length < 10) break;
        }
        throw new ProvisioningRequiredException();
    }

    public async Task<PaymentAccount> ForOrderAsync(string orderId)
    {
        string route = RoutingId(orderId);
        for (int offset = 0; offset < SandboxProvisioningPolicy.MaxAccounts; offset += 10)
        {
            var accounts = await AccountsAsync(offset);
            var match = accounts.SingleOrDefault(x => x.RoutingId == route);
            if (match != null) return match;
            if (accounts.Length < 10) break;
        }
        throw new InvalidOperationException("Unknown Sandbox order.");
    }

    public async Task<PaymentOrder[]> ReadAsync(PaymentAccount account) =>
        Decode(account, (await Load(account)).Ledger).Values.ToArray();

    public async Task<TResult> MutateAsync<TResult>(PaymentAccount account, Func<Dictionary<string, PaymentOrder>, TResult> mutation)
    {
        for (int attempt = 0; attempt < ProtectedProgressionRepository.DefaultMaxAttempts; attempt++)
        {
            var loaded = await Load(account);
            var orders = Decode(account, loaded.Ledger);
            TResult result = mutation(orders);
            loaded.Ledger.Orders = orders.ToDictionary(x => x.Key, x => JsonSerializer.SerializeToElement(x.Value));
            // Revalidate all account/order bindings before sending a write.
            Decode(account, loaded.Ledger);
            string json = JsonSerializer.Serialize(loaded.Ledger);
            if (Encoding.UTF8.GetByteCount(json) > MaxLedgerBytes)
                throw new InvalidOperationException("Payment ledger storage budget exceeded; operator review required.");
            if (await store.TryReplaceAsync(account.LedgerId, SandboxProvisioningPolicy.LedgerKey, json, loaded.Lock))
                return result;
        }
        throw new ProgressionConflictException();
    }

    public Task<string?> ClaimAsync(PaymentAccount account, string orderId, long now)
    {
        string lease = Guid.NewGuid().ToString("N");
        return MutateAsync(account, orders =>
        {
            var order = RequireOrder(orders, orderId);
            if (order.LeaseUntil > now || order.NextAttemptAt > now) return null;
            order.LeaseId = lease;
            order.LeaseUntil = checked(now + 120);
            return (string?)lease;
        });
    }

    public static PaymentOrder RequireOrder(Dictionary<string, PaymentOrder> orders, string orderId) =>
        orders.TryGetValue(orderId, out var order) ? order : throw new InvalidOperationException("Unknown Sandbox order.");

    private async Task<(SandboxOrderLedger Ledger, string Lock)> Load(PaymentAccount account)
    {
        var item = await Required(account.LedgerId, SandboxProvisioningPolicy.LedgerKey);
        var ledger = JsonSerializer.Deserialize<SandboxOrderLedger>(item.Json);
        if (ledger == null || ledger.StorageVersion != 1 || ledger.PlayerId != account.PlayerId
            || ledger.RoutingId != account.RoutingId || ledger.Orders == null)
            throw new InvalidOperationException("Invalid payment ledger binding.");
        return (ledger, item.WriteLock);
    }

    private static Dictionary<string, PaymentOrder> Decode(PaymentAccount account, SandboxOrderLedger ledger)
    {
        if (ledger.Orders.Count > MaxOrders) throw new InvalidOperationException("Payment order limit exceeded.");
        return ledger.Orders.ToDictionary(x => x.Key, x =>
        {
            var order = x.Value.Deserialize<PaymentOrder>();
            if (order == null || x.Key != order.OrderId || RoutingId(x.Key) != account.RoutingId
                || order.ProjectId != SandboxProvisioningPolicy.ProjectId
                || order.EnvironmentId != SandboxProvisioningPolicy.EnvironmentId || order.Currency != "IDR"
                || order.Package == null || order.Package.PriceIdr <= 0 || order.Package.TotalCredits <= 0
                || string.IsNullOrWhiteSpace(order.RequestId) || string.IsNullOrWhiteSpace(order.MerchantId))
                throw new InvalidOperationException("Invalid stored payment order.");
            return order;
        });
    }

    private async Task<PrivatePaymentItem> Required(string id, string key)
    {
        var item = await store.ReadAsync(id, key);
        if (item == null || string.IsNullOrWhiteSpace(item.WriteLock)) throw new ProvisioningRequiredException();
        return item;
    }
}

public sealed class CloudSavePrivatePaymentStore : IPrivatePaymentStore
{
    private readonly IExecutionContext context;
    private readonly IGameApiClient api;
    public CloudSavePrivatePaymentStore(IExecutionContext context, IGameApiClient api)
    {
        SandboxProvisioningPolicy.RequireEnvironment(context.ProjectId, context.EnvironmentId);
        if (string.IsNullOrWhiteSpace(context.ServiceToken)) throw new InvalidOperationException("Server context required.");
        this.context = context;
        this.api = api;
    }

    public async Task<PrivatePaymentItem?> ReadAsync(string customId, string key)
    {
        var response = await api.CloudSaveData.GetPrivateCustomItemsAsync(context, context.ServiceToken!,
            context.ProjectId!, customId, new List<string> { key });
        var item = response.Data.Results.SingleOrDefault(x => x.Key == key);
        return item == null ? null : new PrivatePaymentItem(item.Value?.ToString() ?? "", item.WriteLock);
    }

    public async Task<bool> TryReplaceAsync(string customId, string key, string json, string readWriteLock)
    {
        if (string.IsNullOrWhiteSpace(readWriteLock)) throw new ProvisioningRequiredException();
        try
        {
            await api.CloudSaveData.SetPrivateCustomItemAsync(context, context.ServiceToken!, context.ProjectId!,
                customId, new SetItemBody(key, json, readWriteLock));
            return true;
        }
        catch (ApiException ex) when (ex.Response.StatusCode == HttpStatusCode.Conflict) { return false; }
    }
}
