// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Serialized migration shim. Existing scene references survive; only God starts and stops Diagnostics.</summary>
    [Obsolete("Remove this legacy scene component after migration. Enable Diagnostics through God's Brick Manager.")]
    public sealed class GeurtsDiagnosticsManager : MonoBehaviour
    {
        [Tooltip("Serialized settings used by Geurts Diagnostics Manager. Retain existing authored identities when changing related settings.")] [ForgeSection("Migration data"), BoxGroup("Migration data/Values", false), SerializeField] private GeurtsDiagnosticsSettings _settings;
        public static GeurtsDiagnosticsManager Instance { get; private set; }
        public bool IsInitialised => DiagnosticsService.Current != null;
        public bool HasQueuedInitialisationMessage => false;
        public GeurtsDiagnosticsSettings Settings => _settings;
        /// <summary>Registers the active manager instance when no manager has claimed it.</summary>
        private void Awake() { if (!Instance) Instance = this; }
        /// <summary>Clears the legacy instance reference when its owning manager is destroyed.</summary>
        private void OnDestroy() { if (Instance == this) Instance = null; }
        /// <summary>Compatibility no-op; cannot create an independent service.</summary>
        public void Initialise() { }
        /// <summary>Compatibility no-op; cannot stop God's shared service.</summary>
        public void Shutdown() { }
        /// <summary>Retains a legacy asset for migration without activating obsolete defaults.</summary>
        /// <param name="settings">Caller-supplied GeurtsDiagnosticsSettings input selecting the settings for this operation.</param>
        public void SetSettings(GeurtsDiagnosticsSettings settings) { _settings = settings; }
    }
}
