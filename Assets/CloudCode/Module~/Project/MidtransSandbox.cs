using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace OverlinkProgression;

// A narrow, non-customer-data view. Never persist/log the original notification
// or response: it may include card/customer details and signature material.
public sealed class MidtransMessage
{
    public string OrderId { get; init; } = "";
    public string StatusCode { get; init; } = "";
    public string GrossAmount { get; init; } = "";
    public string Signature { get; init; } = "";
    public string MerchantId { get; init; } = "";
    public string Currency { get; init; } = "";
    public string TransactionId { get; init; } = "";
    public string Status { get; init; } = "";
    public string PaymentType { get; init; } = "";
    public string FraudStatus { get; init; } = "";

    public static MidtransMessage Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > MidtransSandboxClient.MaxResponseBytes)
            throw new InvalidOperationException("Invalid Midtrans payload.");
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new InvalidOperationException("Invalid Midtrans payload.");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
                if (!seen.Add(property.Name)) throw new InvalidOperationException("Ambiguous Midtrans payload.");
            string Field(string name, int maxLength = 128)
            {
                if (!root.TryGetProperty(name, out var value)) return "";
                if (value.ValueKind != JsonValueKind.String) throw new InvalidOperationException("Invalid Midtrans field.");
                string text = value.GetString() ?? "";
                if (text.Length > maxLength) throw new InvalidOperationException("Midtrans field exceeds limit.");
                return text;
            }
            return new MidtransMessage
            {
                OrderId = Field("order_id", 50), StatusCode = Field("status_code", 3),
                GrossAmount = Field("gross_amount", 32), Signature = Field("signature_key", 128),
                MerchantId = Field("merchant_id", 100), Currency = Field("currency", 3),
                TransactionId = Field("transaction_id"), Status = Field("transaction_status", 32),
                PaymentType = Field("payment_type", 32), FraudStatus = Field("fraud_status", 16)
            };
        }
        catch (JsonException) { throw new InvalidOperationException("Invalid Midtrans payload."); }
    }
}

public sealed record VerifiedMidtransStatus(string TransactionId, string PaymentState, bool Qualifies, bool Reversal);

public static class MidtransVerification
{
    public static void RequireSignature(MidtransMessage notification, string signatureSecretKey)
    {
        if (string.IsNullOrWhiteSpace(notification.OrderId) || notification.StatusCode.Length != 3
            || notification.Signature.Length != 128 || string.IsNullOrWhiteSpace(signatureSecretKey))
            throw new InvalidOperationException("Invalid Midtrans signature.");
        byte[] supplied;
        try { supplied = Convert.FromHexString(notification.Signature); }
        catch (FormatException) { throw new InvalidOperationException("Invalid Midtrans signature."); }
        byte[] expected = SHA512.HashData(Encoding.UTF8.GetBytes(notification.OrderId + notification.StatusCode
            + notification.GrossAmount + signatureSecretKey)); // exact raw amount, never decimal.ToString()
        if (!CryptographicOperations.FixedTimeEquals(supplied, expected))
            throw new InvalidOperationException("Invalid Midtrans signature.");
    }

    public static void RequireBinding(PaymentOrder order, MidtransMessage message, string merchantId)
    {
        SandboxProvisioningPolicy.RequireEnvironment(order.ProjectId, order.EnvironmentId);
        // Do not accept thousands separators, exponents, whitespace or signed values.
        if (message.OrderId != order.OrderId || message.MerchantId != merchantId || order.MerchantId != merchantId
            || message.Currency != "IDR" || order.Currency != "IDR" || order.Package == null
            || !Regex.IsMatch(message.GrossAmount, "^[0-9]+(?:\\.[0-9]{1,2})?$", RegexOptions.CultureInvariant)
            || !decimal.TryParse(message.GrossAmount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
            || amount != order.Package.PriceIdr || string.IsNullOrWhiteSpace(message.TransactionId)
            || (!string.IsNullOrEmpty(order.TransactionId) && message.TransactionId != order.TransactionId))
            throw new InvalidOperationException("Midtrans payment binding mismatch.");
    }

    // Only call for a response obtained independently from the fixed Sandbox API,
    // not for a notification or client/browser result.
    public static VerifiedMidtransStatus VerifyStatus(PaymentOrder order, MidtransMessage status, string merchantId)
    {
        RequireBinding(order, status, merchantId);
        bool paid = status.Status == "settlement" || (status.Status == "capture"
            && status.PaymentType == "credit_card" && status.FraudStatus == "accept");
        bool reversal = status.Status is "refund" or "partial_refund" or "chargeback" or "partial_chargeback";
        string state = paid ? "paid" : reversal ? "reversed" : status.Status switch
        {
            "pending" or "capture" or "authorize" => "pending",
            "deny" => "denied",
            "cancel" => "canceled",
            "expire" => "expired",
            _ => "verification-delayed"
        };
        return new(status.TransactionId, state, paid, reversal);
    }
}

public interface IMidtransSandboxClient
{
    Task<string> CreateCheckoutAsync(PaymentOrder order, SandboxPaymentConfiguration configuration);
    Task<MidtransMessage?> GetStatusAsync(PaymentOrder order, SandboxPaymentConfiguration configuration);
}

public sealed class MidtransSandboxClient : IMidtransSandboxClient
{
    public const int MaxResponseBytes = 64 * 1024;
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(20) };
    private readonly HttpClient http;
    public MidtransSandboxClient() : this(Http) { }
    // Inject only an explicitly configured client; production uses the non-redirecting
    // client above so a third-party Location can never receive the Server Key.
    internal MidtransSandboxClient(HttpClient http) => this.http = http;

    public static bool IsCheckoutUrl(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.Host == "app.sandbox.midtrans.com" && uri.Port == 443
        && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment)
        && Regex.IsMatch(uri.AbsolutePath, "^/snap/v[0-9]+/(?:redir|redirection)/[a-zA-Z0-9-]+$", RegexOptions.CultureInvariant);

    public async Task<string> CreateCheckoutAsync(PaymentOrder order, SandboxPaymentConfiguration configuration)
    {
        RequireConfiguration(order, configuration);
        configuration.RequireCheckoutEnabled();
        using var request = Request(HttpMethod.Post, "https://app.sandbox.midtrans.com/snap/v1/transactions", configuration);
        request.Content = new StringContent(JsonSerializer.Serialize(new
        {
            transaction_details = new { order_id = order.OrderId, gross_amount = order.Package.PriceIdr },
            item_details = new[] { new { id = order.Package.Id, price = order.Package.PriceIdr,
                quantity = 1, name = order.Package.TotalCredits + " Signal Credits (Sandbox)" } },
            callbacks = new { finish = configuration.ReturnUrl.AbsoluteUri },
            credit_card = new { secure = true }
        }), Encoding.UTF8, "application/json");
        string json = await SendAsync(request);
        try
        {
            using var document = JsonDocument.Parse(json);
            string url = document.RootElement.GetProperty("redirect_url").GetString() ?? "";
            if (!IsCheckoutUrl(url)) throw new InvalidOperationException("Invalid Sandbox checkout URL.");
            return url;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        { throw new InvalidOperationException("Sandbox checkout creation is uncertain; check the same order."); }
    }

    public async Task<MidtransMessage?> GetStatusAsync(PaymentOrder order, SandboxPaymentConfiguration configuration)
    {
        RequireConfiguration(order, configuration);
        string reference = !string.IsNullOrEmpty(order.TransactionId) ? order.TransactionId
            : !string.IsNullOrEmpty(order.NotificationTransactionId) ? order.NotificationTransactionId : order.OrderId;
        using var request = Request(HttpMethod.Get, "https://api.sandbox.midtrans.com/v2/"
            + Uri.EscapeDataString(reference) + "/status", configuration);
        string json = await SendAsync(request, allowNotFound: true);
        var result = MidtransMessage.Parse(json);
        // A Snap token may exist before a payment-method transaction exists. 404
        // is NOT proof creation failed, so callers must retain the logical order.
        return result.StatusCode == "404" ? null : result;
    }

    private static void RequireConfiguration(PaymentOrder order, SandboxPaymentConfiguration configuration)
    {
        SandboxProvisioningPolicy.RequireEnvironment(order.ProjectId, order.EnvironmentId);
        if (order.MerchantId != configuration.MerchantId) throw new InvalidOperationException("Sandbox merchant mismatch.");
        PaymentOrderRepository.RoutingId(order.OrderId);
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, SandboxPaymentConfiguration configuration)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(configuration.ServerKey + ":")));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    private async Task<string> SendAsync(HttpRequestMessage request, bool allowNotFound = false)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode && !(allowNotFound && response.StatusCode == HttpStatusCode.NotFound))
                throw new InvalidOperationException("Sandbox payment API is unavailable.");
            if (response.Content.Headers.ContentLength > MaxResponseBytes)
                throw new InvalidOperationException("Sandbox payment response exceeds limit.");
            using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var output = new MemoryStream();
            byte[] buffer = new byte[4096];
            int count;
            while ((count = await input.ReadAsync(buffer.AsMemory(), timeout.Token)) != 0)
            {
                if (output.Length + count > MaxResponseBytes) throw new InvalidOperationException("Sandbox payment response exceeds limit.");
                output.Write(buffer, 0, count);
            }
            return Encoding.UTF8.GetString(output.ToArray());
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
        { throw new InvalidOperationException("Sandbox payment API is unavailable."); }
    }
}
