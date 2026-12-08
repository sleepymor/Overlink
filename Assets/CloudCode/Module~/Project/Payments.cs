using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace OverlinkProgression;

public sealed record TopUpPackage(string Id, int PriceIdr, int BaseCredits, int BonusCredits)
{
    public int TotalCredits => checked(BaseCredits + BonusCredits);
}

public static class TopUpCatalog
{
    private static readonly TopUpPackage[] Packages =
    {
        new("sc-60-v1", 15000, 60, 0),
        new("sc-315-v1", 75000, 300, 15),
        new("sc-660-v1", 150000, 600, 60),
        new("sc-1380-v1", 300000, 1200, 180),
        new("sc-3600-v1", 750000, 3000, 600),
        new("sc-7500-v1", 1500000, 6000, 1500)
    };

    public static IReadOnlyList<TopUpPackage> All => Array.AsReadOnly(Packages);

    public static TopUpPackage Get(string packageId) => Packages.SingleOrDefault(x => x.Id == packageId)
        ?? throw new InvalidOperationException("Unknown Signal Credit package.");
}

// No secret-valued ToString()/record representation. This object never leaves
// server code and must not be serialized as a Cloud Code response or diagnostic.
public sealed class SandboxPaymentConfiguration
{
    public const string ServerKeySecret = "MIDTRANS_SANDBOX_SERVER_KEY";
    public const string SignatureSecretKeySecret = "MIDTRANS_SANDBOX_SIGNATURE_SECRET_KEY";
    public const string MerchantIdSecret = "MIDTRANS_SANDBOX_MERCHANT_ID";
    public const string EnabledSecret = "MIDTRANS_SANDBOX_CHECKOUT_ENABLED";
    public const string ReturnUrlSecret = "MIDTRANS_SANDBOX_RETURN_URL";
    public string ServerKey { get; }
    public string SignatureSecretKey { get; }
    public string MerchantId { get; }
    public Uri ReturnUrl { get; }
    public bool CheckoutEnabled { get; }

    private SandboxPaymentConfiguration(string serverKey, string signatureSecretKey, string merchantId, Uri returnUrl, bool enabled)
    {
        ServerKey = serverKey;
        SignatureSecretKey = signatureSecretKey;
        MerchantId = merchantId;
        ReturnUrl = returnUrl;
        CheckoutEnabled = enabled;
    }

    public void RequireCheckoutEnabled()
    {
        if (!CheckoutEnabled) throw new InvalidOperationException("Sandbox checkout is disabled.");
    }

    public static async Task<SandboxPaymentConfiguration> LoadAsync(string? projectId, string? environmentId,
        Func<string, Task<string?>> getSecret)
    {
        // Check environment BEFORE retrieving merchant secrets.
        SandboxProvisioningPolicy.RequireEnvironment(projectId, environmentId);
        string key = await getSecret(ServerKeySecret) ?? "";
        string signatureKey = await getSecret(SignatureSecretKeySecret) ?? "";
        string merchant = await getSecret(MerchantIdSecret) ?? "";
        string enabled = await getSecret(EnabledSecret) ?? "";
        string returnUrl = await getSecret(ReturnUrlSecret) ?? "";
        if (!key.StartsWith("SB-Mid-server-", StringComparison.Ordinal) || key.Length <= "SB-Mid-server-".Length
            || string.IsNullOrWhiteSpace(signatureKey)
            || string.IsNullOrWhiteSpace(merchant) || merchant.Length > 100
            || !Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)
            || (enabled != "true" && enabled != "false"))
            throw new InvalidOperationException("Sandbox payment configuration is missing or invalid.");
        return new SandboxPaymentConfiguration(key, signatureKey, merchant, uri, enabled == "true");
    }

    public static Task<SandboxPaymentConfiguration> LoadAsync(IExecutionContext context, IGameApiClient api) =>
        LoadAsync(context.ProjectId, context.EnvironmentId, async name =>
            (await api.SecretManager.GetSecret(context, name)).Value);
}
