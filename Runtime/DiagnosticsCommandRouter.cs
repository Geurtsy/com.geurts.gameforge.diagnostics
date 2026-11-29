// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
        /// <summary>Captures an original Quantum Console invocation and its originating audience for one dispatch.</summary>
        private sealed class Ticket { public string Text; public FORGE_AUDIENCE Audience; public DiagnosticsService Service; public DateTime Created; }
        private static readonly ConcurrentDictionary<string, Ticket> _tickets = new ConcurrentDictionary<string, Ticket>();
        [ThreadStatic] private static int _depth;
        [ThreadStatic] private static QuantumSerializer _serializer;
        public int Priority => int.MaxValue;
        /// <summary>Wraps only the outer invocation. The original command still passes through QC macro expansion, policy checking, parsing and execution.</summary>
        /// <param name="text">Caller-supplied string input selecting the text for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string Process(string text)
        {
            var service = DiagnosticsService.Current;
            if (service == null || _depth > 0) return text;
            foreach (var entry in _tickets) if ((DateTime.UtcNow - entry.Value.Created).TotalSeconds > 10) _tickets.TryRemove(entry.Key, out _);
            string id = Guid.NewGuid().ToString("N");
            _tickets[id] = new Ticket { Text = text, Audience = service.Preferences.LastTab, Service = service, Created = DateTime.UtcNow };
            return DispatchName + " " + id;
        }
        /// <summary>Checks that an internal dispatch selects a current ticket outside recursive processing.</summary>
        /// <param name="parts">The parsed dispatch name and ticket arguments.</param>
        /// <returns>Whether the current service owns an eligible ticket.</returns>
        internal static bool PermittedTicket(string[] parts) => _depth == 0 && parts.Length == 2 && _tickets.TryGetValue(parts[1], out var ticket) && ReferenceEquals(ticket.Service, DiagnosticsService.Current);
        /// <summary>Consumes the exact ticket, invokes the normal command pipeline and routes its response to the originating audience.</summary>
        /// <param name="id">The one-use invocation ticket identity.</param>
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
        /// <param name="command">Caller-supplied string input selecting the command for this operation.</param>
        /// <returns>The object result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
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
        /// <param name="value">The string value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <param name="type">Caller-supplied Type input selecting the type for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool Match(string value, Type type) => DiagnosticsService.Current != null && _expression.IsMatch(value);
        /// <summary>Requires separate command invocations so argument evaluation cannot change policy between checking and mutation.</summary>
        /// <param name="value">The string value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <param name="type">Caller-supplied Type input selecting the type for this operation.</param>
        /// <param name="recursiveParser">Caller-supplied Func&lt;string, Type, object&gt; input selecting the recursive parser for this operation.</param>
        /// <returns>The object result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public object Parse(string value, Type type, Func<string, Type, object> recursiveParser) => throw new InvalidOperationException("Nested command expressions are not supported by this policy adapter. Run each classified command separately.");
    }
}
