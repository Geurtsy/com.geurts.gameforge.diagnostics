// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
using System.Globalization;
using System.Text;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Converts Geurts diagnostics log entries into readable text for Quantum Console and future exports.
    /// </summary>
    public static class GeurtsLogFormatter
    {
        private const int _defaultBuilderCapacity = 256;

        [System.ThreadStatic]
        private static StringBuilder _cachedBuilder;

        /// <summary>
        /// Formats a log entry for Milestone 001 Quantum Console output.
        /// </summary>
        /// <param name="entry">The diagnostic log entry to format.</param>
        /// <returns>A compact console message using the format [Category][Severity] Message.</returns>
        public static string FormatForConsole(GeurtsLogEntry entry)
        {
            StringBuilder builder = GetBuilder();
            AppendConsoleMessage(builder, entry);
            return builder.ToString();
        }

        /// <summary>
        /// Formats a log entry with timestamp, frame, scene, and optional stack trace details.
        /// </summary>
        /// <param name="entry">The diagnostic log entry to format.</param>
        /// <returns>A detailed single-entry diagnostic text block.</returns>
        public static string FormatForDetailedText(GeurtsLogEntry entry)
        {
            StringBuilder builder = GetBuilder();
            builder.Append('[');
            builder.Append(entry.TimestampUtc.ToString("O", CultureInfo.InvariantCulture));
            builder.Append("][Frame ");
            builder.Append(entry.FrameCount.ToString(CultureInfo.InvariantCulture));
            builder.Append("][Scene ");
            builder.Append(entry.SceneName);
            builder.Append("] ");
            AppendConsoleMessage(builder, entry);

            if (entry.HasStackTrace)
            {
                builder.AppendLine();
                builder.Append(entry.StackTrace);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Converts a log severity enum value to a compact display name.
        /// </summary>
        /// <param name="severity">The severity value to display.</param>
        /// <returns>A readable severity label.</returns>
        public static string GetSeverityDisplayName(GEURTS_LOG_SEVERITY severity)
        {
            switch (severity)
            {
                case GEURTS_LOG_SEVERITY.WARNING:
                    return "Warning";
                case GEURTS_LOG_SEVERITY.ERROR:
                    return "Error";
                case GEURTS_LOG_SEVERITY.INFO:
                default:
                    return "Info";
            }
        }

        /// <summary>
        /// Converts a log category enum value to a compact display name.
        /// </summary>
        /// <param name="category">The category value to display.</param>
        /// <returns>A readable category label.</returns>
        public static string GetCategoryDisplayName(GEURTS_LOG_CATEGORY category)
        {
            switch (category)
            {
                case GEURTS_LOG_CATEGORY.CORE:
                    return "Core";
                case GEURTS_LOG_CATEGORY.DIAGNOSTICS:
                    return "Diagnostics";
                case GEURTS_LOG_CATEGORY.PERFORMANCE:
                    return "Performance";
                case GEURTS_LOG_CATEGORY.MULTIPLAYER:
                    return "Multiplayer";
                case GEURTS_LOG_CATEGORY.ARTIFICIAL_INTELLIGENCE:
                    return "Artificial Intelligence";
                case GEURTS_LOG_CATEGORY.GAMEPLAY:
                    return "Gameplay";
                case GEURTS_LOG_CATEGORY.USER_INTERFACE:
                    return "User Interface";
                case GEURTS_LOG_CATEGORY.AUDIO:
                    return "Audio";
                case GEURTS_LOG_CATEGORY.SAVE_LOAD:
                    return "Save Load";
                case GEURTS_LOG_CATEGORY.SCENE_LOADING:
                    return "Scene Loading";
                case GEURTS_LOG_CATEGORY.INPUT:
                    return "Input";
                case GEURTS_LOG_CATEGORY.SETTINGS:
                    return "Settings";
                case GEURTS_LOG_CATEGORY.BUG_REPORTS:
                    return "Bug Reports";
                default:
                    return category.ToString();
            }
        }

        /// <summary>Appends the console-facing text for a structured log entry to the supplied builder.</summary>
        /// <param name="builder">The destination text builder.</param>
        /// <param name="entry">The log entry to format.</param>
        private static void AppendConsoleMessage(StringBuilder builder, GeurtsLogEntry entry)
        {
            builder.Append('[');
            builder.Append(GetCategoryDisplayName(entry.Category));
            builder.Append("][");
            builder.Append(GetSeverityDisplayName(entry.Severity));
            builder.Append("] ");
            builder.Append(entry.Message);
        }

        /// <summary>Gets an empty reusable builder for the current logging thread.</summary>
        /// <returns>The builder to use for the next log message.</returns>
        private static StringBuilder GetBuilder()
        {
            if (_cachedBuilder == null)
            {
                _cachedBuilder = new StringBuilder(_defaultBuilderCapacity);
            }
            else
            {
                _cachedBuilder.Length = 0;
            }

            return _cachedBuilder;
        }
    }
}
