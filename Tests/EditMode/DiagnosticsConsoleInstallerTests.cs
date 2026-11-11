// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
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
using UnityEngine.TestTools;
namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Console Installer behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsConsoleInstallerTests
    {
        private Scene _scene;
        private SceneSetup[] _setup;
        private bool _generatedExisted;
        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup()
        {
            _setup = EditorSceneManager.GetSceneManagerSetup();
            _generatedExisted = Directory.Exists("Assets/_Generated/GeurtsGameForge");
            _scene = EditorSceneManager.NewPreviewScene();
        }
        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown] public void Cleanup()
        {
            ConsoleSetupConfirmation.OpenedForTests = null;
            if (_scene.IsValid() && _scene.isLoaded) EditorSceneManager.ClosePreviewScene(_scene);
            if (!_generatedExisted) AssetDatabase.DeleteAsset("Assets/_Generated/GeurtsGameForge");

        }
        /// <summary>Asserts installer Is Idempotent And Retains Passive Legacy References using isolated fixture state.</summary>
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
        /// <summary>Asserts duplicate Event Systems Are Reported Without Deleting User Roots using isolated fixture state.</summary>
        [Test] public void DuplicateEventSystemsAreReportedWithoutDeletingUserRoots()
        {
            for (int index = 0; index < 2; index++)
            { var root = new GameObject("Authored input " + index, typeof(EventSystem)); SceneManager.MoveGameObjectToScene(root, _scene); }
            Assert.Throws<InvalidOperationException>(() => DiagnosticsConsoleInstaller.ValidateScene(_scene));
            Assert.That(DiagnosticsConsoleInstaller.Components<EventSystem>(_scene).Length, Is.EqualTo(2));
        }
        /// <summary>Asserts loaded Scene Conflict Is Preserved And Reported using isolated fixture state.</summary>
        [Test] public void LoadedSceneConflictIsPreservedAndReported()
        {
            var root = new GameObject("Authored gameplay input", typeof(EventSystem)); SceneManager.MoveGameObjectToScene(root, _scene);
            Assert.Throws<InvalidOperationException>(() => DiagnosticsConsoleInstaller.ValidateOtherLoadedScenes(new[] { _scene }));
            Assert.That(root, Is.Not.Null); Assert.That(root.scene, Is.EqualTo(_scene));
        }
        /// <summary>Asserts console Review Defaults To Cancel On Close using isolated fixture state.</summary>
        [Test] public void ConsoleReviewDefaultsToCancelOnClose()
        {
            ConsoleSetupConfirmation.OpenedForTests = window => window.Close();
            Assert.That(ConsoleSetupConfirmation.Confirm("Fixture review"), Is.False);
            Assert.That(_scene.GetRootGameObjects().Length, Is.Zero);
        }

        /// <summary>Prevents nested modal dispatch and duplicate reviews while retaining cancellation and cleanup.</summary>
        [UnityTest] public IEnumerator ConsoleReviewWaitsForEventDispatchAndRejectsDuplicates()
        {
            bool returnedFromRequest = false;
            ConsoleSetupConfirmation.OpenedForTests = window =>
            {
                Assert.That(returnedFromRequest, Is.True, "The requesting event must finish before opening the modal.");
                window.Close();
            };
            var review = ConsoleSetupConfirmation.ConfirmAsync("Deferred fixture review");
            Assert.That(review.IsCompleted, Is.False);
            Assert.That(ConsoleSetupConfirmation.IsBusy, Is.True);
            Assert.Throws<InvalidOperationException>(() => ConsoleSetupConfirmation.ConfirmAsync("Duplicate review"));
            returnedFromRequest = true;
            while (!review.IsCompleted) yield return null;
            Assert.That(review.GetAwaiter().GetResult(), Is.False);
            Assert.That(ConsoleSetupConfirmation.IsBusy, Is.False);
            Assert.That(_scene.GetRootGameObjects().Length, Is.Zero);
        }
    }
}
