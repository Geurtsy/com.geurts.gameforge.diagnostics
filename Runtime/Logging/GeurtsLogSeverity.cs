// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Defines the severity level assigned to a Geurts diagnostics log entry.
    /// </summary>
    public enum GEURTS_LOG_SEVERITY
    {
        /// <summary>
        /// Informational runtime message used for normal diagnostic visibility.
        /// </summary>
        INFO = 0,

        /// <summary>
        /// Warning message used when behaviour may need attention but execution can continue.
        /// </summary>
        WARNING = 1,

        /// <summary>
        /// Error message used when behaviour failed, became unsafe, or requires investigation.
        /// </summary>
        ERROR = 2
    }
}
