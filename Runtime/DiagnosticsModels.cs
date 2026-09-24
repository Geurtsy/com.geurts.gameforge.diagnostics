// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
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
    public sealed class DiagnosticsRow
    {
        public DiagnosticsRecord Record;
        public int Count = 1;
    }
    [Serializable]
    public sealed class DiagnosticsFilter
    {
        public List<string> Topics = new List<string>();
        public bool Info;
        public bool Warning = true, Error = true;
        /// <summary>Classification is applied before overrides. Selected topics match with OR semantics.</summary>
        public bool Allows(DiagnosticsRecord record, FORGE_AUDIENCE tab)
        {
            if (tab == FORGE_AUDIENCE.PLAYER && record.Audience != FORGE_AUDIENCE.PLAYER) return false;
            if (record.Response) return true;
            if (record.Severity == FORGE_SEVERITY.INFO ? Info : record.Severity == FORGE_SEVERITY.WARNING ? Warning : Error) return true;
            foreach (string topic in record.Topics) if (Topics.Exists(x => string.Equals(x, topic, StringComparison.OrdinalIgnoreCase))) return true;
            return false;
        }
    }
    [Serializable]
    public sealed class DiagnosticsTopic
    {
        [ReadOnly] public string Name;
        [ReadOnly] public Color Assigned;
        public Color Colour;
    }
    [Serializable]
    public sealed class DiagnosticsPreferences
    {
        [BoxGroup("Console"), Tooltip("The Player tab only shows explicitly player-classified records.")]
        public FORGE_AUDIENCE LastTab;
        [BoxGroup("History"), Tooltip("Maximum loaded records, not retained history. -1 means unlimited and can affect performance.")]
        public int LoadedHistoryLimit = 1000;
        [BoxGroup("History")] public bool GroupConsecutiveRepeats;
        [BoxGroup("Filters")] public DiagnosticsFilter Player = new DiagnosticsFilter(), Developer = new DiagnosticsFilter();
        [BoxGroup("Topic colours")] public List<DiagnosticsTopic> TopicColours = new List<DiagnosticsTopic>();
        [BoxGroup("Performance overlay")] public bool FramesPerSecond, ProcessMemory, SystemMemory, GpuUtilization, GraphicsMemory, Ping;
        [BoxGroup("Performance overlay"), Tooltip("Automatically fits the overlay to its current metric content. Dragging the resize grip turns this off.")]
        public bool OverlayAutoSize = true;
        [BoxGroup("Performance overlay"), Tooltip("Saved pixel offset from the top-right corner of the runtime canvas.")]
        public Vector2 OverlayPosition = new Vector2(-16, -16);
        [BoxGroup("Performance overlay"), Tooltip("Saved manual overlay size used when automatic fitting is disabled.")]
        public Vector2 OverlaySize = new Vector2(410, 210);
        [BoxGroup("Performance overlay"), Range(0, 100), LabelText("Background transparency (%)"), Tooltip("0% is solid; 100% is clear. Metric text and drag/resize handles stay readable.")]
        public float OverlayBackgroundTransparency = 12;
        [BoxGroup("Compatibility"), Tooltip("Retained from Diagnostics 0.2.0.")] public string TestMessage = "Hello from Geurts Game Forge Diagnostics";
        public DiagnosticsFilter Filter => LastTab == FORGE_AUDIENCE.PLAYER ? Player : Developer;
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
            if (LastTab != FORGE_AUDIENCE.PLAYER && LastTab != FORGE_AUDIENCE.DEVELOPER) LastTab = FORGE_AUDIENCE.PLAYER;
            if (LoadedHistoryLimit == 0 || LoadedHistoryLimit < -1) LoadedHistoryLimit = 1000;
            if (!Finite(OverlayPosition)) OverlayPosition = new Vector2(-16, -16);
            if (!Finite(OverlaySize) || OverlaySize.x < 220 || OverlaySize.y < 60) OverlaySize = new Vector2(410, 210);
            OverlayBackgroundTransparency = float.IsNaN(OverlayBackgroundTransparency) || float.IsInfinity(OverlayBackgroundTransparency)
                ? 12 : Mathf.Clamp(OverlayBackgroundTransparency, 0, 100);
        }
        private static bool Finite(Vector2 value) => !float.IsNaN(value.x) && !float.IsInfinity(value.x) && !float.IsNaN(value.y) && !float.IsInfinity(value.y);
    }
}
