using System;
using System.Threading.Tasks;
using Overlink.Net;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Overlink.UI
{
    public sealed class TopUpController : MonoBehaviour
    {
        [Serializable]
        public sealed class PackageTile
        {
            public Button select;
            public TMP_Text price, breakdown, total;
        }
        [Serializable]
        public sealed class OrderRow
        {
            public Button select;
            public TMP_Text label;
        }

        public PackageTile[] packages;
        public OrderRow[] orders;
        public TMP_Text balance, status, emptyOrders, confirmationText, selectedOrder;
        public Button back, retry, openPayment, checkStatus, retryCheckout, confirm, cancel;
        public GameObject confirmation;
        public CanvasGroup mainContent;

        TopUpService service;
        CloudPlayerDataService cloud;
        AccountManager account;
        TopUpPackage selectedPackage;
        string confirmingPlayer;
        string selectedOrderId;
        GameObject previousFocus;
        int uiGeneration;

        void Start()
        {
            account = AccountManager.Instance;
            cloud = CloudPlayerDataService.EnsureInstance();
            service = new TopUpService(account);
            service.Changed += Render;
            cloud.StateChanged += OnState;
            if (account != null) account.AccountChanged += OnAccountChanged;
            for (int i = 0; i < packages.Length; i++)
            {
                int index = i;
                packages[i].select.onClick.AddListener(() => ShowConfirmation(index));
            }
            for (int i = 0; i < orders.Length; i++)
            {
                int index = i;
                orders[i].select.onClick.AddListener(() => SelectOrder(index));
            }
            back.onClick.AddListener(() => SceneLoader.Return(SceneIndex.Gacha));
            retry.onClick.AddListener(Reload);
            cancel.onClick.AddListener(DismissConfirmation);
            confirm.onClick.AddListener(ConfirmPurchase);
            openPayment.onClick.AddListener(() =>
            {
                if (!service.OpenPayment(selectedOrderId)) status.text = "No eligible Sandbox checkout. Check status first.";
                else status.text = "Sandbox opened. Return here and check status; closing the browser does not cancel payment.";
            });
            checkStatus.onClick.AddListener(() => Run(() => service.CheckAsync(selectedOrderId)));
            retryCheckout.onClick.AddListener(() =>
            {
                var order = FindSelectedOrder();
                if (order != null) Run(() => service.CreateAsync(order.package.id));
            });
            confirmation.SetActive(false);
            Render();
            back.Select();
            Reload();
        }

        void OnState(CloudPlayerState _) => Render();
        void OnAccountChanged(AccountKind _)
        {
            uiGeneration++;
            selectedOrderId = null;
            DismissConfirmation();
            balance.text = "—";
            status.text = "Account changed. Reload to view this account's Sandbox catalog and orders.";
            Render();
            back.Select();
        }

        public void Reload() => Run(service.ReloadAsync);

        async void Run(Func<Task> action)
        {
            int epoch = uiGeneration;
            status.text = "Contacting authoritative Sandbox backend…";
            try
            {
                await action();
                if (this == null || epoch != uiGeneration) return;
                status.text = service.Catalog == null ? "Catalog unavailable. Sign in and retry."
                    : service.Catalog.checkoutEnabled ? "" : "Checkout is currently disabled.";
            }
            catch (Exception)
            {
                if (this == null || epoch != uiGeneration) return;
                // Never display SDK exception/customer payloads or simulate a grant.
                status.text = string.IsNullOrEmpty(service.PlayerId) ? "Sign in to view cloud balance and use Sandbox payments."
                    : "Sandbox request could not be confirmed. Retry safely; your balance has not been changed locally.";
            }
            if (this != null && epoch == uiGeneration) Render();
        }

        public void ShowConfirmation(int index)
        {
            if (service.IsBusy || service.Catalog == null || !service.Catalog.checkoutEnabled
                || index < 0 || index >= service.Catalog.packages.Length) return;
            selectedPackage = service.Catalog.packages[index];
            confirmingPlayer = service.PlayerId;
            if (string.IsNullOrEmpty(confirmingPlayer)) return;
            previousFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            confirmationText.text = "MIDTRANS SANDBOX / NO REAL MONEY\n\n"
                + "Receiving account: " + confirmingPlayer + "\n\n"
                + "Rp" + selectedPackage.priceIdr.ToString("N0") + " IDR\n"
                + selectedPackage.baseCredits.ToString("N0") + " base + " + selectedPackage.bonusCredits.ToString("N0")
                + " bonus\n<color=#29DFF2>" + selectedPackage.totalCredits.ToString("N0") + " SIGNAL CREDITS</color>\n\n"
                + "Credits arrive only after server verification. No packs, Data Fragments or loyalty progress are included.";
            mainContent.interactable = false;
            mainContent.blocksRaycasts = false;
            confirmation.SetActive(true);
            cancel.Select();
        }

        public void DismissConfirmation()
        {
            confirmation.SetActive(false);
            mainContent.interactable = true;
            mainContent.blocksRaycasts = true;
            selectedPackage = null;
            confirmingPlayer = null;
            if (previousFocus != null && previousFocus.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousFocus);
        }

        void ConfirmPurchase()
        {
            var package = selectedPackage;
            bool current = package != null && confirmingPlayer == service.PlayerId && !string.IsNullOrEmpty(confirmingPlayer);
            DismissConfirmation();
            if (current) Run(() => service.CreateAsync(package.id));
        }

        void SelectOrder(int index)
        {
            if (index >= service.Orders.Length) return;
            selectedOrderId = service.Orders[index].orderId;
            Render();
        }

        TopUpOrder FindSelectedOrder() => Array.Find(service.Orders, x => x?.orderId == selectedOrderId);

        void Render()
        {
            if (service == null) return;
            bool signedIn = !string.IsNullOrEmpty(service.PlayerId);
            bool busy = service.IsBusy;
            // Cleared on identity changes, refreshed from GetState only; no browser callback adds credits.
            if (service.Catalog != null && signedIn) balance.text = cloud.State?.signalCredits.ToString("N0") ?? "—";
            else balance.text = "—";
            for (int i = 0; i < packages.Length; i++)
            {
                bool available = service.Catalog != null && i < service.Catalog.packages.Length;
                packages[i].select.interactable = available && signedIn && !busy && service.Catalog.checkoutEnabled;
                if (!available) continue;
                var p = service.Catalog.packages[i];
                packages[i].price.text = "Rp" + p.priceIdr.ToString("N0") + " IDR";
                packages[i].total.text = p.totalCredits.ToString("N0");
                packages[i].breakdown.text = p.baseCredits.ToString("N0") + " BASE  +  " + p.bonusCredits.ToString("N0") + " BONUS";
            }
            if (FindSelectedOrder() == null && service.Orders.Length > 0) selectedOrderId = service.Orders[0].orderId;
            for (int i = 0; i < orders.Length; i++)
            {
                bool visible = i < service.Orders.Length;
                orders[i].select.gameObject.SetActive(visible);
                orders[i].select.interactable = !busy;
                if (!visible) continue;
                var order = service.Orders[i];
                orders[i].label.text = order.package.totalCredits.ToString("N0") + " SC / Rp" + order.package.priceIdr.ToString("N0")
                    + "\n" + order.StatusLabel + (order.orderId == selectedOrderId ? "  <" : "");
            }
            if (orders.Length > 0 && orders[0].select.transform.parent is RectTransform list)
                list.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(254, service.Orders.Length * 68));
            emptyOrders.gameObject.SetActive(service.Orders.Length == 0);
            var selected = FindSelectedOrder();
            selectedOrder.text = selected == null ? "SELECT AN ORDER" : selected.StatusLabel;
            openPayment.interactable = !busy && selected != null && selected.CanOpen;
            checkStatus.interactable = !busy && signedIn && selected != null;
            retryCheckout.interactable = !busy && signedIn && selected != null && service.Catalog?.checkoutEnabled == true
                && string.IsNullOrEmpty(selected.checkoutUrl) && selected.paymentState == "created";
            retry.interactable = !busy;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (confirmation.activeSelf) DismissConfirmation();
                else SceneLoader.Return(SceneIndex.Gacha);
            }
        }

        void OnDestroy()
        {
            uiGeneration++;
            if (service != null) { service.Changed -= Render; service.Dispose(); }
            if (cloud != null) cloud.StateChanged -= OnState;
            if (account != null) account.AccountChanged -= OnAccountChanged;
        }
    }
}
