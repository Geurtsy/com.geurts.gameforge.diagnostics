// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using QFSW.QC;
using Geurts.GameForge.God;
namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Legacy adapter; no reflection, competing queues or independent startup.</summary>
    public sealed class GeurtsQuantumConsoleLogSink
    {
        public bool IsQuantumConsoleAvailable => DeveloperConsoleBridge.CurrentConsole != null;
        public bool IsQuantumConsoleProcessorReady => QuantumConsoleProcessor.TableGenerated;
        public bool HasPendingMessages => false;
        public int PendingMessageCount => 0;
        /// <summary>Routes an entry to the active Diagnostics capture provider.</summary>
        /// <param name="entry">Caller-supplied GeurtsLogEntry input selecting the entry for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Emit(GeurtsLogEntry entry) { if (!ForgeLog.CaptureAvailable || ForgeLog.IsForwarding) return false; GeurtsLogger.Log(entry.Message, entry.Severity, entry.Category, entry.Context); return ForgeLog.CaptureAvailable; }
        /// <summary>Routes preformatted text through shared logging.</summary>
        /// <param name="message">Caller-supplied string input selecting the message for this operation.</param>
        /// <param name="severity">Caller-supplied GEURTS_LOG_SEVERITY input selecting the severity for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool TryWriteRaw(string message, GEURTS_LOG_SEVERITY severity) { if (!ForgeLog.CaptureAvailable || ForgeLog.IsForwarding) return false; GeurtsLogger.Log(message, severity, GEURTS_LOG_CATEGORY.DIAGNOSTICS); return ForgeLog.CaptureAvailable; }
        /// <summary>No legacy queue remains; the service owns draining.</summary>
        /// <returns>The int result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public int FlushPendingMessages() => 0;
        /// <summary>No-op: callers cannot delete application history.</summary>
        public void ClearPendingMessages() { }
    }
}
