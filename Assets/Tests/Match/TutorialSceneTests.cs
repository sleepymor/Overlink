using NUnit.Framework;
using Overlink.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Overlink.Match.Tests
{
    /// <summary>
    /// The interactive tutorial is a scene contract, not a runtime fallback: the battlefield rig, the coach,
    /// the director and the login guard must all be serialized in Tutorial.unity. This opens the scene in
    /// Edit Mode and checks that contract, so a rebuild that forgets a binding fails here rather than in a
    /// player's first launch.
    /// </summary>
    public class TutorialSceneTests
    {
        const string ScenePath = "Assets/Scenes/Tutorial.unity";

        [Test]
        public void TutorialScene_CarriesTheInteractiveRig()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                TutorialBattleDirector director = null;
                TutorialCoach coach = null;
                GameCoordinator coordinator = null;
                ProtectedSceneGuard guard = null;
                BattlefieldHud hud = null;
                BattlefieldPresenter presenter = null;

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (director == null) director = root.GetComponentInChildren<TutorialBattleDirector>(true);
                    if (coach == null) coach = root.GetComponentInChildren<TutorialCoach>(true);
                    if (coordinator == null) coordinator = root.GetComponentInChildren<GameCoordinator>(true);
                    if (guard == null) guard = root.GetComponentInChildren<ProtectedSceneGuard>(true);
                    if (hud == null) hud = root.GetComponentInChildren<BattlefieldHud>(true);
                    if (presenter == null) presenter = root.GetComponentInChildren<BattlefieldPresenter>(true);
                }

                Assert.IsNotNull(director, "the scene has no TutorialBattleDirector");
                Assert.IsNotNull(coach, "the scene has no TutorialCoach");
                Assert.IsNotNull(coordinator, "the scene has no GameCoordinator");
                Assert.IsNotNull(guard, "the scene has no ProtectedSceneGuard");
                Assert.IsNotNull(hud, "the scene has no authored BattlefieldHud");
                Assert.IsNotNull(presenter, "the scene has no BattlefieldPresenter");

                var coordinatorSo = new SerializedObject(coordinator);
                Assert.IsTrue(coordinatorSo.FindProperty("tutorialMode").boolValue,
                    "the coordinator must boot from the tutorial state, not a deck");
                Assert.IsFalse(coordinatorSo.FindProperty("enableAI").boolValue,
                    "the tutorial must not run an AI turn underneath the lesson");
                Assert.IsFalse(coordinatorSo.FindProperty("autoAdvanceNonInteractivePhases").boolValue,
                    "the phase page owns the phase walk");

                var directorSo = new SerializedObject(director);
                foreach (string field in new[] { "coordinator", "presenter", "input", "hand", "coach" })
                {
                    SerializedProperty property = directorSo.FindProperty(field);
                    Assert.IsNotNull(property, "TutorialBattleDirector is missing " + field);
                    Assert.IsNotNull(property.objectReferenceValue, "TutorialBattleDirector." + field + " is unbound");
                }

                Assert.IsTrue(coach.IsBuilt, "the coach panel was not authored");
                Assert.IsNotNull(coach.Panel, "the coach has no panel");
                Assert.IsFalse(coach.Panel.gameObject.activeSelf,
                    "the coach panel is hidden until the first page is shown");

                Canvas canvas = coach.GetComponent<Canvas>();
                Assert.IsNotNull(canvas, "the coach needs a canvas");
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
                Assert.Greater(canvas.sortingOrder, hud.GetComponent<Canvas>().sortingOrder,
                    "the coach must draw above the match HUD");
                Assert.IsNotNull(coach.GetComponent<GraphicRaycaster>(), "the coach buttons need a raycaster");

                var guardSo = new SerializedObject(guard);
                Assert.IsTrue(guardSo.FindProperty("requireLogin").boolValue,
                    "the first-run tutorial is behind the same sign-in gate as the rest of the game");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
