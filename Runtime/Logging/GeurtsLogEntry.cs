// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
using System;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Immutable runtime diagnostic entry containing the minimum context needed for Milestone 001 logging.
    /// </summary>
    public readonly struct GeurtsLogEntry
    {
        /// <summary>
        /// Fallback message used when a null, empty, or whitespace-only message is supplied.
        /// </summary>
        public const string EMPTY_MESSAGE_TEXT = "<No diagnostics message>";

        /// <summary>
        /// Fallback scene name used when Unity has no valid active scene name available.
        /// </summary>
        public const string UNKNOWN_SCENE_NAME = "Unknown";

        /// <summary>
        /// Gets the UTC timestamp captured when the log entry was created.
        /// </summary>
        public DateTime TimestampUtc { get; }

        /// <summary>
        /// Gets the human-readable diagnostic message.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Gets the severity level assigned to the diagnostic message.
        /// </summary>
        public GEURTS_LOG_SEVERITY Severity { get; }

        /// <summary>
        /// Gets the system category assigned to the diagnostic message.
        /// </summary>
        public GEURTS_LOG_CATEGORY Category { get; }

        /// <summary>
        /// Gets the optional Unity object context associated with the message.
        /// </summary>
        public UnityEngine.Object Context { get; }

        /// <summary>
        /// Gets the optional stack trace captured for the message.
        /// </summary>
        public string StackTrace { get; }

        /// <summary>
        /// Gets the Unity frame count captured when the message was logged.
        /// </summary>
        public int FrameCount { get; }

        /// <summary>
        /// Gets the active scene name captured when the message was logged.
        /// </summary>
        public string SceneName { get; }

        /// <summary>
        /// Gets whether this entry has a Unity object context.
        /// </summary>
        public bool HasContext => Context != null;

        /// <summary>
        /// Gets whether this entry has a captured stack trace.
        /// </summary>
        public bool HasStackTrace => !string.IsNullOrEmpty(StackTrace);

        /// <summary>
        /// Creates an immutable diagnostic log entry.
        /// </summary>
        /// <param name="timestampUtc">The UTC timestamp for the entry.</param>
        /// <param name="message">The human-readable diagnostic message.</param>
        /// <param name="severity">The severity level assigned to the entry.</param>
        /// <param name="category">The system category assigned to the entry.</param>
        /// <param name="context">The optional Unity object context for the entry.</param>
        /// <param name="stackTrace">The optional stack trace for the entry.</param>
        /// <param name="frameCount">The Unity frame count for the entry.</param>
        /// <param name="sceneName">The active scene name for the entry.</param>
        public GeurtsLogEntry(
            DateTime timestampUtc,
            string message,
            GEURTS_LOG_SEVERITY severity,
            GEURTS_LOG_CATEGORY category,
            UnityEngine.Object context,
            string stackTrace,
            int frameCount,
            string sceneName)
        {
            TimestampUtc = timestampUtc.Kind == DateTimeKind.Utc
                ? timestampUtc
                : timestampUtc.ToUniversalTime();

            Message = string.IsNullOrWhiteSpace(message) ? EMPTY_MESSAGE_TEXT : message;
            Severity = severity;
            Category = category;
            Context = context;
            StackTrace = stackTrace ?? string.Empty;
            FrameCount = Math.Max(0, frameCount);
            SceneName = string.IsNullOrWhiteSpace(sceneName) ? UNKNOWN_SCENE_NAME : sceneName;
        }
    }
}
