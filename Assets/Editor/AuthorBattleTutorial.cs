using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Overlink.Cards;
using Overlink.Match;
using Overlink.UI;

namespace Overlink.EditorTools
{
    /// <summary>
    /// Rebuilds Tutorial.unity as the interactive battle tutorial. The battlefield is the shipped Gameplay
    /// rig copied whole — camera, hand, board prefab instance, HUD and click layer — so the lesson runs on the
    /// same objects a match does. The pass then adds the coach overlay, the director and the login guard and
    /// configures the coordinator for a scripted match.
    /// <para>
    /// This is an authoring operation, not a runtime fallback. It is safe to re-run: it always starts from
    /// Gameplay.unity, so it can never accumulate duplicate directors or stale coach panels in the tutorial
    /// scene. It refuses to run while the open scene has unsaved changes rather than discarding them.
    /// </para>
    /// </summary>
    public static class AuthorBattleTutorial
    {
        const string ScenePath = "Assets/Scenes/Tutorial.unity";
        const string GameplayPath = "Assets/Scenes/Gameplay.unity";
        const string MatchRootName = "Match";

        [MenuItem("Overlink/Scenes/Build Battle Tutorial Scene")]
        public static void BuildWithPrompt()
        {
            bool go = EditorUtility.DisplayDialog(
                "Build Battle Tutorial Scene",
                ScenePath + " will be replaced with a copy of Gameplay plus the tutorial rig. Continue?",
                "Build", "Cancel");
            if (go) Build();
        }

        /// <summary>Prompt-free entry point so the UnitySkills menu executor and CI can run it.</summary>
        [MenuItem("Overlink/Scenes/Build Battle Tutorial Scene (No Prompt)")]
        public static void BuildWithoutPrompt()
        {
            Build();
        }

        public static void Build()
        {
            Scene open = EditorSceneManager.GetActiveScene();
            if (open.isDirty)
            {
                Debug.LogError("[BattleTutorial] The open scene has unsaved changes. Save or discard it before building.");
                return;
            }

            string previousScene = open.path;
            Scene scene = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("[BattleTutorial] Could not write " + ScenePath + ".");
                return;
            }

            GameObject match = FindRoot(scene, MatchRootName);
            if (match == null)
            {
                Debug.LogError("[BattleTutorial] Gameplay has no " + MatchRootName + " root.");
                return;
            }

            GameCoordinator coordinator = match.GetComponent<GameCoordinator>();
            BattlefieldPresenter presenter = match.GetComponent<BattlefieldPresenter>();
            BattlefieldInput input = match.GetComponent<BattlefieldInput>();
            HandController hand = match.GetComponent<HandController>();
            if (coordinator == null || presenter == null || input == null || hand == null)
            {
                Debug.LogError("[BattleTutorial] Gameplay's Match root is missing one of coordinator, presenter, input or hand.");
                return;
            }

            ConfigureCoordinator(coordinator);

            TutorialBattleDirector director = match.GetComponent<TutorialBattleDirector>();
            if (director == null) director = match.AddComponent<TutorialBattleDirector>();

            if (match.GetComponent<ProtectedSceneGuard>() == null) match.AddComponent<ProtectedSceneGuard>();

            BattlefieldHud hud = FindRoot(scene, BattlefieldHud.RootName) != null
                ? FindRoot(scene, BattlefieldHud.RootName).GetComponent<BattlefieldHud>()
                : null;

            TutorialCoach coach = BuildCoach(scene, hud);
            Bind(director, coordinator, presenter, input, hand, coach);

            EnsureEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[BattleTutorial] Built " + ScenePath + " from Gameplay with the tutorial rig.");

            if (!string.IsNullOrEmpty(previousScene) && previousScene != ScenePath)
            {
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
            }
        }

        static void ConfigureCoordinator(GameCoordinator coordinator)
        {
            var so = new SerializedObject(coordinator);
            Set(so, "tutorialMode", true);
            Set(so, "enableAI", false);
            Set(so, "autoAdvanceNonInteractivePhases", false);
            Set(so, "blockWindowSeconds", 0f);
            Set(so, "matchSeed", 0);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static TutorialCoach BuildCoach(Scene scene, BattlefieldHud hud)
        {
            TutorialCoach existing = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                existing = root.GetComponentInChildren<TutorialCoach>(true);
                if (existing != null) break;
            }

            TutorialCoach coach;
            if (existing != null)
            {
                coach = existing;
            }
            else
            {
                var go = new GameObject(TutorialCoach.RootName, typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(GraphicRaycaster));
                coach = go.AddComponent<TutorialCoach>();
            }

            coach.Build();

            var so = new SerializedObject(coach);
            so.FindProperty("hud").objectReferenceValue = hud;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(coach);
            return coach;
        }

        static void Bind(TutorialBattleDirector director, GameCoordinator coordinator,
            BattlefieldPresenter presenter, BattlefieldInput input, HandController hand, TutorialCoach coach)
        {
            var so = new SerializedObject(director);
            so.FindProperty("coordinator").objectReferenceValue = coordinator;
            so.FindProperty("presenter").objectReferenceValue = presenter;
            so.FindProperty("input").objectReferenceValue = input;
            so.FindProperty("hand").objectReferenceValue = hand;
            so.FindProperty("coach").objectReferenceValue = coach;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);
        }

        static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>(true) != null) return;
            var go = new GameObject("Tutorial EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Author Tutorial EventSystem");
        }

        static void Set(SerializedObject so, string property, bool value)
        {
            SerializedProperty found = so.FindProperty(property);
            if (found != null) found.boolValue = value;
        }

        static void Set(SerializedObject so, string property, float value)
        {
            SerializedProperty found = so.FindProperty(property);
            if (found != null) found.floatValue = value;
        }

        static void Set(SerializedObject so, string property, int value)
        {
            SerializedProperty found = so.FindProperty(property);
            if (found != null) found.intValue = value;
        }

        static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
            }
            return null;
        }
    }
}
