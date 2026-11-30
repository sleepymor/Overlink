using NUnit.Framework;

namespace Overlink.Net.Tests
{
    /// <summary>
    /// The login flow's email routing decisions. These pin the rules that decide whether the code step is
    /// skipped (WebGL only) and when a Google player's verified address replaces the typed one.
    /// </summary>
    public class VerifiedEmailRoutingTests
    {
        [Test]
        public void ClientPlatform_ReportsWebGlOnlyForWebGlBuilds()
        {
            Assert.AreEqual("webgl", VerifiedEmailRouting.ClientPlatform(true));
            Assert.AreEqual("desktop", VerifiedEmailRouting.ClientPlatform(false));
        }

        [Test]
        public void SkipsEmailCode_OnlyForWebGl()
        {
            Assert.IsTrue(VerifiedEmailRouting.SkipsEmailCode(true));
            Assert.IsFalse(VerifiedEmailRouting.SkipsEmailCode(false));
        }

        [Test]
        public void VerifiedGoogleEmail_ReturnsServerAddressForVerifiedGoogleAccount()
        {
            var state = new EmailVerificationState { verified = true, email = "player@example.com" };

            Assert.AreEqual("player@example.com",
                VerifiedEmailRouting.VerifiedGoogleEmail(AccountKind.Google, state));
        }

        [Test]
        public void VerifiedGoogleEmail_NullWhenNotVerified()
        {
            var state = new EmailVerificationState { verified = false, email = "player@example.com" };

            Assert.IsNull(VerifiedEmailRouting.VerifiedGoogleEmail(AccountKind.Google, state));
        }

        [Test]
        public void VerifiedGoogleEmail_NullWhenNoRecord()
        {
            Assert.IsNull(VerifiedEmailRouting.VerifiedGoogleEmail(AccountKind.Google, null));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void VerifiedGoogleEmail_NullWhenAddressBlank(string email)
        {
            var state = new EmailVerificationState { verified = true, email = email };

            Assert.IsNull(VerifiedEmailRouting.VerifiedGoogleEmail(AccountKind.Google, state));
        }

        [TestCase(AccountKind.UsernamePassword)]
        [TestCase(AccountKind.SignedOut)]
        public void VerifiedGoogleEmail_NullForNonGoogleAccounts(AccountKind kind)
        {
            var state = new EmailVerificationState { verified = true, email = "player@example.com" };

            Assert.IsNull(VerifiedEmailRouting.VerifiedGoogleEmail(kind, state));
        }
    }
}
