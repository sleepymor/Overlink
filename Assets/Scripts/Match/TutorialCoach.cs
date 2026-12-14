using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Overlink.Core;

namespace Overlink.Match
{
    /// <summary>
    /// One pill drawn over a zone of the inspected card. <see cref="Normalized"/> is the zone's centre in
    /// the card's own 832x1216 frame space, which is the same space <see cref="Overlink.Cards.CardFaceView"/>
    /// lays its labels out in.
    /// </summary>
    public readonly struct TutorialCallout
    {
        public readonly string Key;
        public readonly string Label;
        public readonly Vector2 Normalized;
        public readonly bool RightSide;

        public TutorialCallout(string key, string label, Vector2 normalized, bool rightSide = false)
        {
            Key = key;
            Label = label;
            Normalized = normalized;
            RightSide = rightSide;
        }
    }

    /// <summary>
    /// The tutorial's screen-space coach: the page of text, the NEXT/SKIP controls, the six-phase track, the
    /// pulsing ring over whatever the step is about, and the callouts drawn on a held-up card.
    /// <para>
    /// It is a view only. It never decides what a step wants; <see cref="TutorialBattleDirector"/> does that
    /// and this component renders the current page and reports clicks. The layout is authored into
    /// Tutorial.unity by <c>AuthorBattleTutorial</c>; <see cref="Build"/> exists so the same layout can be
    /// recreated from code, the way <see cref="BattlefieldHud.Build"/> does for the match HUD.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TutorialCoach : MonoBehaviour
    {
        public const string RootName = "Tutorial Battle Overlay";

        static readonly Color PanelColor = new Color(0.075f, 0.106f, 0.149f, 0.96f);
        static readonly Color PanelBorder = new Color(0.161f, 0.875f, 0.949f, 0.35f);
        static readonly Color Primary = new Color(0.161f, 0.875f, 0.949f, 1f);
        static readonly Color Bright = new Color(0.871f, 0.910f, 0.933f, 1f);
        static readonly Color Dim = new Color(0.510f, 0.588f, 0.663f, 1f);
        static readonly Color Amber = new Color(1f, 0.78f, 0.35f, 1f);
        static readonly Color ButtonColor = new Color(0.106f, 0.149f, 0.204f, 1f);
        static readonly Color DoneColor = new Color(0.30f, 0.78f, 0.55f, 1f);

        [Header("Panel")]
        [SerializeField] Canvas canvas;
        [SerializeField] RectTransform panel;
        [SerializeField] TMP_Text eyebrow;
        [SerializeField] TMP_Text counter;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text body;
        [SerializeField] TMP_Text hint;

        [Header("Controls")]
        [SerializeField] Button nextButton;
        [SerializeField] TMP_Text nextLabel;
        [SerializeField] Button skipButton;
        [SerializeField] Button phaseButton;
        [SerializeField] TMP_Text phaseLabel;

        [Header("Phase track")]
        [SerializeField] RectTransform phaseTrack;
        [SerializeField] TMP_Text[] phaseLabels;

        [Header("Overlays")]
        [SerializeField] RectTransform highlightLayer;
        [SerializeField] RectTransform calloutLayer;
        [SerializeField] BattlefieldHud hud;

        public event Action NextPressed;
        public event Action SkipPressed;
        public event Action PhasePressed;
        public event Action<string> CalloutPressed;

        sealed class CalloutSlot
        {
            public string Key;
            public RectTransform Rect;
            public Image Background;
            public TMP_Text Label;
            public Vector2 Normalized;
            public bool RightSide;
            public bool Done;
        }

        readonly List<CalloutSlot> callouts = new List<CalloutSlot>();
        RectTransform ring;
        Image[] ringEdges;
        Transform worldFocus;
        Vector3 worldSize;
        RectTransform screenFocus;

        static readonly Vector2 PanelSize = new Vector2(430f, 640f);
        const float RingPadding = 10f;

        public RectTransform Panel => panel;
        public bool IsBuilt => panel != null && title != null && body != null;

        void Awake()
        {
            // BindSerialized also rebuilds the non-serialized pieces the authoring pass saved as objects:
            // the Step Focus ring exists in the scene, but the field that points at it does not survive
            // serialization, so a HUD-style bind is the only thing that makes the ring live at runtime.
            if (!BindSerialized())
            {
                Build();
            }
        }

        void OnDestroy()
        {
            if (nextButton != null) nextButton.onClick.RemoveAllListeners();
            if (skipButton != null) skipButton.onClick.RemoveAllListeners();
            if (phaseButton != null) phaseButton.onClick.RemoveAllListeners();
        }

        // ── Authoring ───────────────────────────────────────────────────────────────────────

        /// <summary>Creates the canvas hierarchy and fills every serialized reference. Editor authoring calls this once.</summary>
        public void Build()
        {
            canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            BuildLayers();
            BuildPanel();
            BuildRing();
            WireButtons();
            HidePanel();
        }

        void BuildLayers()
        {
            if (highlightLayer == null)
            {
                highlightLayer = NewRect("Highlight Layer", transform, true);
            }
            if (calloutLayer == null)
            {
                calloutLayer = NewRect("Callout Layer", transform, true);
            }

            // The panel draws last of the three so a callout never cuts across the text.
            if (panel != null) panel.SetAsLastSibling();
        }

        void BuildPanel()
        {
            if (panel == null)
            {
                panel = NewRect("Tutorial Panel", transform, false);
                Image image = panel.gameObject.AddComponent<Image>();
                image.color = PanelColor;
                Outline outline = panel.gameObject.AddComponent<Outline>();
                outline.effectColor = PanelBorder;
                outline.effectDistance = new Vector2(1f, -1f);
                panel.SetAsLastSibling();
            }

            eyebrow = Text(panel, "Eyebrow", "FIRST RUN  //  BATTLE TUTORIAL", 12f, Primary,
                TextAlignmentOptions.Left, FontStyles.Bold, new Vector2(22f, -18f), new Vector2(300f, 18f),
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            counter = Text(panel, "Step Counter", "1 / 1", 12f, Dim,
                TextAlignmentOptions.Right, FontStyles.Bold, new Vector2(-22f, -18f), new Vector2(110f, 18f),
                new Vector2(1f, 1f), new Vector2(1f, 1f));
            title = Text(panel, "Title", "TITLE", 24f, Bright,
                TextAlignmentOptions.Left, FontStyles.Bold, new Vector2(22f, -46f), new Vector2(386f, 40f),
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            body = Text(panel, "Body", string.Empty, 14.5f, Bright,
                TextAlignmentOptions.TopLeft, FontStyles.Normal, new Vector2(22f, -96f), new Vector2(386f, 300f),
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            body.enableWordWrapping = true;
            body.overflowMode = TextOverflowModes.Overflow;

            hint = Text(panel, "Hint", string.Empty, 12.5f, Amber,
                TextAlignmentOptions.TopLeft, FontStyles.Bold, new Vector2(22f, 104f), new Vector2(240f, 60f),
                new Vector2(0f, 0f), new Vector2(0f, 0f));
            hint.enableWordWrapping = true;

            BuildPhaseTrack();

            nextButton = MakeButton(panel, "Next Button", "CONTINUE", new Vector2(-22f, 18f), new Vector2(140f, 40f),
                ButtonColor, new Vector2(1f, 0f), new Vector2(1f, 0f));
            nextLabel = nextButton.GetComponentInChildren<TMP_Text>(true);

            skipButton = MakeButton(panel, "Skip Button", "SKIP TUTORIAL", new Vector2(22f, 18f), new Vector2(160f, 40f),
                new Color(0.10f, 0.13f, 0.18f, 0.9f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            phaseButton = MakeButton(panel, "Phase Button", "NEXT PHASE", new Vector2(-22f, 66f), new Vector2(140f, 32f),
                new Color(0.10f, 0.22f, 0.29f, 1f), new Vector2(1f, 0f), new Vector2(1f, 0f));
            phaseLabel = phaseButton.GetComponentInChildren<TMP_Text>(true);

            SetDock(TutorialDock.Top);
        }

        void BuildPhaseTrack()
        {
            if (phaseTrack == null)
            {
                phaseTrack = NewRect("Phase Track", panel, false);
            }

            Place(phaseTrack, new Vector2(22f, 190f), new Vector2(386f, 22f),
                new Vector2(0f, 0f), new Vector2(0f, 0f));

            if (phaseLabels == null || phaseLabels.Length != 6)
            {
                phaseLabels = new TMP_Text[6];
            }

            string[] names = { "UPKEEP", "DRAW", "MAIN", "COMBAT", "END", "CLEANUP" };
            for (int i = 0; i < names.Length; i++)
            {
                if (phaseLabels[i] != null) continue;
                TMP_Text label = Text(phaseTrack, "Phase " + names[i], names[i], 9.5f, Dim,
                    TextAlignmentOptions.Center, FontStyles.Bold,
                    new Vector2(i * 65f, 0f), new Vector2(64f, 20f),
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
                phaseLabels[i] = label;
            }

            phaseTrack.gameObject.SetActive(false);
        }

        void BuildRing()
        {
            if (highlightLayer == null) return;

            if (ring == null)
            {
                // The authoring pass leaves the ring in the scene; the reference is what does not survive.
                Transform authored = FindChild(highlightLayer, "Step Focus");
                if (authored != null) ring = authored as RectTransform;
            }

            if (ring == null)
            {
                ring = NewRect("Step Focus", highlightLayer, false);
                ring.anchorMin = Vector2.one * 0.5f;
                ring.anchorMax = Vector2.one * 0.5f;
                ring.pivot = Vector2.one * 0.5f;
                ring.sizeDelta = new Vector2(120f, 120f);
            }

            ringEdges = new Image[4];
            for (int i = 0; i < ringEdges.Length; i++)
            {
                Transform existing = ring.Find("Edge " + i);
                RectTransform edge = existing != null ? existing as RectTransform : NewRect("Edge " + i, ring, false);
                switch (i)
                {
                    case 0: // top
                        edge.anchorMin = new Vector2(0f, 1f);
                        edge.anchorMax = new Vector2(1f, 1f);
                        edge.pivot = new Vector2(0.5f, 1f);
                        edge.sizeDelta = new Vector2(0f, 3f);
                        edge.anchoredPosition = new Vector2(0f, 1f);
                        break;
                    case 1: // bottom
                        edge.anchorMin = new Vector2(0f, 0f);
                        edge.anchorMax = new Vector2(1f, 0f);
                        edge.pivot = new Vector2(0.5f, 0f);
                        edge.sizeDelta = new Vector2(0f, 3f);
                        edge.anchoredPosition = new Vector2(0f, -1f);
                        break;
                    case 2: // left
                        edge.anchorMin = new Vector2(0f, 0f);
                        edge.anchorMax = new Vector2(0f, 1f);
                        edge.pivot = new Vector2(0f, 0.5f);
                        edge.sizeDelta = new Vector2(3f, 0f);
                        edge.anchoredPosition = new Vector2(1f, 0f);
                        break;
                    default: // right
                        edge.anchorMin = new Vector2(1f, 0f);
                        edge.anchorMax = new Vector2(1f, 1f);
                        edge.pivot = new Vector2(1f, 0.5f);
                        edge.sizeDelta = new Vector2(3f, 0f);
                        edge.anchoredPosition = new Vector2(-1f, 0f);
                        break;
                }

                Image image = edge.GetComponent<Image>();
                if (image == null) image = edge.gameObject.AddComponent<Image>();
                image.color = Primary;
                image.raycastTarget = false;
                ringEdges[i] = image;
            }

            ring.gameObject.SetActive(false);
        }

        // ── Wiring ──────────────────────────────────────────────────────────────────────────

        void WireButtons()
        {
            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(() => NextPressed?.Invoke());
            }
            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(() => SkipPressed?.Invoke());
            }
            if (phaseButton != null)
            {
                phaseButton.onClick.RemoveAllListeners();
                phaseButton.onClick.AddListener(() => PhasePressed?.Invoke());
            }
        }

        /// <summary>Resolves the authored hierarchy. Returns false only when the panel is genuinely absent.</summary>
        public bool BindSerialized()
        {
            if (panel == null) panel = Find<RectTransform>("Tutorial Panel");
            if (panel == null) return false;

            if (canvas == null) canvas = GetComponent<Canvas>();
            if (hud == null) hud = BattlefieldHud.Find();

            if (eyebrow == null) eyebrow = FindText("Eyebrow");
            if (counter == null) counter = FindText("Step Counter");
            if (title == null) title = FindText("Title");
            if (body == null) body = FindText("Body");
            if (hint == null) hint = FindText("Hint");
            if (nextButton == null) nextButton = FindButton("Next Button");
            if (skipButton == null) skipButton = FindButton("Skip Button");
            if (phaseButton == null) phaseButton = FindButton("Phase Button");
            if (nextLabel == null && nextButton != null) nextLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
            if (phaseLabel == null && phaseButton != null) phaseLabel = phaseButton.GetComponentInChildren<TMP_Text>(true);
            if (phaseTrack == null) phaseTrack = Find<RectTransform>("Phase Track");
            if (highlightLayer == null) highlightLayer = Find<RectTransform>("Highlight Layer");
            if (calloutLayer == null) calloutLayer = Find<RectTransform>("Callout Layer");

            if (phaseTrack != null && (phaseLabels == null || phaseLabels.Length == 0))
            {
                phaseLabels = phaseTrack.GetComponentsInChildren<TMP_Text>(true);
            }

            BuildRing();
            WireButtons();
            return IsBuilt;
        }

        T Find<T>(string childName) where T : Component
        {
            Transform found = FindChild(transform, childName);
            return found != null ? found.GetComponent<T>() : null;
        }

        TMP_Text FindText(string childName)
        {
            Transform found = FindChild(transform, childName);
            return found != null ? found.GetComponent<TMP_Text>() : null;
        }

        Button FindButton(string childName)
        {
            Transform found = FindChild(transform, childName);
            return found != null ? found.GetComponent<Button>() : null;
        }

        static Transform FindChild(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = FindChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        // ── Page ────────────────────────────────────────────────────────────────────────────

        public void ShowStep(int index, int total, TutorialBattleStep step, bool nextEnabled)
        {
            if (!IsBuilt) BindSerialized();
            if (!IsBuilt) return;

            panel.gameObject.SetActive(true);
            eyebrow.text = "FIRST RUN  //  BATTLE TUTORIAL";
            counter.text = $"{index + 1} / {total}";
            title.text = step.Title;
            body.text = step.Body;
            hint.text = string.Empty;
            nextLabel.text = index == total - 1 ? "FINISH" : "CONTINUE";
            nextButton.interactable = nextEnabled;
            skipButton.gameObject.SetActive(true);

            bool phases = step.ShowsPhaseTrack;
            phaseTrack.gameObject.SetActive(phases);
            phaseButton.gameObject.SetActive(phases);
            SetDock(step.Dock);
        }

        public void HidePanel()
        {
            if (panel != null) panel.gameObject.SetActive(false);
            ClearCallouts();
            ClearFocus();
        }

        public void SetNextEnabled(bool enabled)
        {
            if (nextButton != null) nextButton.interactable = enabled;
        }

        public void SetNextLabel(string label)
        {
            if (nextLabel != null) nextLabel.text = label;
        }

        public void SetHint(string text)
        {
            if (hint != null) hint.text = text ?? string.Empty;
        }

        public void SetDock(TutorialDock dock)
        {
            if (panel == null) return;
            panel.sizeDelta = PanelSize;

            switch (dock)
            {
                case TutorialDock.Right:
                    Place(panel, new Vector2(-32f, 0f), PanelSize, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
                    break;
                case TutorialDock.Top:
                    // Top-left, below the phase banner. This is the working position: it leaves the card
                    // reader (centre), the hand (bottom) and the Core (centre) unobstructed.
                    Place(panel, new Vector2(32f, -120f), PanelSize, new Vector2(0f, 1f), new Vector2(0f, 1f));
                    break;
                case TutorialDock.Bottom:
                    Place(panel, new Vector2(0f, 20f), PanelSize, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
                    break;
                case TutorialDock.Center:
                    Place(panel, Vector2.zero, PanelSize, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                    break;
                default:
                    Place(panel, new Vector2(32f, 0f), PanelSize, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
                    break;
            }
        }

        public void SetPhase(TurnPhase phase, bool visible)
        {
            if (phaseTrack == null) return;
            phaseTrack.gameObject.SetActive(visible);
            phaseButton.gameObject.SetActive(visible);
            if (!visible || phaseLabels == null) return;

            int current = (int)phase;
            for (int i = 0; i < phaseLabels.Length; i++)
            {
                if (phaseLabels[i] == null) continue;
                bool on = i == current;
                phaseLabels[i].color = on ? Primary : Dim;
                phaseLabels[i].fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        /// <summary>Stops the phase walk once the six phases have been shown.</summary>
        public void SetPhaseButtonEnabled(bool enabled)
        {
            if (phaseButton != null) phaseButton.interactable = enabled;
        }

        // ── Callouts ────────────────────────────────────────────────────────────────────────

        public void SetCallouts(IReadOnlyList<TutorialCallout> list)
        {
            ClearCallouts();
            if (list == null || calloutLayer == null) return;

            TMP_FontAsset font = FindFont();
            for (int i = 0; i < list.Count; i++)
            {
                TutorialCallout callout = list[i];
                RectTransform rect = NewRect("Callout " + callout.Key, calloutLayer, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(124f, 34f);

                Image background = rect.gameObject.AddComponent<Image>();
                background.color = new Color(0.055f, 0.094f, 0.133f, 0.97f);
                Outline outline = rect.gameObject.AddComponent<Outline>();
                outline.effectColor = Primary;
                outline.effectDistance = new Vector2(1f, -1f);

                Button button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                string key = callout.Key;
                button.onClick.AddListener(() => OnCalloutClicked(key));

                TMP_Text label = Text(rect, "Label", callout.Label, 13f, Bright,
                    TextAlignmentOptions.Center, FontStyles.Bold, Vector2.zero, new Vector2(-10f, 0f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                label.raycastTarget = false;
                if (font != null) label.font = font;

                callouts.Add(new CalloutSlot
                {
                    Key = callout.Key,
                    Rect = rect,
                    Background = background,
                    Label = label,
                    Normalized = callout.Normalized,
                    RightSide = callout.RightSide,
                });
            }

            UpdateCallouts();
        }

        public void ClearCallouts()
        {
            for (int i = 0; i < callouts.Count; i++)
            {
                if (callouts[i].Rect != null) DestroyTarget(callouts[i].Rect.gameObject);
            }
            callouts.Clear();
        }

        public bool IsCalloutDone(string key)
        {
            for (int i = 0; i < callouts.Count; i++)
            {
                if (callouts[i].Key == key) return callouts[i].Done;
            }
            return false;
        }

        public int DoneCallouts
        {
            get
            {
                int done = 0;
                for (int i = 0; i < callouts.Count; i++) if (callouts[i].Done) done++;
                return done;
            }
        }

        void OnCalloutClicked(string key)
        {
            for (int i = 0; i < callouts.Count; i++)
            {
                CalloutSlot slot = callouts[i];
                if (slot.Key != key || slot.Done) continue;

                slot.Done = true;
                if (slot.Background != null) slot.Background.color = new Color(DoneColor.r, DoneColor.g, DoneColor.b, 0.28f);
                if (slot.Label != null) slot.Label.color = DoneColor;
                CalloutPressed?.Invoke(key);
                return;
            }
        }

        // ── Focus ring ──────────────────────────────────────────────────────────────────────

        public void SetWorldFocus(Transform target, Vector3 size)
        {
            worldFocus = target;
            worldSize = size;
            screenFocus = null;
            if (ring != null) ring.gameObject.SetActive(target != null);
        }

        public void SetScreenFocus(RectTransform target)
        {
            screenFocus = target;
            worldFocus = null;
            if (ring != null) ring.gameObject.SetActive(target != null);
        }

        public void ClearFocus()
        {
            worldFocus = null;
            screenFocus = null;
            if (ring != null) ring.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            UpdateFocus();
            UpdateCallouts();
        }

        void UpdateFocus()
        {
            if (ring == null) return;
            if (worldFocus == null && screenFocus == null)
            {
                ring.gameObject.SetActive(false);
                return;
            }

            RectTransform canvasRect = (RectTransform)transform;
            Camera cam = Camera.main;
            Vector2 center;
            Vector2 size;
            bool valid;

            if (worldFocus != null)
            {
                if (cam == null)
                {
                    ring.gameObject.SetActive(false);
                    return;
                }

                Vector3 origin = worldFocus.position;
                Vector3 px = worldFocus.TransformPoint(new Vector3(worldSize.x * 0.5f, 0f, 0f));
                Vector3 py = worldFocus.TransformPoint(new Vector3(0f, worldSize.y * 0.5f, 0f));
                Vector3 screenPoint = cam.WorldToScreenPoint(origin);
                Vector2 screen = screenPoint;
                Vector2 screenX = cam.WorldToScreenPoint(px);
                Vector2 screenY = cam.WorldToScreenPoint(py);

                valid = screenPoint.z > 0f;
                center = screen;
                size = new Vector2(Vector2.Distance(screen, screenX) * 2f, Vector2.Distance(screen, screenY) * 2f);
            }
            else
            {
                var corners = new Vector3[4];
                screenFocus.GetWorldCorners(corners);
                Vector2 min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
                Vector2 max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
                valid = true;
                center = (min + max) * 0.5f;
                size = new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y));
            }

            if (!valid || !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, center, null, out Vector2 local))
            {
                ring.gameObject.SetActive(false);
                return;
            }

            float scale = canvas != null ? Mathf.Max(0.0001f, canvas.scaleFactor) : 1f;
            ring.gameObject.SetActive(true);
            ring.anchoredPosition = local;
            ring.sizeDelta = size / scale + Vector2.one * (RingPadding * 2f);

            if (ringEdges != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                Color color = new Color(Primary.r, Primary.g, Primary.b, pulse);
                for (int i = 0; i < ringEdges.Length; i++)
                {
                    if (ringEdges[i] != null) ringEdges[i].color = color;
                }
            }
        }

        void UpdateCallouts()
        {
            if (callouts.Count == 0 || calloutLayer == null) return;
            if (hud == null) hud = BattlefieldHud.Find();
            if (hud == null || !hud.TryGetReaderCardBox(out Vector2 center, out float heightPixels))
            {
                for (int i = 0; i < callouts.Count; i++)
                {
                    if (callouts[i].Rect != null) callouts[i].Rect.gameObject.SetActive(false);
                }
                return;
            }

            RectTransform canvasRect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, center, null, out Vector2 local))
            {
                return;
            }

            float scale = canvas != null ? Mathf.Max(0.0001f, canvas.scaleFactor) : 1f;
            float cardHeight = heightPixels / scale;
            float cardWidth = cardHeight * (832f / 1216f);

            for (int i = 0; i < callouts.Count; i++)
            {
                CalloutSlot slot = callouts[i];
                if (slot.Rect == null) continue;
                slot.Rect.gameObject.SetActive(true);

                // Outside the card, level with the number it names. A pill laid over the art or the
                // ability text obscures the very plate it is explaining.
                float half = slot.Rect.sizeDelta.x * 0.5f + 18f;
                float x = slot.RightSide ? cardWidth * 0.5f + half : -cardWidth * 0.5f - half;
                float y = (0.5f - slot.Normalized.y) * cardHeight;
                slot.Rect.anchoredPosition = local + new Vector2(x, y);
            }
        }

        // ── Pointer ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// True when the pointer is over something this overlay actually owns. The board and the hand ask
        /// this before they act, so a click on a callout never also closes the card it is pointing at.
        /// </summary>
        public bool PointerOverUI(Vector2 screenPosition)
        {
            if (panel != null && panel.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(panel, screenPosition, null))
            {
                return true;
            }

            for (int i = 0; i < callouts.Count; i++)
            {
                CalloutSlot slot = callouts[i];
                if (slot.Rect != null && slot.Rect.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(slot.Rect, screenPosition, null))
                {
                    return true;
                }
            }

            return false;
        }

        // ── Build helpers ───────────────────────────────────────────────────────────────────

        static TMP_FontAsset cachedFont;

        static TMP_FontAsset FindFont()
        {
            if (cachedFont != null) return cachedFont;
            cachedFont = Resources.Load<TMP_FontAsset>("Fonts/ChakraPetch-Bold");
            if (cachedFont == null) cachedFont = TMP_Settings.defaultFontAsset;
            return cachedFont;
        }

        static void DestroyTarget(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }

        static RectTransform NewRect(string name, Transform parent, bool stretch)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            if (stretch)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            return rect;
        }

        static void Place(RectTransform rect, Vector2 position, Vector2 size, Vector2 anchor, Vector2 pivot)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        static TMP_Text Text(Transform parent, string name, string value, float size, Color color,
            TextAlignmentOptions alignment, FontStyles style, Vector2 position, Vector2 box,
            Vector2 anchor, Vector2 pivot)
        {
            RectTransform rect = NewRect(name, parent, false);
            Place(rect, position, box, anchor, pivot);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;

            TMP_FontAsset font = FindFont();
            if (font != null) text.font = font;
            return text;
        }

        static Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
            Color color, Vector2 anchor, Vector2 pivot)
        {
            RectTransform rect = NewRect(name, parent, false);
            Place(rect, position, size, anchor, pivot);

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = color;
            colors.highlightedColor = new Color(0.16f, 0.24f, 0.31f, 1f);
            colors.pressedColor = new Color(0.10f, 0.34f, 0.46f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(color.r, color.g, color.b, 0.45f);
            button.colors = colors;

            Text(rect, "Label", label, 13f, Bright, TextAlignmentOptions.Center, FontStyles.Bold,
                Vector2.zero, new Vector2(-12f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            return button;
        }
    }
}
