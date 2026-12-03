// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>A captured log record retaining its audience, severity, topic, timestamp and contextual evidence.</summary>
    [Serializable]
    public sealed class DiagnosticsRecord
    {
        public long Sequence, UtcTicks;
        public string Message, Details, ContextName;
        public FORGE_SEVERITY Severity;
        public FORGE_AUDIENCE Audience;
        public string[] Topics = Array.Empty<string>();
        public bool Response;
        [NonSerialized] public UnityEngine.Object Context;
    }
    /// <summary>A presentation row grouping captured records while retaining their individual history identities.</summary>
    public sealed class DiagnosticsRow
    {
        public DiagnosticsRecord Record;
        public int Count = 1;
    }
    /// <summary>Audience-specific severity, topic and search preferences used to select visible captured records.</summary>
    [Serializable]
    public sealed class DiagnosticsFilter
    {
        public List<string> Topics = new List<string>();
        public bool Info;
        public bool Warning = true, Error = true;
        /// <summary>Classification is applied before overrides. Selected topics match with OR semantics.</summary>
        /// <param name="record">Caller-supplied DiagnosticsRecord input selecting the record for this operation.</param>
        /// <param name="tab">Caller-supplied FORGE_AUDIENCE input selecting the tab for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Allows(DiagnosticsRecord record, FORGE_AUDIENCE tab)
        {
            if (tab == FORGE_AUDIENCE.PLAYER && record.Audience != FORGE_AUDIENCE.PLAYER) return false;
            if (record.Response) return true;
            if (record.Severity == FORGE_SEVERITY.INFO ? Info : record.Severity == FORGE_SEVERITY.WARNING ? Warning : Error) return true;
            foreach (string topic in record.Topics)
                foreach (string selected in Topics)
                    if (string.Equals(selected, topic, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
    /// <summary>A named Diagnostics topic and its authored or assigned presentation colour.</summary>
    [Serializable]
    public sealed class DiagnosticsTopic
    {
        [ReadOnly] public string Name;
        [ReadOnly] public Color Assigned;
        public Color Colour;
    }
    /// <summary>Per-module console audience, history, filter, topic and performance-overlay preferences, validated before use or persistence.</summary>
    [Serializable]
    public sealed class DiagnosticsPreferences : IValidatedBrickSettings
    {
        [ForgeSection("Console"), BoxGroup("Console/Values", false), Tooltip("The Player tab only shows explicitly player-classified records.")]
        public FORGE_AUDIENCE LastTab;
        [ForgeSection("History"), BoxGroup("History/Values", false), Tooltip("Maximum loaded records, not retained history. -1 means unlimited and can affect performance.")]
        public int LoadedHistoryLimit = 1000;
        [ForgeSection("History"), BoxGroup("History/Values", false)] public bool GroupConsecutiveRepeats;
        [ForgeSection("Filters"), BoxGroup("Filters/Values", false)] public DiagnosticsFilter Player = new DiagnosticsFilter(), Developer = new DiagnosticsFilter();
        [ForgeSection("Topic colours"), BoxGroup("Topic colours/Values", false)] public List<DiagnosticsTopic> TopicColours = new List<DiagnosticsTopic>();
        [ForgeSection("Performance overlay"), BoxGroup("Performance overlay/Values", false)] public bool FramesPerSecond, ProcessMemory, SystemMemory, GpuUtilization, GraphicsMemory, Ping;
        [ForgeSection("Performance overlay"), BoxGroup("Performance overlay/Values", false), Tooltip("Automatically fits the overlay to its current metric content. Dragging the resize grip turns this off.")]
        public bool OverlayAutoSize = true;
        [ForgeSection("Performance overlay"), BoxGroup("Performance overlay/Values", false), Tooltip("Saved pixel offset from the top-right corner of the runtime canvas.")]
        public Vector2 OverlayPosition = new Vector2(-16, -16);
        [ForgeSection("Performance overlay"), BoxGroup("Performance overlay/Values", false), Tooltip("Saved manual overlay size used when automatic fitting is disabled.")]
        public Vector2 OverlaySize = new Vector2(410, 210);
        [ForgeSection("Performance overlay"), BoxGroup("Performance overlay/Values", false), Range(0, 100), LabelText("Background transparency (%)"), Tooltip("0% is solid; 100% is clear. Metric text and drag/resize handles stay readable.")]
        public float OverlayBackgroundTransparency = 12;
        [ForgeSection("Compatibility"), BoxGroup("Compatibility/Values", false), Tooltip("Retained from Diagnostics 0.2.0.")] public string TestMessage = "Hello from Geurts Game Forge Diagnostics";
        public DiagnosticsFilter Filter => LastTab == FORGE_AUDIENCE.PLAYER ? Player : Developer;
        /// <summary>Rejects unsupported saved values before the shared store permits configuration use or persistence.</summary>
        /// <returns>The first blocking preference finding, or null when all saved values are supported.</returns>
        public string ValidateSettings()
        {
            foreach (var issue in DiagnosticsPreferenceRules.Issues(this)) if (!issue.Warning) return issue.Field + ": " + issue.Message;
            return null;
        }
        /// <summary>Restores missing collections without deleting existing settings.</summary>
        public void Validate()
        {
            Player = Player ?? new DiagnosticsFilter(); Developer = Developer ?? new DiagnosticsFilter();
            Player.Topics = Player.Topics ?? new List<string>(); Developer.Topics = Developer.Topics ?? new List<string>();
            TopicColours = TopicColours ?? new List<DiagnosticsTopic>();
            TopicColours.RemoveAll(x => x == null || string.IsNullOrWhiteSpace(x.Name));
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            TopicColours.RemoveAll(x => !names.Add(x.Name));
            Player.Topics.RemoveAll(string.IsNullOrWhiteSpace); Developer.Topics.RemoveAll(string.IsNullOrWhiteSpace);
            if (!DiagnosticsPreferenceRules.ValidAudience(LastTab)) LastTab = FORGE_AUDIENCE.PLAYER;
            if (!DiagnosticsPreferenceRules.ValidHistoryLimit(LoadedHistoryLimit)) LoadedHistoryLimit = 1000;
            if (!DiagnosticsPreferenceRules.Finite(OverlayPosition)) OverlayPosition = new Vector2(-16, -16);
            if (!DiagnosticsPreferenceRules.ValidOverlaySize(OverlaySize)) OverlaySize = new Vector2(410, 210);
            OverlayBackgroundTransparency = !DiagnosticsPreferenceRules.Finite(OverlayBackgroundTransparency)
                ? 12 : Mathf.Clamp(OverlayBackgroundTransparency, 0, 100);
        }
    }
}
