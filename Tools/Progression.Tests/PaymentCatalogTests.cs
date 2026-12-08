using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using OverlinkProgression;

namespace Overlink.Progression.Tests;

public sealed class PaymentCatalogTests
{
    [Test]
    public void CatalogMatchesExactlyApprovedPackages()
    {
        Assert.That(TopUpCatalog.All.Select(x => (x.PriceIdr, x.BaseCredits, x.BonusCredits, x.TotalCredits)), Is.EqualTo(new[]
        {
            (15000, 60, 0, 60), (75000, 300, 15, 315), (150000, 600, 60, 660),
            (300000, 1200, 180, 1380), (750000, 3000, 600, 3600), (1500000, 6000, 1500, 7500)
        }));
        Assert.That(TopUpCatalog.All.Select(x => x.Id).Distinct().Count(), Is.EqualTo(6));
        foreach (var package in TopUpCatalog.All) Assert.That(TopUpCatalog.Get(package.Id), Is.EqualTo(package));
    }

    [TestCase("fragments")]
    [TestCase("sc-unknown")]
    [TestCase("")]
    public void RejectsUnknownPackage(string id) => Assert.Throws<InvalidOperationException>(() => TopUpCatalog.Get(id));

    [TestCase(SandboxPaymentConfiguration.ServerKeySecret)]
    [TestCase(SandboxPaymentConfiguration.SignatureSecretKeySecret)]
    [TestCase(SandboxPaymentConfiguration.MerchantIdSecret)]
    [TestCase(SandboxPaymentConfiguration.EnabledSecret)]
    [TestCase(SandboxPaymentConfiguration.ReturnUrlSecret)]
    public void MissingRequiredConfigurationFailsClosed(string missing)
    {
        var values = Configuration();
        values.Remove(missing);
        Assert.ThrowsAsync<InvalidOperationException>(() => Load(values));
    }

    [Test]
    public void WrongEnvironmentNeverReadsSecrets()
    {
        bool read = false;
        Assert.ThrowsAsync<InvalidOperationException>(() => SandboxPaymentConfiguration.LoadAsync(
            SandboxProvisioningPolicy.ProjectId, "production", _ => { read = true; return Task.FromResult<string?>("secret"); }));
        Assert.That(read, Is.False);
    }

    [Test]
    public async Task DisablingNewCheckoutDoesNotDisableConfigurationForExistingFulfillment()
    {
        var values = Configuration();
        values[SandboxPaymentConfiguration.EnabledSecret] = "false";
        var configuration = await Load(values);
        Assert.That(configuration.CheckoutEnabled, Is.False);
        Assert.Throws<InvalidOperationException>(() => configuration.RequireCheckoutEnabled());
        Assert.That(configuration.ServerKey, Is.EqualTo("SB-Mid-server-test-fixture-not-a-key"));
        Assert.That(configuration.ToString(), Does.Not.Contain(configuration.ServerKey));
        Assert.That(configuration.SignatureSecretKey, Is.EqualTo("synthetic-signature-secret"));
        Assert.That(configuration.ToString(), Does.Not.Contain(configuration.SignatureSecretKey));
    }

    [TestCase("http://example.invalid/payments/return")]
    [TestCase("https://user:password@example.invalid/payments/return")]
    [TestCase("https://example.invalid/payments/return?secret=value")]
    public void InvalidReturnUrlIsRejected(string url)
    {
        var values = Configuration();
        values[SandboxPaymentConfiguration.ReturnUrlSecret] = url;
        Assert.ThrowsAsync<InvalidOperationException>(() => Load(values));
    }

    [Test]
    public void NonSandboxKeyIsRejected()
    {
        var values = Configuration();
        values[SandboxPaymentConfiguration.ServerKeySecret] = "Mid-server-test-fixture-not-a-key";
        Assert.ThrowsAsync<InvalidOperationException>(() => Load(values));
    }

    private static Dictionary<string, string> Configuration() => new()
    {
        [SandboxPaymentConfiguration.ServerKeySecret] = "SB-Mid-server-test-fixture-not-a-key",
        [SandboxPaymentConfiguration.SignatureSecretKeySecret] = "synthetic-signature-secret",
        [SandboxPaymentConfiguration.MerchantIdSecret] = "test-merchant",
        [SandboxPaymentConfiguration.EnabledSecret] = "true",
        [SandboxPaymentConfiguration.ReturnUrlSecret] = "https://example.invalid/payments/return"
    };

    [TestCase("")]
    [TestCase("   ")]
    public void EmptySignatureSecretFailsClosedEvenWhenCheckoutDisabled(string signatureSecret)
    {
        var values = Configuration();
        values[SandboxPaymentConfiguration.SignatureSecretKeySecret] = signatureSecret;
        values[SandboxPaymentConfiguration.EnabledSecret] = "false";
        Assert.ThrowsAsync<InvalidOperationException>(() => Load(values));
    }

    private static Task<SandboxPaymentConfiguration> Load(Dictionary<string, string> values) =>
        SandboxPaymentConfiguration.LoadAsync(SandboxProvisioningPolicy.ProjectId, SandboxProvisioningPolicy.EnvironmentId,
            name => Task.FromResult(values.TryGetValue(name, out string? value) ? value : null));
}
