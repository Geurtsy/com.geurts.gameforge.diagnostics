// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Immutable, read-only preference finding. Runtime repair remains an explicit, separate operation.</summary>
    public sealed class DiagnosticsPreferenceIssue
    {
        public string Section { get; }
        public string Field { get; }
        public string Message { get; }
        public bool Warning { get; }
        /// <summary>Creates a preference validation issue for an affected field.</summary>
        /// <param name="section">The affected preferences section.</param>
        /// <param name="field">The affected field.</param>
        /// <param name="message">The validation message.</param>
        /// <param name="warning">Whether the issue is a warning.</param>
        internal DiagnosticsPreferenceIssue(string section, string field, string message, bool warning = false)
        { Section = section; Field = field; Message = message; Warning = warning; }
    }

    /// <summary>Shared predicates retain the supported runtime normalization contract without modifying inspected values.</summary>
    public static class DiagnosticsPreferenceRules
    {
        /// <summary>Checks that a loaded-history limit is positive or the supported unlimited sentinel -1.</summary>
        /// <param name="value">The int value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>True when the supplied value meets the shared predicate; otherwise false.</returns>
        public static bool ValidHistoryLimit(int value) => value == -1 || value > 0;
        /// <summary>Checks that the selected audience is Player or Developer.</summary>
        /// <param name="value">The FORGE_AUDIENCE value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>True when the supplied value meets the shared predicate; otherwise false.</returns>
        public static bool ValidAudience(FORGE_AUDIENCE value) => value == FORGE_AUDIENCE.PLAYER || value == FORGE_AUDIENCE.DEVELOPER;
        /// <summary>Checks that every supplied numeric component is finite.</summary>
        /// <param name="value">The float value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>True when the supplied value meets the shared predicate; otherwise false.</returns>
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        /// <summary>Checks that every supplied numeric component is finite.</summary>
        /// <param name="value">The Vector2 value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>True when the supplied value meets the shared predicate; otherwise false.</returns>
        public static bool Finite(Vector2 value) => Finite(value.x) && Finite(value.y);
        /// <summary>Checks that the overlay dimensions are finite and meet the supported minimum size.</summary>
        /// <param name="value">The Vector2 value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>True when the supplied value meets the shared predicate; otherwise false.</returns>
        public static bool ValidOverlaySize(Vector2 value) => Finite(value) && value.x >= 220 && value.y >= 60;
        /// <summary>Returns the owner&apos;s actionable configuration findings without repairing the inspected values.</summary>
        /// <param name="value">The DiagnosticsPreferences value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The IReadOnlyList&lt;DiagnosticsPreferenceIssue&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static IReadOnlyList<DiagnosticsPreferenceIssue> Issues(DiagnosticsPreferences value)
        {
            var issues = new List<DiagnosticsPreferenceIssue>();
            if (value == null) { issues.Add(new DiagnosticsPreferenceIssue("", "Preferences", "Preferences are unavailable. Enable Diagnostics through God, then reopen its settings.")); return issues.AsReadOnly(); }
            if (!ValidAudience(value.LastTab)) issues.Add(new DiagnosticsPreferenceIssue("Console", "LastTab", "Choose Player or Developer. Runtime normalization restores Player for an invalid saved value."));
            if (!ValidHistoryLimit(value.LoadedHistoryLimit)) issues.Add(new DiagnosticsPreferenceIssue("History", "LoadedHistoryLimit", "Use a positive loaded-record limit or -1 for unlimited. Retained history is not deleted by this setting."));
            else if (value.LoadedHistoryLimit == -1) issues.Add(new DiagnosticsPreferenceIssue("History", "LoadedHistoryLimit", "Unlimited loaded history can use substantial memory and reduce performance. Choose a positive bound when unlimited history is unnecessary.", true));
            Filter(value.Player, "Player", issues); Filter(value.Developer, "Developer", issues);
            if (value.TopicColours == null) issues.Add(new DiagnosticsPreferenceIssue("Topic colours", "TopicColours", "Restore the topic-colour list. Runtime normalization creates a missing list."));
            else
            {
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int index = 0; index < value.TopicColours.Count; index++)
                {
                    var topic = value.TopicColours[index]; string field = "TopicColours[" + index + "]";
                    if (topic == null || string.IsNullOrWhiteSpace(topic.Name)) issues.Add(new DiagnosticsPreferenceIssue("Topic colours", field, "Remove the empty topic entry or use a named topic. Runtime normalization removes empty entries."));
                    else if (!names.Add(topic.Name)) issues.Add(new DiagnosticsPreferenceIssue("Topic colours", field, "Remove the duplicate topic: " + topic.Name + ". Topic names are case-insensitive."));
                }
            }
            if (!Finite(value.OverlayPosition)) issues.Add(new DiagnosticsPreferenceIssue("Performance overlay", "OverlayPosition", "Use a finite pixel offset. Runtime normalization restores the default offset."));
            if (!ValidOverlaySize(value.OverlaySize)) issues.Add(new DiagnosticsPreferenceIssue("Performance overlay", "OverlaySize", "Use a finite size of at least 220 × 60 pixels. Runtime normalization restores the default size."));
            if (!Finite(value.OverlayBackgroundTransparency) || value.OverlayBackgroundTransparency < 0 || value.OverlayBackgroundTransparency > 100)
                issues.Add(new DiagnosticsPreferenceIssue("Performance overlay", "OverlayBackgroundTransparency", "Choose a finite transparency from 0 to 100 percent."));
            return issues.AsReadOnly();
        }
        /// <summary>Validates a saved diagnostics filter and appends any issues to the caller's collection.</summary>
        /// <param name="value">The filter to validate.</param>
        /// <param name="owner">The name used to identify the affected filter in issue messages.</param>
        /// <param name="issues">Receives any filter validation issues.</param>
        private static void Filter(DiagnosticsFilter value, string owner, List<DiagnosticsPreferenceIssue> issues)
        {
            if (value == null || value.Topics == null) issues.Add(new DiagnosticsPreferenceIssue("Filters", owner, "Restore the " + owner + " filter and its topics list. Runtime normalization restores missing collections."));
            else for (int index = 0; index < value.Topics.Count; index++)
                if (string.IsNullOrWhiteSpace(value.Topics[index])) issues.Add(new DiagnosticsPreferenceIssue("Filters", owner + ".Topics[" + index + "]", "Remove the empty topic from the " + owner + " filter."));
        }
    }
}
