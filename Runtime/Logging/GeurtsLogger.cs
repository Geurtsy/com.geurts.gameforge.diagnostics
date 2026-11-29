// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;
namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Source-compatible facade using God; captures only through the optional Diagnostics provider.</summary>
    public static class GeurtsLogger
    {
        private static readonly System.Collections.Generic.Dictionary<GEURTS_LOG_CATEGORY, string[]> _topics = BuildTopics();
        /// <summary>Builds a one-element array containing the Forge topic named for the category.</summary>
        /// <param name="category">The category flag to map.</param>
        /// <returns>The category's Forge topic array.</returns>
        private static string[] BuildTopic(GEURTS_LOG_CATEGORY category) => new[] { category.ToString() };
        /// <summary>Builds the topic lookup table for the defined log categories.</summary>
        /// <returns>The precomputed topic arrays keyed by category.</returns>
        private static System.Collections.Generic.Dictionary<GEURTS_LOG_CATEGORY, string[]> BuildTopics()
        {
            var result = new System.Collections.Generic.Dictionary<GEURTS_LOG_CATEGORY, string[]>();
            foreach (GEURTS_LOG_CATEGORY category in System.Enum.GetValues(typeof(GEURTS_LOG_CATEGORY))) result[category] = BuildTopic(category);
            return result;
        }
        public static bool IsConfigured => ForgeLog.CaptureAvailable;
        /// <summary>Compatibility no-op: logging no longer requires a scene-owned sink.</summary>
        /// <param name="quantumConsoleLogSink">Caller-supplied GeurtsQuantumConsoleLogSink input selecting the quantum console log sink for this operation.</param>
        /// <param name="includeInfoStackTraces">Caller-supplied bool input selecting the include info stack traces for this operation.</param>
        /// <param name="includeWarningStackTraces">Caller-supplied bool input selecting the include warning stack traces for this operation.</param>
        /// <param name="includeErrorStackTraces">Caller-supplied bool input selecting the include error stack traces for this operation.</param>
        [System.Obsolete("Use ForgeLog; God owns the capture provider.")]
        public static void Configure(GeurtsQuantumConsoleLogSink quantumConsoleLogSink, bool includeInfoStackTraces, bool includeWarningStackTraces, bool includeErrorStackTraces) { }
        /// <summary>Compatibility no-op: callers cannot withdraw another owner's provider.</summary>
        [System.Obsolete("God owns logging lifetime.")]
        public static void ClearConfiguration() { }
        /// <summary>Writes information with Developer classification and a shared category topic.</summary>
        /// <param name="message">Caller-supplied string input selecting the message for this operation.</param>
        /// <param name="category">Caller-supplied GEURTS_LOG_CATEGORY input selecting the category for this operation.</param>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        public static void LogInfo(string message, GEURTS_LOG_CATEGORY category, Object context = null) => Log(message, GEURTS_LOG_SEVERITY.INFO, category, context);
        /// <summary>Writes a legacy warning through shared logging.</summary>
        /// <param name="message">Caller-supplied string input selecting the message for this operation.</param>
        /// <param name="category">Caller-supplied GEURTS_LOG_CATEGORY input selecting the category for this operation.</param>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        public static void LogWarning(string message, GEURTS_LOG_CATEGORY category, Object context = null) => Log(message, GEURTS_LOG_SEVERITY.WARNING, category, context);
        /// <summary>Writes a legacy error through shared logging.</summary>
        /// <param name="message">Caller-supplied string input selecting the message for this operation.</param>
        /// <param name="category">Caller-supplied GEURTS_LOG_CATEGORY input selecting the category for this operation.</param>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        public static void LogError(string message, GEURTS_LOG_CATEGORY category, Object context = null) => Log(message, GEURTS_LOG_SEVERITY.ERROR, category, context);
        /// <summary>Maps the old category to a topic without main-thread-only calls.</summary>
        /// <param name="message">Caller-supplied string input selecting the message for this operation.</param>
        /// <param name="severity">Caller-supplied GEURTS_LOG_SEVERITY input selecting the severity for this operation.</param>
        /// <param name="category">Caller-supplied GEURTS_LOG_CATEGORY input selecting the category for this operation.</param>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        public static void Log(string message, GEURTS_LOG_SEVERITY severity, GEURTS_LOG_CATEGORY category, Object context = null)
        {
            if (!ForgeLog.CaptureAvailable || ForgeLog.IsForwarding) return;
            if (!_topics.TryGetValue(category, out var topic)) topic = _topics[GEURTS_LOG_CATEGORY.DIAGNOSTICS];
            if (severity == GEURTS_LOG_SEVERITY.ERROR) ForgeLog.Error(message, FORGE_AUDIENCE.DEVELOPER, context, topic);
            else if (severity == GEURTS_LOG_SEVERITY.WARNING) ForgeLog.Warning(message, FORGE_AUDIENCE.DEVELOPER, context, topic);
            else ForgeLog.Info(message, FORGE_AUDIENCE.DEVELOPER, context, topic);
        }
    }
}
