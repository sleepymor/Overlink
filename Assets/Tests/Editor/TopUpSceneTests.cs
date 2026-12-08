using System.Linq;
using NUnit.Framework;
using Overlink.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Overlink.Tests.Editor
{
    public sealed class TopUpSceneTests
    {
        [Test]
        public void AuthoredSceneHasSixWiredPackagesAndSafeDefaultState()
        {
            WithScene("Assets/Scenes/TopUp.unity", scene =>
            {
                var controller = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<TopUpController>(true)).Single();
                Assert.That(controller.packages.Length, Is.EqualTo(6));
                foreach (var tile in controller.packages)
                {
                    Assert.That(tile.select, Is.Not.Null);
                    Assert.That(tile.select.interactable, Is.False, "No checkout before server catalog/authorization.");
                    Assert.That(tile.price, Is.Not.Null);
                    Assert.That(tile.breakdown, Is.Not.Null);
                    Assert.That(tile.total, Is.Not.Null);
                    Assert.That(tile.select.GetComponent("UiFxButton"), Is.Not.Null);
                }
                Assert.That(controller.orders.Length, Is.EqualTo(20));
                Assert.That(controller.confirmation.activeSelf, Is.False);
                Assert.That(controller.confirm, Is.Not.Null);
                Assert.That(controller.cancel, Is.Not.Null);
                Assert.That(controller.cancel.navigation.selectOnRight, Is.EqualTo(controller.confirm));
                Assert.That(controller.confirm.navigation.selectOnLeft, Is.EqualTo(controller.cancel));
                Assert.That(controller.openPayment.interactable, Is.False);
                Assert.That(controller.checkStatus.interactable, Is.False);
                Assert.That(controller.retryCheckout.interactable, Is.False);
                Assert.That(controller.back, Is.Not.Null);
                Assert.That(controller.retry, Is.Not.Null);
                Assert.That(controller.balance.text, Is.EqualTo("—"));
                Assert.That(controller.confirmationText.text, Does.Contain("NO REAL MONEY"));
                foreach (var removed in new[] { "Sandbox Notice", "Account", "Scope Notice", "Footer" })
                    Assert.That(controller.transform.Find("Main Content/" + removed), Is.Null);
                Assert.That(controller.status.text, Is.Empty);
                var canvas = controller.GetComponentInParent<Canvas>();
                Assert.That(canvas.GetComponent<GraphicRaycaster>(), Is.Not.Null);
                Assert.That(canvas.GetComponent<CanvasScaler>().referenceResolution, Is.EqualTo(new Vector2(1600, 900)));
                Assert.That(scene.GetRootGameObjects().Any(x => x.GetComponent<EventSystem>() != null), Is.True);
                foreach (var label in controller.GetComponentsInChildren<TMP_Text>(true))
                    Assert.That(label.font.name, Does.StartWith("ChakraPetch"));
            });
            Assert.That(EditorBuildSettings.scenes.Any(x => x.enabled && x.path == "Assets/Scenes/TopUp.unity"), Is.True);
            Assert.That(SceneIndex.TopUp, Is.EqualTo("TopUp"));
        }

        [Test]
        public void SignalBayShortcutIsSeparateFromPackPurchaseButtons()
        {
            WithScene("Assets/Scenes/Gacha.unity", scene =>
            {
                var bay = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<SignalBayController>(true)).Single();
                Assert.That(bay.topUpButton, Is.Not.Null);
                Assert.That(bay.topUpButton.name, Is.EqualTo("Top Up Shortcut"));
                Assert.That(bay.topUpButton.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("+"));
                Assert.That(bay.topUpButton.onClick.GetPersistentEventCount(), Is.Zero, "Listener is exclusively installed by SignalBayController.");
            });
        }

        static void WithScene(string path, System.Action<Scene> check)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try { check(scene); }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
