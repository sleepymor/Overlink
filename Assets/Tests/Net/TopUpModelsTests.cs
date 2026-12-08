using NUnit.Framework;
using UnityEngine;

namespace Overlink.Net.Tests
{
    public sealed class TopUpModelsTests
    {
        [TestCase("https://app.sandbox.midtrans.com/snap/v4/redir/test-token", true)]
        [TestCase("https://app.sandbox.midtrans.com/snap/v3/redirection/071e0c3d-dade-4148-a1b5-296ee8735b79", true)]
        [TestCase("https://app.midtrans.com/snap/v4/redir/test-token", false)]
        [TestCase("http://app.sandbox.midtrans.com/snap/v4/redir/test-token", false)]
        [TestCase("https://app.sandbox.midtrans.com.evil.test/snap/v4/redir/test-token", false)]
        [TestCase("https://user@app.sandbox.midtrans.com/snap/v4/redir/test-token", false)]
        [TestCase("https://app.sandbox.midtrans.com:8443/snap/v4/redir/test-token", false)]
        [TestCase("https://app.sandbox.midtrans.com/snap/v4/redir/token?next=evil", false)]
        [TestCase("https://app.sandbox.midtrans.com/snap/v4/redir/token#test", false)]
        [TestCase("javascript:alert(1)", false)]
        public void CheckoutUrlIsSandboxOnly(string url, bool expected) =>
            Assert.That(TopUpCheckout.IsSandboxUrl(url), Is.EqualTo(expected));

        [Test]
        public void BackendCamelCaseCatalogDecodesWithoutLocalAmounts()
        {
            var catalog = JsonUtility.FromJson<TopUpCatalogResponse>(
                "{\"packages\":[{\"id\":\"sc-315-v1\",\"priceIdr\":75000,\"baseCredits\":300,\"bonusCredits\":15,\"totalCredits\":315}],\"sandbox\":true,\"checkoutEnabled\":false}");
            Assert.That(catalog.packages[0].totalCredits, Is.EqualTo(315));
            Assert.That(catalog.packages[0].priceIdr, Is.EqualTo(75000));
            Assert.That(catalog.checkoutEnabled, Is.False);
        }

        [TestCase("pending", "not-ready", "Payment pending")]
        [TestCase("denied", "not-ready", "Payment denied")]
        [TestCase("canceled", "not-ready", "Payment canceled")]
        [TestCase("expired", "not-ready", "Payment expired")]
        [TestCase("paid", "awaiting-grant", "Paid / awaiting credits")]
        [TestCase("paid", "fulfilled", "Credits delivered")]
        [TestCase("reversed", "needs-review", "Operator review required")]
        public void PaymentStatesAreDistinct(string payment, string fulfillment, string label)
        {
            var order = new TopUpOrder { paymentState = payment, fulfillmentState = fulfillment,
                checkoutUrl = "https://app.sandbox.midtrans.com/snap/v4/redir/token" };
            Assert.That(order.StatusLabel, Is.EqualTo(label));
            if (payment != "pending") Assert.That(order.CanOpen, Is.False);
        }

        [Test]
        public void CreationUncertaintyDoesNotPretendPaymentWasCanceled()
        {
            var order = new TopUpOrder { creationState = "creation-uncertain", paymentState = "created" };
            Assert.That(order.StatusLabel, Is.EqualTo("Checkout verification delayed"));
            Assert.That(order.CanOpen, Is.False);
        }
    }
}
