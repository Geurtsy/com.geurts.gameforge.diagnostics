// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Text;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Plain, source-preserving text for an explicitly selected loaded history page.</summary>
    public static class DiagnosticsConsoleText
    {
        /// <summary>Builds a stable copyable snapshot without injecting presentation tags or changing stored records.</summary>
        /// <param name="rows">Caller-supplied IReadOnlyList&lt;DiagnosticsRow&gt; input selecting the rows for this operation.</param>
        /// <param name="expanded">Caller-supplied ISet&lt;long&gt; input selecting the expanded for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string Build(IReadOnlyList<DiagnosticsRow> rows, ISet<long> expanded)
        {
            var text = new StringBuilder();
            foreach (var row in rows)
            {
                if (text.Length > 0) text.Append('\n');
                var record = row.Record;
                text.Append(new DateTime(record.UtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm:ss.fff")).Append(' ');
                foreach (string topic in record.Topics) text.Append('[').Append(topic).Append("] ");
                text.Append(record.Severity).Append(" · ").Append(record.Message);
                if (row.Count > 1) text.Append("  ×").Append(row.Count);
                if (expanded != null && expanded.Contains(record.Sequence))
                {
                    if (!string.IsNullOrEmpty(record.ContextName)) text.Append('\n').Append(record.ContextName);
                    if (!string.IsNullOrEmpty(record.Details)) text.Append('\n').Append(record.Details);
                }
            }
            return text.ToString();
        }

        /// <summary>Tracks the filtering and page-size choices that authorize a selection snapshot, independently of new logs or display pause.</summary>
        public sealed class SelectionScope
        {
            private readonly God.FORGE_AUDIENCE _audience;
            private readonly int _limit;
            private readonly bool _group, _info, _warning, _error;
            private readonly string[] _topics;
            /// <summary>Captures the active channel's current filter and loaded-page preferences.</summary>
            public SelectionScope(DiagnosticsPreferences preferences)
            {
                _audience = preferences.LastTab; _limit = preferences.LoadedHistoryLimit; _group = preferences.GroupConsecutiveRepeats;
                var filter = preferences.Filter;
                _info = filter.Info; _warning = filter.Warning; _error = filter.Error; _topics = filter.Topics.ToArray();
            }
            /// <summary>Checks whether the snapshot still belongs to the current visible scope without allocating per refresh.</summary>
            /// <param name="preferences">Caller-supplied DiagnosticsPreferences input selecting the preferences for this operation.</param>
            /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
            public bool Matches(DiagnosticsPreferences preferences)
            {
                if (_audience != preferences.LastTab || _limit != preferences.LoadedHistoryLimit || _group != preferences.GroupConsecutiveRepeats) return false;
                var filter = preferences.Filter;
                if (_info != filter.Info || _warning != filter.Warning || _error != filter.Error || _topics.Length != filter.Topics.Count) return false;
                for (int i = 0; i < _topics.Length; i++) if (!string.Equals(_topics[i], filter.Topics[i], StringComparison.OrdinalIgnoreCase)) return false;
                return true;
            }
        }
    }
}
