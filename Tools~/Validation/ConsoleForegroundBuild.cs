// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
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
        private static double _importDeadline;

        /// <summary>Imports native TMP resources and completes disposable scene preparation through the actual importer callback.</summary>
        public static void Prepare()
        {
            try
            {
                Guard();
                if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) { FinishPreparation(); return; }
                string package = Path.Combine(UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMPro.TMP_Settings).Assembly).resolvedPath,
                    "Package Resources/TMP Essential Resources.unitypackage");
                if (!File.Exists(package)) throw new FileNotFoundException("TMP Essential Resources archive is missing.", package);
                _importDeadline = EditorApplication.timeSinceStartup + 120;
                AssetDatabase.importPackageCompleted += Imported;
                AssetDatabase.importPackageFailed += ImportFailed;
                AssetDatabase.importPackageCancelled += ImportCancelled;
                EditorApplication.update += ImportTimeout;
                UnityEditor.AssetPackage.Package.Import(package, false);
            }
            catch (Exception error) { Finish(error); }
        }

        /// <summary>Continues only after Unity reports the real resource import completed.</summary>
        /// <param name="packageName">The native importer's completed package name.</param>
        private static void Imported(string packageName) { FinishPreparation(); }
        /// <summary>Reports native import failure without authoring a partial scene fixture.</summary>
        /// <param name="packageName">The failed package name.</param>
        /// <param name="message">Unity's actual failure detail.</param>
        private static void ImportFailed(string packageName, string message) { Finish(new InvalidOperationException(packageName + ": " + message)); }
        /// <summary>Reports cancellation without claiming the fixture was prepared.</summary>
        /// <param name="packageName">The cancelled package name.</param>
        private static void ImportCancelled(string packageName) { Finish(new OperationCanceledException(packageName)); }
        /// <summary>Bounds the otherwise asynchronous native-import wait; no callback survives completion.</summary>
        private static void ImportTimeout() { if (EditorApplication.timeSinceStartup >= _importDeadline) Finish(new TimeoutException("TMP resource import did not finish.")); }
        /// <summary>Authors the fixture after resource readiness and completes the explicitly launched batch process.</summary>
        private static void FinishPreparation()
        {
            try { PrepareScenes(); Finish(null); }
            catch (Exception error) { Finish(error); }
        }
        /// <summary>Releases native callbacks and records the batch outcome without taking over a foreground Editor.</summary>
        /// <param name="error">The actual failure, or null for completed preparation.</param>
        private static void Finish(Exception error)
        {
            AssetDatabase.importPackageCompleted -= Imported; AssetDatabase.importPackageFailed -= ImportFailed;
            AssetDatabase.importPackageCancelled -= ImportCancelled; EditorApplication.update -= ImportTimeout;
            if (error != null) Debug.LogException(error);
            if (Application.isBatchMode) EditorApplication.Exit(error == null ? 0 : 1);
        }

        /// <summary>Creates only explicitly disposable scenes after actual imported TMP settings exist.</summary>
        private static void PrepareScenes()
        {
            Guard();
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0) throw new InvalidOperationException("TMP resources are not installed.");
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
            PlayerSettings.runInBackground = true;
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
