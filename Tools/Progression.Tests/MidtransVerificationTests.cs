using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class MidtransVerificationTests
{
    private const string Key = "synthetic-signature-secret";

    internal static PaymentOrder Order(string route = "abcdef012345", string suffix = "11111111111111111111111111111111") => new()
    {
        OrderId = "ols_" + route + "_" + suffix, RequestId = suffix,
        ProjectId = SandboxProvisioningPolicy.ProjectId, EnvironmentId = SandboxProvisioningPolicy.EnvironmentId,
        MerchantId = "test-merchant", Package = TopUpCatalog.Get("sc-315-v1")
    };

    private static string Fixture(string status = "settlement", string fraud = "accept", string type = "credit_card",
        string amount = "75000.00", string merchant = "test-merchant", string currency = "IDR", string transaction = "txn-1",
        string? order = null) => JsonSerializer.Serialize(new
        {
            order_id = order ?? Order().OrderId, status_code = "200", gross_amount = amount,
            merchant_id = merchant, currency, transaction_id = transaction,
            transaction_status = status, fraud_status = fraud, payment_type = type,
            // Synthetic fixtures intentionally contain no customer or card data.
            signature_key = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(
                (order ?? Order().OrderId) + "200" + amount + Key))).ToLowerInvariant()
        });

    [TestCase("75000")]
    [TestCase("75000.0")]
    [TestCase("75000.00")]
    public void SignatureUsesExactRawAmountWhileVerificationUsesDecimal(string amount)
    {
        var message = MidtransMessage.Parse(Fixture(amount: amount));
        Assert.DoesNotThrow(() => MidtransVerification.RequireSignature(message, Key));
        Assert.That(MidtransVerification.VerifyStatus(Order(), message, "test-merchant").Qualifies, Is.True);
        if (amount != "75000.00")
        {
            string changed = Fixture(amount: amount).Replace("\"gross_amount\":\"" + amount + "\"", "\"gross_amount\":\"75000.00\"");
            Assert.Throws<InvalidOperationException>(() => MidtransVerification.RequireSignature(MidtransMessage.Parse(changed), Key));
        }
    }

    [TestCase("settlement", "", "bank_transfer", true, "paid")]
    [TestCase("capture", "accept", "credit_card", true, "paid")]
    [TestCase("capture", "challenge", "credit_card", false, "pending")]
    [TestCase("capture", "deny", "credit_card", false, "pending")]
    [TestCase("capture", "", "credit_card", false, "pending")]
    [TestCase("capture", "accept", "gopay", false, "pending")]
    [TestCase("authorize", "accept", "credit_card", false, "pending")]
    [TestCase("pending", "accept", "gopay", false, "pending")]
    [TestCase("deny", "deny", "credit_card", false, "denied")]
    [TestCase("cancel", "", "bank_transfer", false, "canceled")]
    [TestCase("expire", "", "bank_transfer", false, "expired")]
    [TestCase("refund", "accept", "credit_card", false, "reversed")]
    [TestCase("partial_refund", "accept", "credit_card", false, "reversed")]
    [TestCase("chargeback", "accept", "credit_card", false, "reversed")]
    [TestCase("partial_chargeback", "accept", "credit_card", false, "reversed")]
    [TestCase("future-status", "accept", "credit_card", false, "verification-delayed")]
    public void QualifiesOnlyExpectedStates(string status, string fraud, string type, bool qualifies, string state)
    {
        var result = MidtransVerification.VerifyStatus(Order(), MidtransMessage.Parse(Fixture(status, fraud, type)), "test-merchant");
        Assert.That(result.Qualifies, Is.EqualTo(qualifies));
        Assert.That(result.PaymentState, Is.EqualTo(state));
        Assert.That(result.Reversal, Is.EqualTo(state == "reversed"));
    }

    [TestCase("74999.99")]
    [TestCase("75000.01")]
    [TestCase("75,000.00")]
    [TestCase("7.5e4")]
    [TestCase(" 75000.00")]
    [TestCase("+75000.00")]
    [TestCase("-75000.00")]
    [TestCase("NaN")]
    [TestCase("")]
    public void InvalidOrMismatchedAmountRejected(string amount) => Assert.Throws<InvalidOperationException>(() =>
        MidtransVerification.VerifyStatus(Order(), MidtransMessage.Parse(Fixture(amount: amount)), "test-merchant"));

    [Test]
    public void MerchantCurrencyOrderTransactionAndEnvironmentCannotBeOverridden()
    {
        foreach (string fixture in new[] { Fixture(merchant: "wrong"), Fixture(currency: "USD"), Fixture(order: "wrong"), Fixture(transaction: "") })
            Assert.Throws<InvalidOperationException>(() => MidtransVerification.VerifyStatus(Order(), MidtransMessage.Parse(fixture), "test-merchant"));
        var order = Order();
        order.TransactionId = "other-transaction";
        Assert.Throws<InvalidOperationException>(() => MidtransVerification.VerifyStatus(order, MidtransMessage.Parse(Fixture()), "test-merchant"));
        order.TransactionId = "";
        order.EnvironmentId = "production";
        Assert.Throws<InvalidOperationException>(() => MidtransVerification.VerifyStatus(order, MidtransMessage.Parse(Fixture()), "test-merchant"));
    }

    [Test]
    public void SignatureTamperingAndWrongKeyFailWithoutEchoingSecrets()
    {
        var message = MidtransMessage.Parse(Fixture());
        var error = Assert.Throws<InvalidOperationException>(() => MidtransVerification.RequireSignature(message, "wrong-key"));
        Assert.That(error!.Message, Does.Not.Contain("wrong-key"));
        Assert.Throws<InvalidOperationException>(() => MidtransVerification.RequireSignature(MidtransMessage.Parse(
            Fixture().Replace(message.Signature, new string('0', 128))), Key));
        Assert.Throws<InvalidOperationException>(() => MidtransVerification.RequireSignature(MidtransMessage.Parse(
            Fixture().Replace(message.Signature, new string('z', 128))), Key));
    }

    [TestCase("{\"order_id\":\"a\",\"order_id\":\"b\"}")]
    [TestCase("{\"gross_amount\":75000}")]
    [TestCase("not json")]
    [TestCase("[]")]
    public void MalformedOrAmbiguousJsonRejected(string json) => Assert.Throws<InvalidOperationException>(() => MidtransMessage.Parse(json));

    [TestCase("https://app.sandbox.midtrans.com/snap/v4/redir/fixture-token", true)]
    [TestCase("https://app.sandbox.midtrans.com/snap/v3/redirection/071e0c3d-dade-4148-a1b5-296ee8735b79", true)]
    [TestCase("https://app.midtrans.com/snap/v4/redir/fixture-token", false)]
    [TestCase("http://app.sandbox.midtrans.com/snap/v4/redir/fixture-token", false)]
    [TestCase("https://app.sandbox.midtrans.com.evil.invalid/snap/v4/redir/token", false)]
    [TestCase("https://app.sandbox.midtrans.com:444/snap/v4/redir/token", false)]
    [TestCase("https://user:pass@app.sandbox.midtrans.com/snap/v4/redir/token", false)]
    [TestCase("https://app.sandbox.midtrans.com/snap/v4/redir/token?next=elsewhere", false)]
    [TestCase("https://app.sandbox.midtrans.com/other", false)]
    public void CheckoutValidationRestrictsHostAndPath(string url, bool valid) =>
        Assert.That(MidtransSandboxClient.IsCheckoutUrl(url), Is.EqualTo(valid));
}
