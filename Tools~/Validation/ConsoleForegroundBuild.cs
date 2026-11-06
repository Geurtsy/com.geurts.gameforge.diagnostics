// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics.Editor.Tests
{
    /// <summary>Explicit disposable-project authoring and strict Windows builds for the foreground release; never runs in a live game.</summary>
    public static class ConsoleForegroundBuild
    {
        /// <summary>Imports native TMP resources and creates only the disposable bootstrap/content scenes and real console.</summary>
        public static async void Prepare()
        {
            try { await PrepareAsync(); if (Application.isBatchMode) EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); if (Application.isBatchMode) EditorApplication.Exit(1); }
        }

        /// <summary>Waits for Unity's asynchronous package importer before authoring the explicitly disposable scenes.</summary>
        /// <returns>The preparation task; failure never reports a completed fixture.</returns>
        private static async Task PrepareAsync()
        {
            Guard();
            // TMP can return an unsaved default instance before its resources are actually installed.
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                string package = Path.Combine(UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMPro.TMP_Settings).Assembly).resolvedPath,
                    "Package Resources/TMP Essential Resources.unitypackage");
                if (!File.Exists(package)) throw new FileNotFoundException("TMP Essential Resources archive is missing.", package);
                AssetDatabase.ImportPackage(package, false);
                double deadline = EditorApplication.timeSinceStartup + 120;
                while (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0 && EditorApplication.timeSinceStartup < deadline) await Task.Delay(100);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0) throw new InvalidOperationException("TMP resource import has not completed; rerun preparation after import finishes.");
            // QC's licensed key module uses legacy input; the real EventSystem uses Input System.
            var playerSettings = Resources.FindObjectsOfTypeAll<PlayerSettings>();
            if (playerSettings.Length != 1) throw new InvalidOperationException("The disposable fixture needs one unambiguous global PlayerSettings object.");
            using (var data = new SerializedObject(playerSettings[0]))
            { data.FindProperty("activeInputHandler").intValue = 2; data.ApplyModifiedPropertiesWithoutUndo(); }
            Directory.CreateDirectory("Assets/_Project/Scenes/Boot"); Directory.CreateDirectory("Assets/_Project/Scenes/Test"); AssetDatabase.Refresh();
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("CTRL_Validation_Bootstrap").AddComponent<ForgeBootstrap>();
            using (var data = new SerializedObject(bootstrap)) { data.FindProperty("_loadOnStart").boolValue = false; data.ApplyModifiedPropertiesWithoutUndo(); }
            Assert.That(DiagnosticsConsoleInstaller.EnsureInScene(boot, DiagnosticsConsoleInstaller.FindPrefab()), Is.True);
            // Resolve the fixture runtime type without adding a runtime assembly dependency to the shipped Editor package.
            Type probe = null;
            foreach (var assembly in UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies())
            { probe = assembly.GetType("Geurts.GameForge.Diagnostics.Validation.ConsoleForegroundPlayerProbe"); if (probe != null) break; }
            if (probe == null) throw new InvalidOperationException("Import the exact owning runtime probe before preparing this fixture.");
            new GameObject("CTRL_Validation_ForegroundProbe").AddComponent(probe);
            if (!EditorSceneManager.SaveScene(boot, "Assets/_Project/Scenes/Boot/SCN_BigBang.unity")) throw new IOException("Could not save disposable bootstrap.");
            var content = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(content, "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity")) throw new IOException("Could not save disposable content.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Project/Scenes/Boot/SCN_BigBang.unity", true), new EditorBuildSettingsScene("Assets/_Project/Scenes/Test/SCN_DevPlayground.unity", true) };
            AssetDatabase.SaveAssets();
        }

        /// <summary>Builds the actual release-mode Mono Windows player with compiler and build warnings treated as failures.</summary>
        public static void MonoRelease() => Build(ScriptingImplementation.Mono2x, false);
        /// <summary>Builds the actual development Mono Windows player for QC support-state coverage.</summary>
        public static void MonoDevelopment() => Build(ScriptingImplementation.Mono2x, true);
        /// <summary>Builds the actual stripped release IL2CPP Windows player.</summary>
        public static void Il2CppRelease() => Build(ScriptingImplementation.IL2CPP, false);

        /// <summary>Runs a strict supported native build against the previously prepared fixture scenes.</summary>
        /// <param name="backend">The selected real Windows scripting backend.</param>
        /// <param name="development">Whether to build the development variant.</param>
        private static void Build(ScriptingImplementation backend, bool development)
        {
            Guard();
            var target = NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(target, backend);
            PlayerSettings.SetManagedStrippingLevel(target, backend == ScriptingImplementation.IL2CPP ? ManagedStrippingLevel.High : ManagedStrippingLevel.Low);
            string directory = "Evidence/Players/" + backend + (development ? "Development" : "Release"); Directory.CreateDirectory(directory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { target = BuildTarget.StandaloneWindows64,
                scenes = new[] { "Assets/_Project/Scenes/Boot/SCN_BigBang.unity", "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity" },
                locationPathName = Path.Combine(directory, "ForegroundValidation.exe"), options = BuildOptions.StrictMode | (development ? BuildOptions.Development : BuildOptions.None) });
            File.WriteAllText(Path.Combine(directory, "BuildResult.json"), "{\"result\":\"" + report.summary.result + "\",\"warnings\":" + report.summary.totalWarnings + ",\"errors\":" + report.summary.totalErrors + "}");
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0 || report.summary.totalWarnings != 0)
                throw new InvalidOperationException("The Windows build did not pass the strict zero-warning gate.");
        }

        /// <summary>Refuses authoring/build operations outside the expressly marked disposable validation project.</summary>
        private static void Guard()
        {
            if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), "ConsoleForegroundValidation.marker")))
                throw new InvalidOperationException("An explicitly marked disposable foreground validation project is required.");
        }
    }
}
