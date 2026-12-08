using System;
using System.Linq;
using Overlink.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Overlink.EditorTools
{
    /// <summary>Authors real, editable UI. Refuses to replace an existing scene or discard unsaved work.</summary>
    public static class AuthorTopUpScene
    {
        public const string ScenePath = "Assets/Scenes/TopUp.unity";
        static readonly Color Ink = new Color32(8, 17, 27, 255);
        static readonly Color Panel = new Color32(18, 33, 46, 245);
        static readonly Color Cyan = new Color32(41, 223, 242, 255);
        static readonly Color Bright = new Color32(220, 236, 241, 255);
        static readonly Color Muted = new Color32(135, 157, 171, 255);
        static TMP_FontAsset regular, bold;
        static Sprite bevel, diamond;

        [MenuItem("Overlink/Scenes/Remove Top Up Extra Text")]
        public static void RemoveExtraText()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("Open TopUp.unity in edit mode first.");
            var controller = UnityEngine.Object.FindObjectOfType<TopUpController>();
            foreach (var name in new[] { "Sandbox Notice", "Account", "Scope Notice", "Footer" })
            {
                var target = controller.transform.Find("Main Content/" + name);
                if (target != null) Undo.DestroyObjectImmediate(target.gameObject);
            }
            Undo.RecordObject(controller.status, "Remove preview status copy");
            controller.status.text = "";
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        [MenuItem("Overlink/Scenes/Capture Top Up Layout")]
        public static void CaptureLayout()
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("Open TopUp.unity in edit mode first.");
            var canvas = UnityEngine.Object.FindObjectOfType<TopUpController>().GetComponentInParent<Canvas>();
            var camera = GameObject.Find("UI Camera").GetComponent<Camera>();
            var mode = canvas.renderMode;
            float oldPlaneDistance = canvas.planeDistance;
            var oldCamera = canvas.worldCamera;
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1440, 900), new Vector2Int(1024, 768) })
                {
                    var target = RenderTexture.GetTemporary(size.x, size.y, 24);
                    var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                    try
                    {
                        camera.targetTexture = target;
                        Canvas.ForceUpdateCanvases();
                        camera.Render();
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                        image.Apply();
                        System.IO.Directory.CreateDirectory("Assets/Screenshots");
                        System.IO.File.WriteAllBytes("Assets/Screenshots/topup-layout-" + size.x + "x" + size.y + ".png", image.EncodeToPNG());
                    }
                    finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.DestroyImmediate(image); }
                }
            }
            finally { canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldPlaneDistance; }
            AssetDatabase.Refresh();
        }

        [MenuItem("Overlink/Scenes/Add Signal Credit Top Up Shortcut")]
        public static void AddShortcut()
        {
            var scene = SceneManager.GetActiveScene();
            var screen = GameObject.Find("Signal Bay Canvas/PackScreen");
            var bay = screen != null ? screen.GetComponent<SignalBayController>() : null;
            if (Application.isPlaying || scene.path != "Assets/Scenes/Gacha.unity" || bay == null)
                throw new InvalidOperationException("Open Gacha.unity in edit mode before adding the shortcut.");
            var existing = screen.transform.Find("Top Up Shortcut");
            if (existing != null) { bay.topUpButton = existing.GetComponent<Button>(); return; }
            regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/ChakraPetch-Regular SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/ChakraPetch-Bold SDF.asset");
            bevel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/ButtonBevel.png");
            var button = Button(screen.transform, "Top Up Shortcut", "+", 0, 0, 40, 40);
            Undo.RegisterCreatedObjectUndo(button.gameObject, "Add Signal Credit Top Up shortcut");
            Undo.RecordObject(bay, "Wire Signal Credit Top Up shortcut");
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = new Vector2(680, 456);
            bay.topUpButton = button;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Overlink/Scenes/Create Top Up")]
        public static void Create()
        {
            if (Application.isPlaying || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save open scene changes and exit Play Mode before authoring Top Up.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("TopUp.unity already exists. Edit it directly; this author never overwrites it.");
            regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/ChakraPetch-Regular SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/ChakraPetch-Bold SDF.asset");
            bevel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/ButtonBevel.png");
            diamond = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icons/Gacha/credit-diamond.png");
            if (regular == null || bold == null || bevel == null || diamond == null)
                throw new InvalidOperationException("Required Signal Bay reference assets are missing.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("UI Camera", typeof(Camera));
            camera.tag = "MainCamera";
            var cam = camera.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Ink;
            cam.orthographic = true;
            camera.transform.position = new Vector3(0, 0, -10);
            var canvasGo = new GameObject("Top Up Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var backdrop = Rect(canvasGo.transform, "Backdrop", 0, 0, 1600, 900);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            Face(backdrop, Ink);
            var screen = Rect(canvasGo.transform, "Top Up Screen", 0, 0, 1600, 900);
            screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f);
            screen.anchoredPosition = Vector2.zero;
            var controller = screen.gameObject.AddComponent<TopUpController>();
            var content = Rect(screen, "Main Content", 0, 0, 1600, 900);
            controller.mainContent = content.gameObject.AddComponent<CanvasGroup>();

            Text(content, "Eyebrow", "OVERLINK / SIGNAL BAY / CREDIT EXCHANGE", 13, Muted, 44, 30, 950, 22);
            Text(content, "Title", "SIGNAL CREDIT TOP UP", 38, Bright, 44, 62, 1000, 56, true);
            Face(Rect(content, "Header Rule", 44, 202, 1512, 2), Cyan);
            Text(content, "Balance Label", "CLOUD SIGNAL CREDITS", 13, Muted, 1190, 48, 366, 24);
            var icon = Rect(content, "Credit Diamond", 1190, 91, 36, 36);
            Face(icon, Cyan).sprite = diamond;
            icon.GetComponent<Image>().preserveAspect = true;
            controller.balance = Text(content, "Balance", "—", 34, Bright, 1240, 82, 316, 52, true);

            Text(content, "Packages Heading", "01 / SELECT A CREDIT PACKAGE", 16, Bright, 44, 226, 980, 26, true);
            Text(content, "Orders Heading", "02 / RECENT ORDERS", 16, Bright, 1120, 226, 436, 26, true);
            controller.packages = new TopUpController.PackageTile[6];
            int[] prices = { 15000, 75000, 150000, 300000, 750000, 1500000 };
            int[] bases = { 60, 300, 600, 1200, 3000, 6000 };
            int[] bonuses = { 0, 15, 60, 180, 600, 1500 };
            for (int i = 0; i < 6; i++)
            {
                float x = 44 + (i % 3) * 350;
                float y = 270 + (i / 3) * 228;
                var tile = Rect(content, "Package " + (i + 1), x, y, 328, 206);
                Face(tile, Panel, true);
                Face(Rect(tile, "Accent", 0, 0, 3, 175), Cyan);
                Text(tile, "Number", "SIGNAL ALLOCATION / 0" + (i + 1), 11, Muted, 20, 15, 292, 20);
                var glyph = Rect(tile, "Credit Diamond", 20, 52, 30, 30);
                Face(glyph, Cyan).sprite = diamond;
                glyph.GetComponent<Image>().preserveAspect = true;
                var total = Text(tile, "Total Credits", (bases[i] + bonuses[i]).ToString("N0"), 36, Bright, 64, 43, 240, 48, true);
                Text(tile, "Credit Label", "SIGNAL CREDITS", 11, Muted, 20, 94, 292, 18);
                var breakdown = Text(tile, "Breakdown", bases[i].ToString("N0") + " BASE  +  " + bonuses[i].ToString("N0") + " BONUS", 13, Cyan, 20, 119, 292, 22);
                var select = Button(tile, "Select Package", "Rp" + prices[i].ToString("N0") + " IDR", 20, 151, 288, 38);
                select.interactable = false;
                controller.packages[i] = new TopUpController.PackageTile
                {
                    select = select, price = select.GetComponentInChildren<TMP_Text>(), total = total, breakdown = breakdown
                };
            }

            Face(Rect(content, "Orders Panel", 1120, 270, 436, 434), Panel, true);
            var viewport = Rect(content, "Order Viewport", 1132, 282, 412, 254);
            Face(viewport, Color.white).color = new Color(1, 1, 1, .01f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = Rect(viewport, "Order List", 0, 0, 412, 20 * 68);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
            controller.orders = new TopUpController.OrderRow[20];
            for (int i = 0; i < 20; i++)
            {
                var button = Button(list, "Order " + (i + 1), "", 0, i * 68, 412, 60);
                button.GetComponentInChildren<TMP_Text>().fontSize = 14;
                controller.orders[i] = new TopUpController.OrderRow { select = button, label = button.GetComponentInChildren<TMP_Text>() };
                button.gameObject.SetActive(false);
            }
            controller.emptyOrders = Text(content, "Empty Orders", "NO ORDERS LOADED\n\nSign in and reload to recover\nyour Sandbox payments.", 17, Muted, 1144, 306, 388, 186);
            controller.emptyOrders.enableWordWrapping = true;
            controller.selectedOrder = Text(content, "Order Status", "SELECT AN ORDER", 13, Cyan, 1144, 550, 388, 24);
            controller.openPayment = Button(content, "Open Payment", "OPEN PAYMENT", 1144, 588, 182, 40);
            controller.checkStatus = Button(content, "Check Status", "CHECK STATUS", 1338, 588, 194, 40);
            controller.retryCheckout = Button(content, "Retry Checkout", "RETRY SAME CHECKOUT", 1144, 644, 388, 40);
            controller.openPayment.interactable = controller.checkStatus.interactable = controller.retryCheckout.interactable = false;

            controller.status = Text(content, "Backend Status", "", 14, Cyan, 44, 802, 1260, 42);
            controller.status.enableWordWrapping = true;
            controller.retry = Button(content, "Reload", "RELOAD", 1390, 800, 166, 42);
            controller.back = Button(content, "Back", "<  SIGNAL BAY", 44, 854, 240, 34);

            var modal = Rect(screen, "Confirmation", 0, 0, 1600, 900);
            Face(modal, new Color(0, 0, 0, .86f)).raycastTarget = true;
            var dialog = Rect(modal, "Dialog", 420, 192, 760, 516);
            Face(dialog, Panel, true).raycastTarget = true;
            Text(dialog, "Heading", "CONFIRM CREDIT ALLOCATION", 27, Bright, 32, 26, 696, 44, true);
            controller.confirmationText = Text(dialog, "Details", "MIDTRANS SANDBOX / NO REAL MONEY", 19, Bright, 32, 92, 696, 300);
            controller.confirmationText.enableWordWrapping = true;
            controller.confirm = Button(dialog, "Confirm", "CREATE SANDBOX ORDER", 312, 436, 416, 48);
            controller.cancel = Button(dialog, "Cancel", "CANCEL", 32, 436, 250, 48);
            var cancelNav = controller.cancel.navigation;
            cancelNav.mode = Navigation.Mode.Explicit;
            cancelNav.selectOnRight = controller.confirm;
            cancelNav.selectOnLeft = controller.confirm;
            controller.cancel.navigation = cancelNav;
            var confirmNav = cancelNav;
            confirmNav.selectOnLeft = confirmNav.selectOnRight = controller.cancel;
            controller.confirm.navigation = confirmNav;
            controller.confirmation = modal.gameObject;
            modal.gameObject.SetActive(false);

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            var buildScenes = EditorBuildSettings.scenes.ToList();
            if (!buildScenes.Any(x => x.path == ScenePath)) buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
            Selection.activeGameObject = screen.gameObject;
            Debug.Log("[Overlink] Authored and saved " + ScenePath + ". Checkout remains server-gated.");
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        static Image Face(RectTransform rect, Color color, bool sliced = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (sliced) { image.sprite = bevel; image.type = Image.Type.Sliced; }
            return image;
        }

        static TMP_Text Text(Transform parent, string name, string value, float size, Color color,
            float x, float y, float w, float h, bool heading = false)
        {
            var label = Rect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = heading ? bold : regular;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            return label;
        }

        static Button Button(Transform parent, string name, string text, float x, float y, float w, float h)
        {
            var rect = Rect(parent, name, x, y, w, h);
            var image = Face(rect, new Color32(27, 58, 70, 255), true);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.65f, 1f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.5f, .55f, .6f, .65f);
            button.colors = colors;
            rect.gameObject.AddComponent<UiFxButton>();
            var label = Text(rect, "Label", text, 16, Bright, 10, 0, w - 20, h, true);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }
    }
}
