// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.Diagnostics.Editor;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using QFSW.QC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
namespace Geurts.GameForge.Diagnostics.Tests
{
    public sealed class DiagnosticsConsoleInstallerTests
    {
        private Scene _scene;
        private SceneSetup[] _setup;
        private bool _generatedExisted;
        [SetUp] public void Setup()
        {
            _setup = EditorSceneManager.GetSceneManagerSetup();
            _generatedExisted = Directory.Exists("Assets/_Generated/GeurtsGameForge");
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }
        [TearDown] public void Cleanup()
        {
            ConsoleSetupConfirmation.OpenedForTests = null;
            if (_scene.IsValid() && _scene.isLoaded) EditorSceneManager.CloseScene(_scene, true);
            if (!_generatedExisted) AssetDatabase.DeleteAsset("Assets/_Generated/GeurtsGameForge");
            if (_setup != null && _setup.Any(scene => scene.isActive && scene.isLoaded && !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(_setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        [Test] public void InstallerIsIdempotentAndRetainsPassiveLegacyReferences()
        {
            var legacyRoot = new GameObject("Legacy authored bridge"); SceneManager.MoveGameObjectToScene(legacyRoot, _scene);
            var legacy = legacyRoot.AddComponent<DeveloperConsoleBridge>();
            var prefab = DiagnosticsConsoleInstaller.FindPrefab();
            Assert.That(DiagnosticsConsoleInstaller.EnsureInScene(_scene, prefab), Is.True);
            var console = DiagnosticsConsoleInstaller.Components<QuantumConsole>(_scene).Single();
            legacy.Configure(console);
            Assert.That(DiagnosticsConsoleInstaller.EnsureInScene(_scene, prefab), Is.False);
            Assert.That(DiagnosticsConsoleInstaller.Components<QuantumConsole>(_scene).Length, Is.EqualTo(1));
            Assert.That(DiagnosticsConsoleInstaller.Components<EventSystem>(_scene).Length, Is.EqualTo(1));
            Assert.That(legacy.ConfiguredConsole, Is.SameAs(console)); Assert.That(legacy, Is.Not.Null);
            var data = new SerializedObject(console);
            Assert.That(data.FindProperty("_singletonMode").boolValue, Is.False);
            Assert.That(data.FindProperty("_interceptDebugLogger").boolValue, Is.False);
            Assert.That(DiagnosticsConsoleInstaller.Components<DiagnosticsConsoleBridge>(_scene).Single().Console, Is.SameAs(console));
        }
        [Test] public void DuplicateEventSystemsAreReportedWithoutDeletingUserRoots()
        {
            for (int index = 0; index < 2; index++)
            { var root = new GameObject("Authored input " + index, typeof(EventSystem)); SceneManager.MoveGameObjectToScene(root, _scene); }
            Assert.Throws<InvalidOperationException>(() => DiagnosticsConsoleInstaller.ValidateScene(_scene));
            Assert.That(DiagnosticsConsoleInstaller.Components<EventSystem>(_scene).Length, Is.EqualTo(2));
        }
        [Test] public void LoadedSceneConflictIsPreservedAndReported()
        {
            var root = new GameObject("Authored gameplay input", typeof(EventSystem)); SceneManager.MoveGameObjectToScene(root, _scene);
            Assert.Throws<InvalidOperationException>(() => DiagnosticsConsoleInstaller.ValidateOtherLoadedScenes());
            Assert.That(root, Is.Not.Null); Assert.That(root.scene, Is.EqualTo(_scene));
        }
        [Test] public void ConsoleReviewDefaultsToCancelOnClose()
        {
            ConsoleSetupConfirmation.OpenedForTests = window => window.Close();
            Assert.That(ConsoleSetupConfirmation.Confirm("Fixture review"), Is.False);
            Assert.That(_scene.GetRootGameObjects().Length, Is.Zero);
        }
    }
}
