// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Project logging facade. It always preserves Unity Console output and safely falls back before Diagnostics starts.</summary>
    public static class DiagnosticsLog
    {
        public static void Info(string message, DiagnosticsAudience audience = DiagnosticsAudience.Developer, params string[] topics) => Write(message, DiagnosticsSeverity.Info, audience, topics, null);
        public static void Warning(string message, DiagnosticsAudience audience = DiagnosticsAudience.Developer, params string[] topics) => Write(message, DiagnosticsSeverity.Warning, audience, topics, null);
        public static void Error(string message, DiagnosticsAudience audience = DiagnosticsAudience.Developer, params string[] topics) => Write(message, DiagnosticsSeverity.Error, audience, topics, null);
        public static void Info(string message, Object context, DiagnosticsAudience audience = DiagnosticsAudience.Developer, params string[] topics) => Write(message, DiagnosticsSeverity.Info, audience, topics, context);

        private static void Write(string message, DiagnosticsSeverity severity, DiagnosticsAudience audience, string[] topics, Object context)
        {
            // The Unity callback captures this once; do not write directly to the service here.
            string decorated = DiagnosticsRuntime.Encode(message, audience, topics);
            if (severity == DiagnosticsSeverity.Warning) Debug.LogWarning(decorated, context);
            else if (severity == DiagnosticsSeverity.Error) Debug.LogError(decorated, context);
            else Debug.Log(decorated, context);
        }
    }
}
