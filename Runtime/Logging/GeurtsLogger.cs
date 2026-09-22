// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;
namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Source-compatible facade using God; preserves Unity output before startup and after shutdown.</summary>
    public static class GeurtsLogger
    {
        public static bool IsConfigured => ForgeLog.CaptureAvailable;
        /// <summary>Compatibility no-op: logging no longer requires a scene-owned sink.</summary>
        [System.Obsolete("Use ForgeLog; God owns the capture provider.")]
        public static void Configure(GeurtsQuantumConsoleLogSink quantumConsoleLogSink, bool includeInfoStackTraces, bool includeWarningStackTraces, bool includeErrorStackTraces) { }
        /// <summary>Compatibility no-op: callers cannot withdraw another owner's provider.</summary>
        [System.Obsolete("God owns logging lifetime.")]
        public static void ClearConfiguration() { }
        /// <summary>Writes information with Developer classification and a shared category topic.</summary>
        public static void LogInfo(string message, GEURTS_LOG_CATEGORY category, Object context = null) => Log(message, GEURTS_LOG_SEVERITY.INFO, category, context);
        /// <summary>Writes a legacy warning through shared logging.</summary>
        public static void LogWarning(string message, GEURTS_LOG_CATEGORY category, Object context = null) => Log(message, GEURTS_LOG_SEVERITY.WARNING, category, context);
        /// <summary>Writes a legacy error through shared logging.</summary>
        public static void LogError(string message, GEURTS_LOG_CATEGORY category, Object context = null) => Log(message, GEURTS_LOG_SEVERITY.ERROR, category, context);
        /// <summary>Maps the old category to a topic without main-thread-only calls.</summary>
        public static void Log(string message, GEURTS_LOG_SEVERITY severity, GEURTS_LOG_CATEGORY category, Object context = null)
        {
            string topic = category.ToString(); ForgeLog.RegisterTopics(topic);
            if (severity == GEURTS_LOG_SEVERITY.ERROR) ForgeLog.Error(message, FORGE_AUDIENCE.DEVELOPER, context, topic);
            else if (severity == GEURTS_LOG_SEVERITY.WARNING) ForgeLog.Warning(message, FORGE_AUDIENCE.DEVELOPER, context, topic);
            else ForgeLog.Info(message, FORGE_AUDIENCE.DEVELOPER, context, topic);
        }
    }
}
