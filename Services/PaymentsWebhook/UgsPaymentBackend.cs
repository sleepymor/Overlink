using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Overlink.PaymentsWebhook;

public sealed record ReconciliationResult(int NextAccountOffset, int InspectedAccounts, int ProcessedOrders, string[] ReviewOrderIds);

public interface IPaymentBackend
{
    Task<bool> AcceptAsync(string payload, CancellationToken cancellationToken);
    Task<ReconciliationResult> ReconcileAsync(int offset, CancellationToken cancellationToken);
}

public sealed class BackendUnavailableException : Exception
{
    public string Stage { get; }
    public int? HttpStatus { get; }
    public BackendUnavailableException() : this("unknown") { }
    internal BackendUnavailableException(string stage, int? httpStatus = null) : base("Payment backend unavailable.")
    { Stage = stage; HttpStatus = httpStatus; }
}

public sealed class UgsPaymentBackend : IPaymentBackend, IDisposable
{
    private const int MaxBytes = 128 * 1024;
    private readonly PaymentServiceOptions options;
    private readonly HttpClient http;
    private readonly SemaphoreSlim tokenGate = new(1, 1);
    private string token = "";
    private DateTimeOffset refreshAt;

    public UgsPaymentBackend(PaymentServiceOptions options) : this(options,
        new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(55) }) { }

    public UgsPaymentBackend(PaymentServiceOptions options, HttpClient http)
    { this.options = options; this.http = http; }

    public async Task<bool> AcceptAsync(string payload, CancellationToken cancellationToken) =>
        (await InvokeAsync("AcceptMidtransNotification", new { payload }, cancellationToken)).ValueKind == JsonValueKind.True;

    public async Task<ReconciliationResult> ReconcileAsync(int offset, CancellationToken cancellationToken)
    {
        var output = await InvokeAsync("ReconcileTopUpOrders", new { accountOffset = offset }, cancellationToken);
        try
        {
            var result = output.Deserialize<ReconciliationResult>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (result == null || result.NextAccountOffset < 0 || result.InspectedAccounts is < 0 or > 1
                || result.ProcessedOrders is < 0 or > 2 || result.ReviewOrderIds == null || result.ReviewOrderIds.Length > 2
                || result.ReviewOrderIds.Any(x => !System.Text.RegularExpressions.Regex.IsMatch(x,
                    "^ols_[0-9a-f]{12}_[0-9a-f]{32}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)))
                throw new BackendUnavailableException();
            return result;
        }
        catch (JsonException) { throw new BackendUnavailableException(); }
    }

    private async Task<JsonElement> InvokeAsync(string function, object parameters, CancellationToken cancellationToken)
    {
        if (!options.IsValid) throw new BackendUnavailableException("configuration");
        string bearer = await TokenAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://cloud-code.services.api.unity.com/v1/projects/{options.ProjectId}/modules/OverlinkProgression/{function}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        request.Headers.Add("UnityEnvironment", options.EnvironmentId);
        request.Content = new StringContent(JsonSerializer.Serialize(new { @params = parameters }), Encoding.UTF8, "application/json");
        var document = await SendAsync(request, "cloud-code", cancellationToken);
        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("output", out var output)) throw new BackendUnavailableException("cloud-code");
            return output.Clone();
        }
    }

    private async Task<string> TokenAsync(CancellationToken cancellationToken)
    {
        await tokenGate.WaitAsync(cancellationToken);
        try
        {
            if (token.Length > 0 && DateTimeOffset.UtcNow < refreshAt) return token;
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://services.api.unity.com/auth/v2/token-exchange?projectId={options.ProjectId}&environmentId={options.EnvironmentId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes(options.KeyId + ":" + options.SecretKey)));
            // Omitting scopes includes every assigned permission and can exceed UGS's
            // 200-permission cap. Request only the documented project-read scope
            // granted by this worker's existing Unity Project Viewer assignment.
            // Cloud Code runtime invocation declares no additional permission scopes.
            request.Content = new StringContent("{\"scopes\":[\"unity.projects.get\"]}", Encoding.UTF8, "application/json");
            using var response = await SendAsync(request, "token-exchange", cancellationToken);
            if (response.RootElement.ValueKind != JsonValueKind.Object
                || !response.RootElement.TryGetProperty("accessToken", out var value) || value.ValueKind != JsonValueKind.String)
                throw new BackendUnavailableException("token-exchange");
            string next = value.GetString() ?? "";
            if (next.Length < 20 || next.Length > 16384) throw new BackendUnavailableException("token-exchange");
            token = next;
            // UGS documents a one-hour TTL. Refresh early; do not decode claims to
            // establish trust or forward tokens to any caller-controlled address.
            refreshAt = DateTimeOffset.UtcNow.AddMinutes(45);
            return token;
        }
        finally { tokenGate.Release(); }
    }

    private async Task<JsonDocument> SendAsync(HttpRequestMessage request, string stage, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(55));
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw new BackendUnavailableException(stage, (int)response.StatusCode);
            if (response.Content.Headers.ContentLength > MaxBytes)
                throw new BackendUnavailableException(stage, (int)response.StatusCode);
            await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var output = new MemoryStream();
            var buffer = new byte[4096];
            int read;
            while ((read = await input.ReadAsync(buffer, timeout.Token)) > 0)
            {
                if (output.Length + read > MaxBytes) throw new BackendUnavailableException(stage);
                output.Write(buffer, 0, read);
            }
            return JsonDocument.Parse(output.ToArray(), new JsonDocumentOptions { MaxDepth = 32 });
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or OperationCanceledException)
        { throw new BackendUnavailableException(stage); }
    }

    public void Dispose() { http.Dispose(); tokenGate.Dispose(); }
}
