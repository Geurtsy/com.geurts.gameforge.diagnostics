// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Public logging facade used by Geurts systems to send runtime diagnostics through Quantum Console.
    /// </summary>
    public static class GeurtsLogger
    {
        private static GeurtsQuantumConsoleLogSink _quantumConsoleLogSink;
        private static bool _includeInfoStackTraces;
        private static bool _includeWarningStackTraces;
        private static bool _includeErrorStackTraces = true;

        /// <summary>
        /// Gets whether the logging facade has a Quantum Console sink configured.
        /// </summary>
        public static bool IsConfigured => _quantumConsoleLogSink != null;

        /// <summary>
        /// Configures the logging facade with the active Quantum Console sink and stack trace capture settings.
        /// </summary>
        /// <param name="quantumConsoleLogSink">The Quantum Console sink that receives formatted diagnostics.</param>
        /// <param name="includeInfoStackTraces">Whether info logs should capture stack traces.</param>
        /// <param name="includeWarningStackTraces">Whether warning logs should capture stack traces.</param>
        /// <param name="includeErrorStackTraces">Whether error logs should capture stack traces.</param>
        public static void Configure(
            GeurtsQuantumConsoleLogSink quantumConsoleLogSink,
            bool includeInfoStackTraces,
            bool includeWarningStackTraces,
            bool includeErrorStackTraces)
        {
            if (quantumConsoleLogSink == null)
            {
                throw new ArgumentNullException(nameof(quantumConsoleLogSink));
            }

            _quantumConsoleLogSink = quantumConsoleLogSink;
            _includeInfoStackTraces = includeInfoStackTraces;
            _includeWarningStackTraces = includeWarningStackTraces;
            _includeErrorStackTraces = includeErrorStackTraces;
        }

        /// <summary>
        /// Clears the active logging configuration without destroying any Unity objects.
        /// </summary>
        public static void ClearConfiguration()
        {
            _quantumConsoleLogSink = null;
            _includeInfoStackTraces = false;
            _includeWarningStackTraces = false;
            _includeErrorStackTraces = true;
        }

        /// <summary>
        /// Logs an informational diagnostics message through the Geurts logging pipeline.
        /// </summary>
        /// <param name="message">The message to log.</param>
        /// <param name="category">The diagnostics category assigned to the message.</param>
        /// <param name="context">The optional Unity object context associated with the message.</param>
        public static void LogInfo(string message, GEURTS_LOG_CATEGORY category, UnityEngine.Object context = null)
        {
            Log(message, GEURTS_LOG_SEVERITY.INFO, category, context);
        }

        /// <summary>
        /// Logs a warning diagnostics message through the Geurts logging pipeline.
        /// </summary>
        /// <param name="message">The message to log.</param>
        /// <param name="category">The diagnostics category assigned to the message.</param>
        /// <param name="context">The optional Unity object context associated with the message.</param>
        public static void LogWarning(string message, GEURTS_LOG_CATEGORY category, UnityEngine.Object context = null)
        {
            Log(message, GEURTS_LOG_SEVERITY.WARNING, category, context);
        }

        /// <summary>
        /// Logs an error diagnostics message through the Geurts logging pipeline.
        /// </summary>
        /// <param name="message">The message to log.</param>
        /// <param name="category">The diagnostics category assigned to the message.</param>
        /// <param name="context">The optional Unity object context associated with the message.</param>
        public static void LogError(string message, GEURTS_LOG_CATEGORY category, UnityEngine.Object context = null)
        {
            Log(message, GEURTS_LOG_SEVERITY.ERROR, category, context);
        }

        /// <summary>
        /// Logs a diagnostics message with an explicit severity and category through the Geurts logging pipeline.
        /// </summary>
        /// <param name="message">The message to log.</param>
        /// <param name="severity">The severity assigned to the message.</param>
        /// <param name="category">The diagnostics category assigned to the message.</param>
        /// <param name="context">The optional Unity object context associated with the message.</param>
        public static void Log(
            string message,
            GEURTS_LOG_SEVERITY severity,
            GEURTS_LOG_CATEGORY category,
            UnityEngine.Object context = null)
        {
            GeurtsQuantumConsoleLogSink logSink = _quantumConsoleLogSink;

            if (logSink == null)
            {
                return;
            }

            GeurtsLogEntry entry = new GeurtsLogEntry(
                DateTime.UtcNow,
                message,
                severity,
                category,
                context,
                ShouldCaptureStackTrace(severity) ? Environment.StackTrace : string.Empty,
                Time.frameCount,
                GetActiveSceneName());

            logSink.Emit(entry);
        }

        private static bool ShouldCaptureStackTrace(GEURTS_LOG_SEVERITY severity)
        {
            switch (severity)
            {
                case GEURTS_LOG_SEVERITY.INFO:
                    return _includeInfoStackTraces;
                case GEURTS_LOG_SEVERITY.WARNING:
                    return _includeWarningStackTraces;
                case GEURTS_LOG_SEVERITY.ERROR:
                    return _includeErrorStackTraces;
                default:
                    return false;
            }
        }

        private static string GetActiveSceneName()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            return activeScene.IsValid() ? activeScene.name : GeurtsLogEntry.UNKNOWN_SCENE_NAME;
        }
    }
}
