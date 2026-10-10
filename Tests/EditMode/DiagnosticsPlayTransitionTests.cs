// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Linq;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Play Transition behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsPlayTransitionTests
    {
        /// <summary>Asserts repeated Play With Domain Reload using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator RepeatedPlayWithDomainReload() => Run(false);
        /// <summary>Asserts repeated Play Without Domain Reload using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator RepeatedPlayWithoutDomainReload() => Run(true);
        private static IEnumerator Run(bool disableReload)
        {
            SessionState.SetString("diagnostics_reload.scenes", JsonUtility.ToJson(new SceneState { Scenes = EditorSceneManager.GetSceneManagerSetup() }));
            SessionState.SetString("diagnostics_reload.override", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("CTRL_Diagnostics_TestBootstrap").AddComponent<ForgeBootstrap>();
            using (var serialized = new SerializedObject(bootstrap))
            { serialized.FindProperty("_loadOnStart").boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
            var options = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = disableReload;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            try
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    yield return new EnterPlayMode(); yield return null;
                    Assert.That(DiagnosticsService.Current, Is.Not.Null);
                    Assert.That(ForgeDiagnostics.CommandPolicyAvailable, Is.True);
                    Assert.That(Object.FindObjectsByType<DiagnosticsRuntime>().Length, Is.EqualTo(1));
                    var history = DiagnosticsService.Current.History; string path = history.Path;
                    ForgeLog.CaptureExternal(new ForgeLogMessage("play transition", FORGE_SEVERITY.INFO, FORGE_AUDIENCE.PLAYER, new[] { "Tests" }));
                    DiagnosticsService.Current.Tick(); Assert.That(history.Count, Is.GreaterThan(0));
                    yield return new ExitPlayMode(); yield return null;
                    Assert.That(File.Exists(path), Is.False, "Previous play context owns and removes its own history.");
                    Assert.That(DiagnosticsService.Current, Is.Not.Null);
                    Assert.That(DiagnosticsService.Current.History.Path, Is.Not.EqualTo(path));
                }
            }
            finally { EditorSettings.enterPlayModeOptions = options; EditorSettings.enterPlayModeOptionsEnabled = enabled; }
        }
        [Serializable] private sealed class SceneState { public SceneSetup[] Scenes; }
        /// <summary>Restores the test runner scene/override after successful or failed Play transitions.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown] public IEnumerator RestoreFixture()
        {
            if (EditorApplication.isPlaying) yield return new ExitPlayMode();
            var scenes = JsonUtility.FromJson<SceneState>(SessionState.GetString("diagnostics_reload.scenes", "{}"))?.Scenes;
            if (scenes != null && scenes.Any(scene => scene.isActive && scene.isLoaded && !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(scenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("diagnostics_reload.override", ""));
            SessionState.EraseString("diagnostics_reload.scenes"); SessionState.EraseString("diagnostics_reload.override");
        }
    }
}
