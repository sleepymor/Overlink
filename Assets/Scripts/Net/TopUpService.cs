using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudCode;
using UnityEngine;

namespace Overlink.Net
{
    /// <summary>Account-scoped payment gateway. No local grant and no browser-result trust.</summary>
    public sealed class TopUpService : IDisposable
    {
        readonly AccountManager account;
        int generation;
        bool disposed;
        public TopUpCatalogResponse Catalog { get; private set; }
        public TopUpOrder[] Orders { get; private set; } = Array.Empty<TopUpOrder>();
        public bool IsBusy { get; private set; }
        public event Action Changed;

        public TopUpService(AccountManager account)
        {
            this.account = account;
            if (account != null) account.AccountChanged += OnAccountChanged;
        }

        public string PlayerId => account != null && account.IsSignedIn ? account.PlayerId : "";
        void OnAccountChanged(AccountKind _)
        {
            generation++;
            Catalog = null;
            Orders = Array.Empty<TopUpOrder>();
            Changed?.Invoke();
        }

        bool Current(int epoch, string player) => !disposed && generation == epoch
            && !string.IsNullOrEmpty(player) && PlayerId == player;

        async Task RunAsync(Func<int, string, Task> action)
        {
            if (disposed) throw new ObjectDisposedException(nameof(TopUpService));
            if (IsBusy) throw new InvalidOperationException("A payment request is already running.");
            string player = PlayerId;
            if (string.IsNullOrEmpty(player)) throw new InvalidOperationException("Sign in to use Sandbox payments.");
            int epoch = generation;
            IsBusy = true;
            Changed?.Invoke();
            try { await action(epoch, player); }
            finally { IsBusy = false; if (!disposed) Changed?.Invoke(); }
        }

        public Task ReloadAsync() => RunAsync(async (epoch, player) =>
        {
            Catalog = null;
            var catalog = await Call<TopUpCatalogResponse>("GetTopUpCatalog");
            if (!Current(epoch, player)) return;
            ValidateCatalog(catalog);
            var orders = await Call<TopUpOrder[]>("GetTopUpOrders");
            if (!Current(epoch, player)) return;
            await CloudPlayerDataService.EnsureInstance().RefreshForPaymentsAsync(() => Current(epoch, player));
            if (!Current(epoch, player)) return;
            Catalog = catalog;
            Orders = orders ?? Array.Empty<TopUpOrder>();
            foreach (var order in Orders) ClearCompletedRequest(player, order);
        });

        public Task CreateAsync(string packageId) => RunAsync(async (epoch, player) =>
        {
            if (Catalog == null || !Catalog.sandbox || !Catalog.checkoutEnabled)
                throw new InvalidOperationException("Sandbox checkout is disabled.");
            // Persist BEFORE sending. Failed/lost responses reuse this UUID across scene/app restarts.
            string key = "Overlink.SandboxTopUp.Request." + player + "." + packageId;
            string request = PlayerPrefs.GetString(key, "");
            if (!Guid.TryParseExact(request, "D", out var parsed) || parsed == Guid.Empty)
            {
                request = Guid.NewGuid().ToString("D");
                PlayerPrefs.SetString(key, request);
                PlayerPrefs.Save();
            }
            var order = await Call<TopUpOrder>("CreateTopUpOrder", new Dictionary<string, object>
            {
                { "packageId", packageId }, { "requestId", request }
            });
            if (!Current(epoch, player)) return;
            if (order == null || order.package?.id != packageId || string.IsNullOrEmpty(order.orderId))
                throw new InvalidOperationException("Checkout response could not be verified. Retry the same package.");
            Upsert(order);
            // Keep the request until a definitive terminal state, including after a successful Snap response.
            ClearCompletedRequest(player, order);
        });

        public Task CheckAsync(string orderId) => RunAsync(async (epoch, player) =>
        {
            var order = await Call<TopUpOrder>("CheckTopUpOrder", new Dictionary<string, object> { { "orderId", orderId } });
            if (!Current(epoch, player)) return;
            if (order == null || order.orderId != orderId) throw new InvalidOperationException("No matching order response.");
            Upsert(order);
            ClearCompletedRequest(player, order);
            await CloudPlayerDataService.EnsureInstance().RefreshForPaymentsAsync(() => Current(epoch, player));
        });

        public bool OpenPayment(string orderId)
        {
            if (disposed || string.IsNullOrEmpty(PlayerId)) return false;
            var order = Array.Find(Orders, x => x != null && x.orderId == orderId);
            if (order == null || !order.CanOpen) return false;
            // Explicit button activation, never an async continuation: WebGL popup-safe retry.
            Application.OpenURL(order.checkoutUrl);
            return true;
        }

        void Upsert(TopUpOrder order)
        {
            var values = new List<TopUpOrder>(Orders);
            values.RemoveAll(x => x == null || x.orderId == order.orderId);
            values.Insert(0, order);
            Orders = values.ToArray();
        }

        static void ClearCompletedRequest(string player, TopUpOrder order)
        {
            string key = "Overlink.SandboxTopUp.Request." + player + "." + order.package.id;
            if (!Guid.TryParseExact(PlayerPrefs.GetString(key, ""), "D", out var request)
                || !order.orderId.EndsWith("_" + request.ToString("N"), StringComparison.Ordinal)) return;
            if (order.fulfillmentState == "fulfilled" || order.paymentState == "denied"
                || order.paymentState == "canceled" || order.paymentState == "expired")
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        public static void ValidateCatalog(TopUpCatalogResponse value)
        {
            if (value == null || !value.sandbox || value.packages == null || value.packages.Length != 6)
                throw new InvalidOperationException("Sandbox catalog is unavailable.");
            var ids = new HashSet<string>();
            foreach (var p in value.packages)
                if (p == null || string.IsNullOrEmpty(p.id) || !ids.Add(p.id) || p.priceIdr <= 0
                    || p.baseCredits <= 0 || p.bonusCredits < 0 || (long)p.baseCredits + p.bonusCredits != p.totalCredits)
                    throw new InvalidOperationException("Sandbox catalog is invalid.");
        }

        static Task<T> Call<T>(string endpoint, Dictionary<string, object> args = null)
        {
            args = args ?? new Dictionary<string, object>();
            args["clientPlatform"] = VerifiedEmailRouting.ClientPlatform(VerifiedEmailRouting.IsWebGlBuild);
            return CloudCodeService.Instance.CallModuleEndpointAsync<T>(CloudPlayerDataService.ModuleName, endpoint, args);
        }

        public void Dispose()
        {
            disposed = true;
            generation++;
            if (account != null) account.AccountChanged -= OnAccountChanged;
        }
    }
}
