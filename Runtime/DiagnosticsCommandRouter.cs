// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Geurts.GameForge.God;
using QFSW.QC;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Routes real QC invocations through a one-use ticket, retaining explicit response audience without stack inspection or vendor edits.</summary>
    [Preserve]
    public sealed class DiagnosticsCommandRouter : IQcPreprocessor
    {
        internal const string DispatchName = "GeurtsGameForge.Diagnostics.InternalDispatch";
        private sealed class Ticket { public string Text; public FORGE_AUDIENCE Audience; public DiagnosticsService Service; public DateTime Created; }
        private static readonly ConcurrentDictionary<string, Ticket> _tickets = new ConcurrentDictionary<string, Ticket>();
        [ThreadStatic] private static int _depth;
        [ThreadStatic] private static QuantumSerializer _serializer;
        public int Priority => int.MaxValue;
        /// <summary>Wraps only the outer invocation. The original command still passes through QC macro expansion, policy checking, parsing and execution.</summary>
        public string Process(string text)
        {
            var service = DiagnosticsService.Current;
            if (service == null || _depth > 0) return text;
            foreach (var entry in _tickets) if ((DateTime.UtcNow - entry.Value.Created).TotalSeconds > 10) _tickets.TryRemove(entry.Key, out _);
            string id = Guid.NewGuid().ToString("N");
            _tickets[id] = new Ticket { Text = text, Audience = service.Preferences.LastTab, Service = service, Created = DateTime.UtcNow };
            return DispatchName + " " + id;
        }
        internal static bool PermittedTicket(string[] parts) => _depth == 0 && parts.Length == 2 && _tickets.TryGetValue(parts[1], out var ticket) && ReferenceEquals(ticket.Service, DiagnosticsService.Current);
        [Command(DispatchName), Preserve]
        private static void Dispatch(string id)
        {
            if (!_tickets.TryRemove(id, out var ticket) || !ReferenceEquals(ticket.Service, DiagnosticsService.Current)) throw new InvalidOperationException("Invalid or expired console invocation ticket.");
            try
            {
                _depth++;
                object result = QuantumConsoleProcessor.InvokeCommand(ticket.Text);
                if (result is System.Threading.Tasks.Task task)
                {
                    _ = task.ContinueWith(completed => { if (completed.IsFaulted) ForgeLog.CommandResponse("Unsupported deferred command failed: " + completed.Exception.GetBaseException().Message, ticket.Audience); }, System.Threading.Tasks.TaskScheduler.Default);
                    throw new InvalidOperationException("Deferred command work must use ForgeLog.CommandResponse with captured audience and recheck policy before mutation.");
                }
                if (result is System.Collections.IEnumerator || result is System.Collections.Generic.IEnumerable<ICommandAction>) throw new InvalidOperationException("Deferred command actions need an explicit policy/response adapter.");
                string response = (_serializer ?? (_serializer = new QuantumSerializer())).SerializeFormatted(result);
                ticket.Service.Response(string.IsNullOrEmpty(response) ? "Command completed." : response, ticket.Audience);
            }
            catch (Exception error) { ticket.Service.Response("Command failed: " + error.GetBaseException().Message, ticket.Audience, FORGE_SEVERITY.ERROR, error.ToString()); }
            finally { _depth--; }
        }
        /// <summary>Programmatic adapter for code that needs a return value; still runs QC parsing and policy enforcement, and leaves response presentation to its caller.</summary>
        public static object InvokeForResult(string command)
        { try { _depth++; return QuantumConsoleProcessor.InvokeCommand(command); } finally { _depth--; } }
    }
    /// <summary>Rejects recursive expression bodies after QC normalization, including parenthesized, array and tuple parser recursion.</summary>
    [Preserve]
    public sealed class DiagnosticsExpressionGate : IQcGrammarConstruct
    {
        private readonly Regex _expression = new Regex(@"^{.+}\??$");
        public int Precedence => int.MinValue;
        /// <summary>Recognizes exactly QC's expression-body grammar while Diagnostics is active.</summary>
        public bool Match(string value, Type type) => DiagnosticsService.Current != null && _expression.IsMatch(value);
        /// <summary>Requires separate command invocations so argument evaluation cannot change policy between checking and mutation.</summary>
        public object Parse(string value, Type type, Func<string, Type, object> recursiveParser) => throw new InvalidOperationException("Nested command expressions are not supported by this policy adapter. Run each classified command separately.");
    }
}
