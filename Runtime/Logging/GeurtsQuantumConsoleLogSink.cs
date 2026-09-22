// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using QFSW.QC;
namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Legacy adapter; no reflection, competing queues or independent startup.</summary>
    public sealed class GeurtsQuantumConsoleLogSink
    {
        public bool IsQuantumConsoleAvailable => QuantumConsole.Instance != null;
        public bool IsQuantumConsoleProcessorReady => QuantumConsoleProcessor.TableGenerated;
        public bool HasPendingMessages => false;
        public int PendingMessageCount => 0;
        /// <summary>Routes an entry to shared logging and Unity fallback.</summary>
        public bool Emit(GeurtsLogEntry entry) { GeurtsLogger.Log(entry.Message, entry.Severity, entry.Category, entry.Context); return true; }
        /// <summary>Routes preformatted text through shared logging.</summary>
        public bool TryWriteRaw(string message, GEURTS_LOG_SEVERITY severity) { GeurtsLogger.Log(message, severity, GEURTS_LOG_CATEGORY.DIAGNOSTICS); return true; }
        /// <summary>No legacy queue remains; the service owns draining.</summary>
        public int FlushPendingMessages() => 0;
        /// <summary>No-op: callers cannot delete application history.</summary>
        public void ClearPendingMessages() { }
    }
}
