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
        /// <summary>Exercises repeated Play transitions while retaining the fixture across domain reloads.</summary>
        /// <param name="disableReload">Whether the fixture disables domain reload.</param>
        /// <returns>The coroutine for both Play transitions.</returns>
        private static IEnumerator Run(bool disableReload)
        {
            // Unity resumes a domain-reloading test by replaying its iterator up to the last yield.
            // Retain setup across that replay instead of replacing the live bootstrap scene and pump.
            if (!SessionState.GetBool("diagnostics_reload.active", false))
            {
                SessionState.SetString("diagnostics_reload.scenes", JsonUtility.ToJson(new SceneState { Scenes = EditorSceneManager.GetSceneManagerSetup() }));
                SessionState.SetString("diagnostics_reload.override", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                SessionState.SetBool("diagnostics_reload.enabled", EditorSettings.enterPlayModeOptionsEnabled);
                SessionState.SetInt("diagnostics_reload.options", (int)EditorSettings.enterPlayModeOptions);
                SessionState.SetBool("diagnostics_reload.active", true);
                BrickHost.Initialize();
                // The optional Scene Loading provider deliberately redirects Play to its configured
                // bootstrap. Isolate this Diagnostics-owned bootstrap and restore the exact preference.
                const string startupId = "com.geurts.gameforge.sceneloading";
                if (BrickHost.Current.Find(startupId) != null)
                {
                    string settingsPath = StartupSettingsPath();
                    SessionState.SetString("diagnostics_reload.startupOriginal", File.Exists(settingsPath) ? Convert.ToBase64String(File.ReadAllBytes(settingsPath)) : "");
                    BrickHost.Current.SetEnabled(startupId, false);
                    SessionState.SetString("diagnostics_reload.startupOwned", Convert.ToBase64String(File.ReadAllBytes(settingsPath)));
                }
                EditorSceneManager.playModeStartScene = null;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var bootstrap = new GameObject("CTRL_Diagnostics_TestBootstrap").AddComponent<ForgeBootstrap>();
                using (var serialized = new SerializedObject(bootstrap))
                { serialized.FindProperty("_loadOnStart").boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            }
            EditorSettings.enterPlayModeOptionsEnabled = disableReload;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            for (int pass = 0; pass < 2; pass++)
            {
                yield return new EnterPlayMode(expectDomainReload: !disableReload); yield return null;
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
        /// <summary>Serializes the original Editor scene setup for restoration after the fixture.</summary>
        [Serializable] private sealed class SceneState { public SceneSetup[] Scenes; }
        /// <summary>Resolves the Scene Loading settings file protected by the Play fixture.</summary>
        /// <returns>The absolute settings path in the isolated project.</returns>
        private static string StartupSettingsPath() => Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectSettings/GeurtsGameForge/com.geurts.gameforge.sceneloading.json"));
        /// <summary>Restores the test runner scene/override after successful or failed Play transitions.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown] public IEnumerator RestoreFixture()
        {
            if (EditorApplication.isPlaying) yield return new ExitPlayMode();
            if (!SessionState.GetBool("diagnostics_reload.active", false)) yield break;
            EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt("diagnostics_reload.options", 0);
            EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool("diagnostics_reload.enabled", false);
            string owned = SessionState.GetString("diagnostics_reload.startupOwned", "");
            if (owned.Length > 0)
            {
                string path = StartupSettingsPath();
                Assert.That(File.Exists(path) && Convert.ToBase64String(File.ReadAllBytes(path)) == owned, Is.True, "Preserve any unrelated settings change rather than replacing it during fixture cleanup.");
                string original = SessionState.GetString("diagnostics_reload.startupOriginal", "");
                if (original.Length == 0) File.Delete(path); else File.WriteAllBytes(path, Convert.FromBase64String(original));
                BrickHost.Initialize();
            }
            var scenes = JsonUtility.FromJson<SceneState>(SessionState.GetString("diagnostics_reload.scenes", "{}"))?.Scenes;
            if (scenes != null && scenes.Any(scene => scene.isActive && scene.isLoaded && !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(scenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("diagnostics_reload.override", ""));
            SessionState.EraseString("diagnostics_reload.scenes"); SessionState.EraseString("diagnostics_reload.override");
            SessionState.EraseBool("diagnostics_reload.active"); SessionState.EraseBool("diagnostics_reload.enabled"); SessionState.EraseInt("diagnostics_reload.options");
            SessionState.EraseString("diagnostics_reload.startupOriginal"); SessionState.EraseString("diagnostics_reload.startupOwned");
        }
    }
}
