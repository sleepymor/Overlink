using System;
using System.Text.RegularExpressions;

namespace Overlink.Net
{
    [Serializable]
    public sealed class TopUpPackage
    {
        public string id;
        public int priceIdr;
        public int baseCredits;
        public int bonusCredits;
        public int totalCredits;
    }

    [Serializable]
    public sealed class TopUpCatalogResponse
    {
        public TopUpPackage[] packages;
        public bool checkoutEnabled;
        public bool sandbox;
    }

    [Serializable]
    public sealed class TopUpOrder
    {
        public string orderId;
        public TopUpPackage package;
        public string currency;
        public string creationState;
        public string paymentState;
        public string fulfillmentState;
        public string checkoutUrl;
        public long createdAt;

        public bool CanOpen => fulfillmentState == "not-ready"
            && (paymentState == "created" || paymentState == "pending")
            && TopUpCheckout.IsSandboxUrl(checkoutUrl);

        public string StatusLabel
        {
            get
            {
                if (fulfillmentState == "needs-review") return "Operator review required";
                if (fulfillmentState == "fulfilled") return "Credits delivered";
                if (paymentState == "paid") return "Paid / awaiting credits";
                if (creationState == "creation-uncertain") return "Checkout verification delayed";
                switch (paymentState)
                {
                    case "pending": return "Payment pending";
                    case "denied": return "Payment denied";
                    case "canceled": return "Payment canceled";
                    case "expired": return "Payment expired";
                    case "reversed": return "Payment reversed / review required";
                    default: return "Awaiting payment";
                }
            }
        }
    }

    public static class TopUpCheckout
    {
        public static bool IsSandboxUrl(string value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort
                && uri.Host == "app.sandbox.midtrans.com" && string.IsNullOrEmpty(uri.UserInfo)
                && string.IsNullOrEmpty(uri.Fragment) && string.IsNullOrEmpty(uri.Query)
                && Regex.IsMatch(uri.AbsolutePath, "^/snap/v[0-9]+/(?:redir|redirection)/[a-zA-Z0-9-]+$");
        }
    }
}
