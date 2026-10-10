// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using NUnit.Framework;
using QFSW.QC;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Input Focus behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsInputFocusTests
    {
        /// <summary>Asserts diagnostics Lease Keeps Focus When Scene Transition Releases Its Lease using isolated fixture state.</summary>
        [Test] public void DiagnosticsLeaseKeepsFocusWhenSceneTransitionReleasesItsLease()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Gameplay"); map.AddAction("Move", binding: "<Keyboard>/space"); asset.AddActionMap(map); map.Enable();
            var root = new GameObject("Console focus fixture"); root.SetActive(false);
            DiagnosticsConsoleConnection connection = null; ForgeInputSuspensionLease transition = null;
            try
            {
                var console = root.AddComponent<QuantumConsole>(); connection = new DiagnosticsConsoleConnection(console, new[] { asset });
                transition = ForgeInputSuspension.Acquire(new[] { map }); connection.PauseInput(); transition.Dispose();
                Assert.That(map.enabled, Is.False, "Console still owns focus after the transition releases input.");
                connection.Dispose(); Assert.That(map.enabled, Is.True, "Stopping Diagnostics restores only its owned input lease.");
                connection.Dispose();
            }
            finally { connection?.Dispose(); transition?.Dispose(); Object.DestroyImmediate(root); Object.DestroyImmediate(asset); }
        }
    }
}
