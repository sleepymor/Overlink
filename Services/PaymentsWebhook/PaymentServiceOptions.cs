namespace Overlink.PaymentsWebhook;

public sealed class PaymentServiceOptions
{
    public const string ApprovedProject = "467bcece-28d8-4091-9b3c-8138c7a02dca";
    public const string ApprovedEnvironment = "ff807509-790a-4ab0-90aa-0b2a9aac70dc";
    public string ProjectId { get; set; } = "";
    public string EnvironmentId { get; set; } = "";
    public string KeyId { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public int ReconcileSeconds { get; set; } = 5;

    public bool IsValid => ProjectId == ApprovedProject && EnvironmentId == ApprovedEnvironment
        && !string.IsNullOrWhiteSpace(KeyId) && !string.IsNullOrWhiteSpace(SecretKey)
        && ReconcileSeconds is >= 5 and <= 60;
    // Intentionally no record/ToString override: never render credential properties.
}

public sealed class WorkerHealth(TimeProvider time)
{
    private long lastSuccess;
    private int hasSucceeded;
    public void Succeeded()
    {
        Interlocked.Exchange(ref lastSuccess, time.GetTimestamp());
        Volatile.Write(ref hasSucceeded, 1);
    }
    public bool IsReady => Volatile.Read(ref hasSucceeded) == 1
        && time.GetElapsedTime(Interlocked.Read(ref lastSuccess)) < TimeSpan.FromSeconds(120);
}
