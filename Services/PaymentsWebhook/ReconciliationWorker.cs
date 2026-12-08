namespace Overlink.PaymentsWebhook;

// Only the scan cursor is transient. Restart begins at zero and rediscovers
// authoritative due times/leases/receipts from Cloud Code, never a local queue.
public sealed class ReconciliationSchedule(IPaymentBackend backend, PaymentServiceOptions options,
    WorkerHealth health, ILogger<ReconciliationSchedule> logger)
{
    private int offset;
    private int failures;
    public async Task<TimeSpan> TickAsync(CancellationToken stoppingToken)
    {
        var attemptUtc = DateTimeOffset.UtcNow;
        try
        {
            if (!options.IsValid)
            {
                logger.LogWarning("payments.config.invalid projectMatch={ProjectMatch} environmentMatch={EnvironmentMatch} keyPresent={KeyPresent} secretPresent={SecretPresent} reconcileSeconds={ReconcileSeconds} reconcileSecondsInRange={ReconcileSecondsInRange}",
                    options.ProjectId == PaymentServiceOptions.ApprovedProject,
                    options.EnvironmentId == PaymentServiceOptions.ApprovedEnvironment,
                    !string.IsNullOrWhiteSpace(options.KeyId),
                    !string.IsNullOrWhiteSpace(options.SecretKey),
                    options.ReconcileSeconds,
                    options.ReconcileSeconds is >= 5 and <= 60);
                throw new BackendUnavailableException("configuration");
            }
            var result = await backend.ReconcileAsync(offset, stoppingToken);
            offset = result.NextAccountOffset;
            health.Succeeded();
            failures = 0;
            foreach (string orderId in result.ReviewOrderIds)
                logger.LogWarning("payments.operator-review-required order={OrderId}", orderId);
        }
        catch (Exception error) when (!stoppingToken.IsCancellationRequested)
        {
            failures = Math.Min(failures + 1, 6);
            // Only locally assigned stages and HTTP status numbers; never log the
            // exception, upstream bodies, credentials, headers or request payloads.
            var failure = error as BackendUnavailableException;
            logger.LogWarning("payments.reconciliation-delayed attemptUtc={AttemptUtc:O} stage={Stage} httpStatus={HttpStatus} retrySeconds={RetrySeconds}",
                attemptUtc, failure?.Stage ?? "unknown", failure?.HttpStatus, Math.Min(300, 5 << failures));
        }
        return TimeSpan.FromSeconds(failures == 0 ? options.ReconcileSeconds : Math.Min(300, 5 << failures));
    }
}

public sealed class ReconciliationWorker(ReconciliationSchedule schedule, TimeProvider time) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
                await Task.Delay(await schedule.TickAsync(stoppingToken), time, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
