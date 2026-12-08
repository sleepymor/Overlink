using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace OverlinkProgression;

public sealed class PaymentsModule
{
    private readonly ILogger<PaymentsModule> logger;
    public PaymentsModule(ILogger<PaymentsModule> logger) => this.logger = logger;
    public const string WorkerUserSecret = "PAYMENTS_WORKER_USER_ID";
    public const string WorkerIssuerSecret = "PAYMENTS_WORKER_ISSUER";

    // These fields come from Cloud Code's authenticated execution context, never
    // decoded/unverified caller JSON or a platform parameter. Missing context is
    // denied. Deployed RBAC must also deny player access to these two functions.
    public static void RequireWorker(string? project, string? environment, string? playerId,
        string? userId, string? issuer, string? expectedUserId, string? expectedIssuer)
    {
        SandboxProvisioningPolicy.RequireEnvironment(project, environment);
        if (!string.IsNullOrEmpty(playerId) || string.IsNullOrWhiteSpace(expectedUserId)
            || string.IsNullOrWhiteSpace(expectedIssuer) || userId != expectedUserId || issuer != expectedIssuer)
            throw new InvalidOperationException("Payment worker authorization required.");
    }

    // TEMPORARY DIAGNOSTICS: stage logging for reconciliation failure investigation.
    // Logs booleans only — no secret values, tokens, request bodies, or player data.
    // Remove after the first failing stage is identified and resolved.
    private static async Task<PaymentOperations> WorkerOperations(IExecutionContext context, IGameApiClient api, ILogger logger)
    {
        // Stage 1: Environment validation
        try
        {
            SandboxProvisioningPolicy.RequireEnvironment(context.ProjectId, context.EnvironmentId);
            logger.LogInformation("payments.worker.stage environment=validated");
        }
        catch (Exception)
        {
            logger.LogWarning("payments.worker.stage environment=failed");
            throw;
        }

        // Stage 2: Context identity presence (booleans only, no values)
        bool playerIdPresent = !string.IsNullOrEmpty(context.PlayerId);
        bool userIdPresent = !string.IsNullOrWhiteSpace(context.UserId);
        bool issuerPresent = !string.IsNullOrWhiteSpace(context.Issuer);
        logger.LogInformation("payments.worker.stage context playerIdPresent={PlayerIdPresent} userIdPresent={UserIdPresent} issuerPresent={IssuerPresent}",
            playerIdPresent, userIdPresent, issuerPresent);

        if (!string.IsNullOrEmpty(context.PlayerId) || string.IsNullOrWhiteSpace(context.UserId)
            || string.IsNullOrWhiteSpace(context.Issuer))
            throw new InvalidOperationException("Payment worker authorization required.");

        // Stage 3: Worker identity configuration (booleans only, no values)
        string? user = null;
        string? issuer = null;
        try
        {
            user = (await api.SecretManager.GetSecret(context, WorkerUserSecret)).Value;
            issuer = (await api.SecretManager.GetSecret(context, WorkerIssuerSecret)).Value;
        }
        catch (Exception ex)
        {
            logger.LogWarning("payments.worker.stage worker-identity secret-get failed type={Type}", ex.GetType().Name);
            throw;
        }
        bool workerUserPresent = !string.IsNullOrWhiteSpace(user);
        bool workerIssuerPresent = !string.IsNullOrWhiteSpace(issuer);
        bool workerIdentityMatches = workerUserPresent && workerIssuerPresent
            && context.UserId == user && context.Issuer == issuer;
        logger.LogInformation("payments.worker.stage worker-identity userPresent={UserPresent} issuerPresent={IssuerPresent} matches={Matches}",
            workerUserPresent, workerIssuerPresent, workerIdentityMatches);

        RequireWorker(context.ProjectId, context.EnvironmentId, context.PlayerId, context.UserId, context.Issuer, user, issuer);

        // Stage 4: Payment configuration load
        try
        {
            var configuration = await SandboxPaymentConfiguration.LoadAsync(context, api);
            logger.LogInformation("payments.worker.stage payment-config loaded={Loaded}", configuration != null);
            return new PaymentOperations(new PaymentOrderRepository(new CloudSavePrivatePaymentStore(context, api)),
                new ProtectedProgressionRepository(new CloudSaveProtectedProgressionStore(context, api)),
                new MidtransSandboxClient(), configuration, logger);
        }
        catch (Exception ex)
        {
            logger.LogWarning("payments.worker.stage payment-config failed type={Type}", ex.GetType().Name);
            throw;
        }
    }

    [CloudCodeFunction("AcceptMidtransNotification")]
    public async Task<bool> AcceptMidtransNotification(IExecutionContext context, IGameApiClient api, string payload)
    {
        try { return await (await WorkerOperations(context, api, logger)).AcceptNotificationAsync(payload); }
        catch (Exception)
        {
            // Do not log exception objects: SDK messages may contain responses,
            // tokens or customer information. Failed acceptance must be retried.
            logger.LogWarning("payments.notification-not-accepted");
            throw new InvalidOperationException("Payment notification was not durably accepted.");
        }
    }

    [CloudCodeFunction("ReconcileTopUpOrders")]
    public async Task<ReconciliationResponse> ReconcileTopUpOrders(IExecutionContext context, IGameApiClient api, int accountOffset = 0)
    {
        try
        {
            var result = await (await WorkerOperations(context, api, logger)).ReconcileAsync(accountOffset);
            foreach (string orderId in result.ReviewOrderIds)
                logger.LogWarning("payments.operator-review-required order={OrderId}", orderId);
            return result;
        }
        catch (Exception ex)
        {
            logger.LogWarning("payments.worker.stage reconciliation failed type={Type}", ex.GetType().Name);
            logger.LogWarning("payments.reconciliation-delayed");
            throw new InvalidOperationException("Payment reconciliation is delayed.");
        }
    }

    private static async Task<PaymentOperations> Operations(IExecutionContext context, IGameApiClient api, string platform, ILogger logger)
    {
        SandboxProvisioningPolicy.RequireEnvironment(context.ProjectId, context.EnvironmentId);
        if (string.IsNullOrWhiteSpace(context.PlayerId) || string.IsNullOrWhiteSpace(context.AccessToken))
            throw new InvalidOperationException("An authenticated player is required.");
        await EmailVerificationModule.RequireVerifiedAsync(context, api, platform);
        await SandboxAccountOnboarding.EnsureAsync(context, api, context.PlayerId!);
        var configuration = await SandboxPaymentConfiguration.LoadAsync(context, api);
        return new PaymentOperations(new PaymentOrderRepository(new CloudSavePrivatePaymentStore(context, api)),
            new ProtectedProgressionRepository(new CloudSaveProtectedProgressionStore(context, api)),
            new MidtransSandboxClient(), configuration, logger);
    }

    [CloudCodeFunction("GetTopUpCatalog")]
    public async Task<TopUpCatalogResponse> GetTopUpCatalog(IExecutionContext context, IGameApiClient api, string clientPlatform = "") =>
        await (await Operations(context, api, clientPlatform, logger)).GetCatalogAsync(context.PlayerId!);

    [CloudCodeFunction("CreateTopUpOrder")]
    public async Task<TopUpOrderResponse> CreateTopUpOrder(IExecutionContext context, IGameApiClient api,
        string packageId, string requestId, string clientPlatform = "") =>
        await (await Operations(context, api, clientPlatform, logger)).CreateAsync(context.PlayerId!, packageId, requestId);

    [CloudCodeFunction("GetTopUpOrders")]
    public async Task<TopUpOrderResponse[]> GetTopUpOrders(IExecutionContext context, IGameApiClient api, string clientPlatform = "") =>
        await (await Operations(context, api, clientPlatform, logger)).GetOrdersAsync(context.PlayerId!);

    [CloudCodeFunction("CheckTopUpOrder")]
    public async Task<TopUpOrderResponse> CheckTopUpOrder(IExecutionContext context, IGameApiClient api,
        string orderId, string clientPlatform = "") =>
        await (await Operations(context, api, clientPlatform, logger)).CheckAsync(context.PlayerId!, orderId);
}
