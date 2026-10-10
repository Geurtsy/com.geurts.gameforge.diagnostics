// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Checks that copyable text preserves source records and stays tied to the visible history scope.</summary>
    public sealed class DiagnosticsConsoleTextTests
    {
        /// <summary>Asserts snapshot Preserves Literal Text And Only Expanded Details using isolated fixture state.</summary>
        [Test]
        public void SnapshotPreservesLiteralTextAndOnlyExpandedDetails()
        {
            var stamp = new DateTime(2026, 9, 24, 1, 2, 3, 456, DateTimeKind.Utc);
            var expanded = new DiagnosticsRecord
            {
                Sequence = 1, UtcTicks = stamp.Ticks, Severity = FORGE_SEVERITY.WARNING,
                Topics = new[] { "Inventory", "<color=red>literal topic</color>" },
                Message = "<b>literal message</b>\nsecond line\tvalue", ContextName = "Object (GameObject)",
                Details = "Exception: <tag>\n  at Game.Method()"
            };
            var collapsed = new DiagnosticsRecord
            {
                Sequence = 2, UtcTicks = stamp.Ticks, Severity = FORGE_SEVERITY.ERROR,
                Message = "Collapsed record", ContextName = "Hidden context", Details = "Hidden stack"
            };
            string text = DiagnosticsConsoleText.Build(new[]
            {
                new DiagnosticsRow { Record = expanded, Count = 3 }, new DiagnosticsRow { Record = collapsed }
            }, new HashSet<long> { 1 });

            string time = stamp.ToLocalTime().ToString("HH:mm:ss.fff");
            Assert.That(text, Is.EqualTo(time + " [Inventory] [<color=red>literal topic</color>] WARNING · " +
                expanded.Message + "  ×3\n" + expanded.ContextName + "\n" + expanded.Details + "\n" +
                time + " ERROR · Collapsed record"));
            Assert.That(expanded.Message, Is.EqualTo("<b>literal message</b>\nsecond line\tvalue"));
            Assert.That(expanded.Details, Is.EqualTo("Exception: <tag>\n  at Game.Method()"));
            Assert.That(text, Does.Not.Contain("\u200b"), "Copying must not insert the display's rich-text escaping characters.");
        }

        /// <summary>Asserts empty And Large Snapshots Have No Implicit Character Truncation using isolated fixture state.</summary>
        [Test]
        public void EmptyAndLargeSnapshotsHaveNoImplicitCharacterTruncation()
        {
            Assert.That(DiagnosticsConsoleText.Build(Array.Empty<DiagnosticsRow>(), null), Is.Empty);
            string message = "begin\n" + new string('x', 70000) + "\nend";
            var row = new DiagnosticsRow { Record = new DiagnosticsRecord
            {
                UtcTicks = DateTime.UtcNow.Ticks, Severity = FORGE_SEVERITY.INFO, Message = message,
                ContextName = "", Details = ""
            }};
            string text = DiagnosticsConsoleText.Build(new[] { row }, new HashSet<long> { 0 });
            Assert.That(text, Does.EndWith(message));
            Assert.That(text.Length, Is.GreaterThan(70000));
            Assert.That(text, Does.Not.EndWith("\n"), "Missing details must not inject blank trailing lines.");
        }

        /// <summary>Asserts changed Visible Scope Invalidates Snapshot using isolated fixture state.</summary>
        /// <param name="change">Caller-supplied string input selecting the change for this operation.</param>
        [TestCase("channel")]
        [TestCase("limit")]
        [TestCase("group")]
        [TestCase("info")]
        [TestCase("warning")]
        [TestCase("error")]
        [TestCase("add topic")]
        [TestCase("replace topic")]
        public void ChangedVisibleScopeInvalidatesSnapshot(string change)
        {
            var preferences = new DiagnosticsPreferences();
            preferences.Player.Topics.Add("Inventory");
            var scope = new DiagnosticsConsoleText.SelectionScope(preferences);
            Assert.That(scope.Matches(preferences), Is.True);
            switch (change)
            {
                case "channel": preferences.LastTab = FORGE_AUDIENCE.DEVELOPER; break;
                case "limit": preferences.LoadedHistoryLimit = 100; break;
                case "group": preferences.GroupConsecutiveRepeats = true; break;
                case "info": preferences.Filter.Info = true; break;
                case "warning": preferences.Filter.Warning = false; break;
                case "error": preferences.Filter.Error = false; break;
                case "add topic": preferences.Filter.Topics.Add("Rewards"); break;
                case "replace topic": preferences.Filter.Topics[0] = "Rewards"; break;
            }
            Assert.That(scope.Matches(preferences), Is.False, change + " changes which records or groups are visible.");
        }

        /// <summary>Asserts unrelated Preferences And Equivalent Topic Case Keep Snapshot Valid using isolated fixture state.</summary>
        [Test]
        public void UnrelatedPreferencesAndEquivalentTopicCaseKeepSnapshotValid()
        {
            var preferences = new DiagnosticsPreferences();
            preferences.Player.Topics.Add("Inventory");
            var scope = new DiagnosticsConsoleText.SelectionScope(preferences);
            preferences.Player.Topics[0] = "inventory";
            preferences.Developer.Topics.Add("Developer choice");
            preferences.Developer.Info = true;
            preferences.OverlayBackgroundTransparency = 81;
            preferences.OverlayPosition = new Vector2(-80, -40);
            preferences.TopicColours.Add(new DiagnosticsTopic { Name = "Inventory", Colour = Color.green });
            Assert.That(scope.Matches(preferences), Is.True,
                "Visual settings and the inactive channel must not discard an in-progress text selection.");
        }
    }
}
