using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class MidtransHttpTests
{
    private static Task<SandboxPaymentConfiguration> Configuration() => SandboxPaymentConfiguration.LoadAsync(
        SandboxProvisioningPolicy.ProjectId, SandboxProvisioningPolicy.EnvironmentId, name => Task.FromResult<string?>(name switch
        {
            SandboxPaymentConfiguration.ServerKeySecret => "SB-Mid-server-fixture-key",
            SandboxPaymentConfiguration.SignatureSecretKeySecret => "synthetic-signature-secret",
            SandboxPaymentConfiguration.MerchantIdSecret => "test-merchant",
            SandboxPaymentConfiguration.EnabledSecret => "true",
            SandboxPaymentConfiguration.ReturnUrlSecret => "https://example.invalid/payments/return",
            _ => null
        }));

    [Test]
    public async Task SnapRequestContainsOnlyStoredValuesAndUsesFixedSandboxAddress()
    {
        var handler = new Handler(async request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo("https://app.sandbox.midtrans.com/snap/v1/transactions"));
            Assert.That(request.Headers.Authorization!.Scheme, Is.EqualTo("Basic"));
            Assert.That(Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!)),
                Is.EqualTo("SB-Mid-server-fixture-key:"));
            string body = await request.Content!.ReadAsStringAsync();
            Assert.That(body, Does.Contain(MidtransVerificationTests.Order().OrderId).And.Contain("75000"));
            Assert.That(body, Does.Not.Contain("SB-Mid-server").And.Not.Contain("synthetic-signature-secret")
                .And.Not.Contain("player_id").And.Not.Contain("customer_details"));
            return new(HttpStatusCode.Created) { Content = new StringContent("{\"token\":\"fixture-token\",\"redirect_url\":\"https://app.sandbox.midtrans.com/snap/v4/redir/fixture-token\"}") };
        });
        using var http = new HttpClient(handler);
        Assert.That(await new MidtransSandboxClient(http).CreateCheckoutAsync(MidtransVerificationTests.Order(), await Configuration()), Does.EndWith("fixture-token"));
    }

    [TestCase(HttpStatusCode.OK)]
    [TestCase(HttpStatusCode.NotFound)]
    public async Task Status404DoesNotProveSnapCreationFailed(HttpStatusCode httpStatus)
    {
        var handler = new Handler(request =>
        {
            Assert.That(request.RequestUri!.Host, Is.EqualTo("api.sandbox.midtrans.com"));
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            return Task.FromResult(new HttpResponseMessage(httpStatus) { Content = new StringContent("{\"status_code\":\"404\",\"status_message\":\"Transaction does not exist\"}") });
        });
        using var http = new HttpClient(handler);
        Assert.That(await new MidtransSandboxClient(http).GetStatusAsync(MidtransVerificationTests.Order(), await Configuration()), Is.Null);
    }

    [Test]
    public async Task StatusUsesTransactionHintButVerifierStillRequiresOriginalOrder()
    {
        var order = MidtransVerificationTests.Order();
        order.NotificationTransactionId = "txn-from-authenticated-notification";
        var handler = new Handler(request =>
        {
            Assert.That(request.RequestUri!.AbsolutePath, Does.EndWith("/txn-from-authenticated-notification/status"));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"status_code\":\"200\",\"order_id\":\"different-order\",\"transaction_id\":\"txn-from-authenticated-notification\",\"transaction_status\":\"settlement\"}")
            });
        });
        using var http = new HttpClient(handler);
        var status = await new MidtransSandboxClient(http).GetStatusAsync(order, await Configuration());
        Assert.Throws<InvalidOperationException>(() => MidtransVerification.VerifyStatus(order, status!, "test-merchant"));
    }

    [TestCase(HttpStatusCode.Unauthorized)]
    [TestCase(HttpStatusCode.Redirect)]
    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    public async Task UpstreamFailuresDoNotExposeResponsePayload(HttpStatusCode code)
    {
        using var http = new HttpClient(new Handler(_ => Task.FromResult(new HttpResponseMessage(code)
            { Content = new StringContent("sensitive-upstream-content") })));
        var configuration = await Configuration();
        var error = Assert.ThrowsAsync<InvalidOperationException>(() => new MidtransSandboxClient(http).GetStatusAsync(MidtransVerificationTests.Order(), configuration));
        Assert.That(error!.Message, Does.Not.Contain("sensitive-upstream-content").And.Not.Contain(configuration.ServerKey));
    }

    private sealed class Handler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> send;
        public Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) => this.send = send;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
