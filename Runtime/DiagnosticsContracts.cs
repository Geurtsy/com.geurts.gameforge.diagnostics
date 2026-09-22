// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    public enum DiagnosticsAudience { Player, Developer }
    public enum DiagnosticsSeverity { Info, Warning, Error }
    public enum DiagnosticsCommandKind { Player, Developer, Cheat }
    public enum DiagnosticsCheckStatus { Pass, Warning, Fail, Skipped }

    [Serializable]
    public sealed class DiagnosticsLogRecord
    {
        public long Sequence;
        public string TimestampUtc;
        public string Message;
        public string StackTrace;
        public DiagnosticsSeverity Severity;
        public DiagnosticsAudience Audience;
        public string[] Topics;
        public int RepeatCount = 1;
        public bool IsCommandResponse;
    }

    [Serializable]
    public sealed class DiagnosticsFilterState
    {
        public List<string> Topics = new List<string>();
        public bool AlwaysInfo;
        public bool AlwaysWarning = true;
        public bool AlwaysError = true;
    }

    [Serializable]
    public sealed class DiagnosticsPreferences
    {
        public DiagnosticsAudience LastTab = DiagnosticsAudience.Player;
        public DiagnosticsFilterState Player = new DiagnosticsFilterState();
        public DiagnosticsFilterState Developer = new DiagnosticsFilterState();
        public bool GroupConsecutiveRepeats;
        public int LoadedHistoryLimit = 1000;
        public List<DiagnosticsTopicColour> TopicColours = new List<DiagnosticsTopicColour>();
    }

    [Serializable]
    public sealed class DiagnosticsTopicColour { public string Topic; public Color Colour; }

    public interface IDiagnosticsService
    {
        bool IsDisplayPaused { get; }
        IReadOnlyList<DiagnosticsLogRecord> LoadedRecords { get; }
        IReadOnlyCollection<string> Topics { get; }
        event Action Changed;
        void Log(string message, DiagnosticsSeverity severity, DiagnosticsAudience audience, string[] topics, UnityEngine.Object context = null);
        bool IsVisible(DiagnosticsLogRecord record, DiagnosticsAudience tab);
        void SetDisplayPaused(bool paused);
        void SetLoadedHistoryLimit(int limit);
    }

    public interface IDiagnosticsHealthContributor
    {
        string Id { get; }
        IEnumerable<DiagnosticsCheckResult> RunHealthChecks(bool deep);
    }

    [Serializable]
    public sealed class DiagnosticsCheckResult
    {
        public string Id;
        public DiagnosticsCheckStatus Status;
        public string Details;
        public string NextStep;
    }

    public interface IDiagnosticsInspectable
    {
        string Id { get; }
        string DisplayName { get; }
        DiagnosticsAudience Audience { get; }
        string ReadValue();
    }

    /// <summary>Game-owned hooks keep save, scene and multiplayer policy outside Diagnostics.</summary>
    public interface IDiagnosticsGameplaySessionPolicy
    {
        bool CheatsEnabledForCurrentSession { get; }
        bool IsTestingOverrideActive { get; }
        bool CanEnter(string destinationId, bool noCheatsZone, out string reason);
        bool CanExecuteCheat(bool hasHostAuthority, out string reason);
    }

    public interface IDiagnosticsNetworkMetricsProvider
    {
        bool IsConnected { get; }
        int PingMilliseconds { get; }
    }
}
