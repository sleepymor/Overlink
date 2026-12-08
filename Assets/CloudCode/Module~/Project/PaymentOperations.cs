using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace OverlinkProgression;

// This is the public view; private retry/lease/inbox/account routing state and
// merchant configuration are deliberately not returned to a player.
public sealed record TopUpOrderResponse(string OrderId, TopUpPackage Package, string Currency,
    string CreationState, string PaymentState, string FulfillmentState, string CheckoutUrl, long CreatedAt);
public sealed record TopUpCatalogResponse(TopUpPackage[] Packages, bool CheckoutEnabled, bool Sandbox = true);
public sealed record ReconciliationResponse(int NextAccountOffset, int InspectedAccounts, int ProcessedOrders, string[] ReviewOrderIds);

public sealed class PaymentOperations
{
    private readonly PaymentOrderRepository orders;
    private readonly ProtectedProgressionRepository progression;
    private readonly IMidtransSandboxClient midtrans;
    private readonly SandboxPaymentConfiguration configuration;
    private readonly Func<long> clock;
    private readonly ILogger _logger;

    public PaymentOperations(PaymentOrderRepository orders, ProtectedProgressionRepository progression,
        IMidtransSandboxClient midtrans, SandboxPaymentConfiguration configuration, ILogger logger,
        Func<long>? clock = null)
    {
        this.orders = orders;
        this.progression = progression;
        this.midtrans = midtrans;
        this.configuration = configuration;
        this.clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        _logger = logger;
    }

    public async Task<TopUpCatalogResponse> GetCatalogAsync(string playerId)
    {
        await AccountAsync(playerId);
        return new(TopUpCatalog.All.ToArray(), configuration.CheckoutEnabled);
    }

    public async Task<TopUpOrderResponse[]> GetOrdersAsync(string playerId)
    {
        var account = await AccountAsync(playerId);
        return (await orders.ReadAsync(account)).OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.OrderId, StringComparer.Ordinal).Take(20).Select(Response).ToArray();
    }

    public async Task<TopUpOrderResponse> CreateAsync(string playerId, string packageId, string requestId)
    {
        configuration.RequireCheckoutEnabled();
        var package = TopUpCatalog.Get(packageId);
        if (!Guid.TryParseExact(requestId, "D", out var request) || request == Guid.Empty)
            throw new InvalidOperationException("A purchase request UUID is required.");
        string normalizedRequest = request.ToString("D");
        var account = await AccountAsync(playerId);
        var protectedRecord = await progression.ReadAsync(playerId);
        // Stop BEFORE asking Midtrans to charge anything if there is no tested
        // receipt headroom. Committed receipts/orders are never evicted.
        bool hasCapacity = protectedRecord.State.PaymentReceipts.Count < PaymentCreditGrant.MaxPaymentReceipts
            && Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(protectedRecord)) < ProtectedProgressionRepository.MaxRecordBytes - 16384;
        long now = clock();
        string orderId = "ols_" + account.RoutingId + "_" + request.ToString("N");
        await orders.MutateAsync(account, ledger =>
        {
            var previous = ledger.Values.SingleOrDefault(x => x.RequestId == normalizedRequest);
            if (previous != null)
            {
                if (previous.Package.Id != packageId) throw new InvalidOperationException("Purchase request reused for another package.");
                if (previous.OrderId != orderId) throw new InvalidOperationException("Invalid stored purchase request binding.");
                return true;
            }
            if (!hasCapacity || ledger.Count >= PaymentOrderRepository.MaxOrders)
                throw new InvalidOperationException("Top-up storage budget reached; operator review required.");
            ledger.Add(orderId, new PaymentOrder
            {
                OrderId = orderId, RequestId = normalizedRequest, Package = package,
                ProjectId = SandboxProvisioningPolicy.ProjectId, EnvironmentId = SandboxProvisioningPolicy.EnvironmentId,
                MerchantId = configuration.MerchantId, CreatedAt = now
            });
            return true;
        });
        // Only the committed order ID is used externally. Losing either the ledger
        // response or Snap response never allocates a different order.
        return await ProcessAsync(account, orderId, createCheckout: true);
    }

    public async Task<TopUpOrderResponse> CheckAsync(string playerId, string orderId)
    {
        var account = await AccountAsync(playerId);
        if (PaymentOrderRepository.RoutingId(orderId) != account.RoutingId)
            throw new InvalidOperationException("Unknown Sandbox order.");
        return await ProcessAsync(account, orderId, createCheckout: false);
    }

    public async Task<bool> AcceptNotificationAsync(string payload)
    {
        var message = MidtransMessage.Parse(payload);
        MidtransVerification.RequireSignature(message, configuration.SignatureSecretKey);
        var account = await orders.ForOrderAsync(message.OrderId);
        await progression.ReadAsync(account.PlayerId);
        string digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(message.TransactionId + "\n"
            + message.Status + "\n" + message.StatusCode + "\n" + message.GrossAmount)));
        return await orders.MutateAsync(account, ledger =>
        {
            var order = PaymentOrderRepository.RequireOrder(ledger, message.OrderId);
            MidtransVerification.RequireBinding(order, message, configuration.MerchantId);
            if (order.LastNotificationHash == digest) return true;
            order.NotificationGeneration = checked(order.NotificationGeneration + 1);
            order.LastNotificationHash = digest;
            // Merely a lookup hint for methods whose status API requires transaction
            // ID. Independent response still must match the original stored order.
            order.NotificationTransactionId = message.TransactionId;
            order.NextAttemptAt = 0;
            return true;
        }); // success means durable storage has answered, not an in-memory enqueue
    }

    public async Task<ReconciliationResponse> ReconcileAsync(int accountOffset)
    {
        if (accountOffset < 0 || accountOffset >= SandboxProvisioningPolicy.MaxAccounts)
            throw new ArgumentOutOfRangeException(nameof(accountOffset));
        // One account and at most two status requests per invocation keeps execution
        // bounded. The host cycles offsets; durable due times provide order fairness.
        // TEMPORARY DIAGNOSTIC: stage 5 — private registry read (booleans only).
        try
        {
            var accounts = await orders.AccountsAsync(accountOffset, 1);
            _logger.LogInformation("payments.worker.stage registry-accounts read=" + (accounts != null) + " length=" + accounts.Length);
            return await ReconcileAccountsAsync(accounts, accountOffset);
        }
        catch (Exception)
        {
            _logger.LogWarning("payments.worker.stage registry-accounts read=false");
            throw;
        }
    }

    private async Task<ReconciliationResponse> ReconcileAccountsAsync(IReadOnlyList<PaymentAccount> accounts, int accountOffset)
    {
        int processed = 0;
        var review = new List<string>();
        foreach (var account in accounts)
        {
            await progression.ReadAsync(account.PlayerId);
            var due = (await orders.ReadAsync(account)).Where(x => x.NextAttemptAt <= clock() && x.LeaseUntil <= clock())
                .OrderBy(x => x.NextAttemptAt).ThenBy(x => x.CreatedAt).ThenBy(x => x.OrderId, StringComparer.Ordinal).Take(2).ToArray();
            foreach (var order in due)
            {
                var result = await ProcessAsync(account, order.OrderId);
                if (result.FulfillmentState == "needs-review") review.Add(result.OrderId);
                processed++;
            }
        }
        return new(accounts.Count == 0 || accountOffset + 1 >= SandboxProvisioningPolicy.MaxAccounts ? 0 : accountOffset + 1,
            accounts.Count, processed, review.ToArray());
    }

    private async Task<PaymentAccount> AccountAsync(string playerId)
    {
        await progression.ReadAsync(playerId); // includes provisioning-ready check
        var account = await orders.ForPlayerAsync(playerId);
        await orders.ReadAsync(account); // do not expose partially provisioned accounts
        return account;
    }

    public async Task<TopUpOrderResponse> ProcessAsync(PaymentAccount account, string orderId, bool createCheckout = false)
    {
        long now = clock();
        string? lease = await orders.ClaimAsync(account, orderId, now);
        if (lease == null) return Response(await ReadOrder(account, orderId));
        long claimedGeneration = 0;
        try
        {
            var order = await ReadOrder(account, orderId);
            claimedGeneration = order.NotificationGeneration;
            var status = await midtrans.GetStatusAsync(order, configuration);
            if (status != null)
            {
                var verified = MidtransVerification.VerifyStatus(order, status, configuration.MerchantId);
                await orders.MutateAsync(account, ledger =>
                {
                    var current = PaymentOrderRepository.RequireOrder(ledger, orderId);
                    RequireLease(current, lease, clock());
                    if (!string.IsNullOrEmpty(current.TransactionId) && current.TransactionId != verified.TransactionId)
                        throw new InvalidOperationException("Midtrans transaction binding mismatch.");
                    current.TransactionId = verified.TransactionId;
                    if (verified.Reversal)
                    {
                        current.PaymentState = "reversed";
                        current.FulfillmentState = "needs-review";
                        current.LastDiagnostic = "payment-reversal";
                    }
                    else if (current.PaymentState != "reversed" && current.FulfillmentState != "fulfilled")
                    {
                        // Paid evidence is never downgraded by an older status read.
                        if (current.PaymentState != "paid") current.PaymentState = verified.PaymentState;
                        if (verified.Qualifies) current.FulfillmentState = "awaiting-grant";
                    }
                    return true;
                });
                order = await ReadOrder(account, orderId);
            }
            // Repair the cross-record boundary even when the latest status call
            // cannot find a transaction: previously persisted paid evidence remains.
            if (order.PaymentState == "paid" && order.FulfillmentState == "awaiting-grant")
            {
                RequireLease(order, lease, clock());
                await new PaymentCreditGrant(progression).ApplyAsync(account.PlayerId,
                    new(order.OrderId, order.TransactionId, order.Package.Id, order.Package.TotalCredits));
                await orders.MutateAsync(account, ledger =>
                {
                    var current = PaymentOrderRepository.RequireOrder(ledger, orderId);
                    RequireLease(current, lease, clock());
                    if (current.PaymentState != "reversed") current.FulfillmentState = "fulfilled";
                    return true;
                });
            }
            else if (status == null && createCheckout && string.IsNullOrEmpty(order.CheckoutUrl)
                && order.PaymentState == "created" && order.FulfillmentState == "not-ready")
            {
                // If creation was uncertain, the SAME order ID is resubmitted.
                // Midtrans either replaces its uncharged Snap token or rejects it
                // as taken; rejection remains uncertain, never a new logical order.
                configuration.RequireCheckoutEnabled();
                await orders.MutateAsync(account, ledger =>
                {
                    var current = PaymentOrderRepository.RequireOrder(ledger, orderId);
                    RequireLease(current, lease, clock());
                    current.CreationState = "creation-uncertain";
                    return true;
                });
                string url = await midtrans.CreateCheckoutAsync(order, configuration);
                if (!MidtransSandboxClient.IsCheckoutUrl(url)) throw new InvalidOperationException("Invalid Sandbox checkout URL.");
                await orders.MutateAsync(account, ledger =>
                {
                    var current = PaymentOrderRepository.RequireOrder(ledger, orderId);
                    RequireLease(current, lease, clock());
                    current.CheckoutUrl = url;
                    current.CreationState = "created";
                    return true;
                });
            }
            await FinishAttempt(account, orderId, lease, claimedGeneration, success: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or OverflowException or TimeoutException)
        {
            // A failed write may already have committed. Never clear paid evidence,
            // erase the order, or try a replacement ID. Retry checks the receipt.
            await FinishAttempt(account, orderId, lease, claimedGeneration, success: false);
        }
        return Response(await ReadOrder(account, orderId));
    }

    private Task<bool> FinishAttempt(PaymentAccount account, string orderId, string lease, long claimedGeneration, bool success) =>
        orders.MutateAsync(account, ledger =>
        {
            var order = PaymentOrderRepository.RequireOrder(ledger, orderId);
            if (order.LeaseId != lease || order.LeaseUntil <= clock()) return false;
            order.Attempts = success ? 0 : Math.Min(order.Attempts + 1, 30);
            long interval = success ? (order.FulfillmentState == "fulfilled" ? 3600 : 30)
                : Math.Min(3600, 15L << Math.Min(order.Attempts, 8));
            order.NextAttemptAt = order.NotificationGeneration > claimedGeneration ? 0 : checked(clock() + interval);
            if (success)
            {
                order.ProcessedGeneration = Math.Max(order.ProcessedGeneration, claimedGeneration);
                if (order.FulfillmentState != "needs-review") order.LastDiagnostic = "";
            }
            order.LeaseId = "";
            order.LeaseUntil = 0;
            if (!success)
            {
                order.LastDiagnostic = "verification-or-commit-delayed";
                if (order.Attempts >= 10)
                {
                    order.LastDiagnostic = "operator-review-required";
                    if (order.FulfillmentState != "fulfilled") order.FulfillmentState = "needs-review";
                }
            }
            return true;
        });

    private async Task<PaymentOrder> ReadOrder(PaymentAccount account, string orderId) =>
        (await orders.ReadAsync(account)).SingleOrDefault(x => x.OrderId == orderId)
        ?? throw new InvalidOperationException("Unknown Sandbox order.");

    private static void RequireLease(PaymentOrder order, string lease, long now)
    {
        if (order.LeaseId != lease || order.LeaseUntil <= now)
            throw new InvalidOperationException("Payment work claim expired.");
    }

    private static TopUpOrderResponse Response(PaymentOrder order)
    {
        bool resumable = order.PaymentState is "created" or "pending" && order.FulfillmentState == "not-ready";
        return new(order.OrderId, order.Package, order.Currency, order.CreationState, order.PaymentState,
            order.FulfillmentState, resumable ? order.CheckoutUrl : "", order.CreatedAt);
    }
}
