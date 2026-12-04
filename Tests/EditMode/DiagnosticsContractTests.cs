// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using QFSW.QC;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Contract behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsContractTests
    {
        private string _directory;
        private DiagnosticsHistory _history;
        private DiagnosticsService _service;
        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup()
        {
            BrickHost.Shutdown();
            _directory = Path.Combine(Path.GetTempPath(), "GGF-DiagnosticsTests-" + Guid.NewGuid().ToString("N"));
            _history = new DiagnosticsHistory(_directory);
        }
        /// <summary>Restores the fixture's prior state and disposes only resources created by this test.</summary>
        [TearDown] public void Teardown()
        {
            _service?.Dispose(); _service = null; DiagnosticsService.Current = null; _history.Dispose();
            BrickHost.Shutdown(); DiagnosticsApplication.Close();
            // Only this test's fresh GUID directory; no project settings or user saves are used.
            Directory.Delete(_directory, true);
        }
        /// <summary>Creates and registers a Diagnostics service backed by this test's temporary history.</summary>
        /// <returns>The service owned by this fixture.</returns>
        private DiagnosticsService Service() { _service = new DiagnosticsService(new BrickSettingsStore(_directory), _history); DiagnosticsService.Current = _service; return _service; }
        /// <summary>Builds a session history record using the supplied test fields.</summary>
        /// <param name="message">The recorded message.</param>
        /// <param name="audience">The record's visibility classification.</param>
        /// <param name="severity">The severity used for filtering.</param>
        /// <param name="topics">The record's topic labels.</param>
        /// <returns>The initialized test record.</returns>
        private static DiagnosticsRecord Record(string message, FORGE_AUDIENCE audience = FORGE_AUDIENCE.DEVELOPER, FORGE_SEVERITY severity = FORGE_SEVERITY.INFO, params string[] topics)
            => new DiagnosticsRecord { UtcTicks = DateTime.UtcNow.Ticks, Message = message, Details = "source", Audience = audience, Severity = severity, Topics = topics };

        /// <summary>Only Windows metric selections include the Windows sampler's stale state.</summary>
        [Test]
        public void OverlayReportsStalenessOnlyWhenWindowsMetricsAreSelected()
        {
            using var performance = new DiagnosticsPerformance();
            performance.Snapshot.Utc = DateTime.UtcNow.AddMinutes(-1);
            var preferences = new DiagnosticsPreferences();
            Assert.That(performance.Format(preferences), Is.Empty);

            preferences.FramesPerSecond = true;
            performance.Tick(0.5f);
            Assert.That(performance.Format(preferences), Does.StartWith("FPS  ").And.Not.Contain("Windows metrics are stale."));

            preferences.ProcessMemory = true;
            Assert.That(performance.Format(preferences), Does.Contain("Game RAM (working set)  Unavailable").And.Contain("Windows metrics are stale."));

            preferences.ProcessMemory = false;
            preferences.FramesPerSecond = false;
            Assert.That(performance.Format(preferences), Is.Empty);
        }

        /// <summary>Asserts defaults Audience Overrides And Or Topics using isolated fixture state.</summary>
        [Test] public void DefaultsAudienceOverridesAndOrTopics()
        {
            var preferences = new DiagnosticsPreferences(); var filter = preferences.Player;
            Assert.That(preferences.LastTab, Is.EqualTo(FORGE_AUDIENCE.PLAYER)); Assert.That(filter.Topics, Is.Empty); Assert.That(preferences.LoadedHistoryLimit, Is.EqualTo(1000));
            Assert.That(filter.Allows(Record("info", FORGE_AUDIENCE.PLAYER), FORGE_AUDIENCE.PLAYER), Is.False);
            Assert.That(filter.Allows(Record("warning", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.WARNING), FORGE_AUDIENCE.PLAYER), Is.True);
            Assert.That(filter.Allows(Record("secret", FORGE_AUDIENCE.DEVELOPER, FORGE_SEVERITY.ERROR), FORGE_AUDIENCE.PLAYER), Is.False);
            filter.Topics.Add("Inventory");
            Assert.That(filter.Allows(Record("multi", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Other", "inventory"), FORGE_AUDIENCE.PLAYER), Is.True);
            var response = Record("response", FORGE_AUDIENCE.PLAYER); response.Response = true;
            Assert.That(filter.Allows(response, FORGE_AUDIENCE.PLAYER), Is.True); response.Audience = FORGE_AUDIENCE.DEVELOPER;
            Assert.That(filter.Allows(response, FORGE_AUDIENCE.PLAYER), Is.False); Assert.That(preferences.Developer.Topics, Is.Empty);
        }
        /// <summary>Asserts full History Pages Grouping And Paused Responses using isolated fixture state.</summary>
        [Test] public void FullHistoryPagesGroupingAndPausedResponses()
        {
            var filter = new DiagnosticsFilter { Info = true };
            for (int i = 0; i < 2200; i++) _history.Append(Record("repeat"));
            Assert.That(_history.Count, Is.EqualTo(2200));
            var latest = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 1000, group: true);
            Assert.That(latest.Count, Is.EqualTo(1)); Assert.That(latest[0].Count, Is.EqualTo(1000)); Assert.That(latest[0].Record.Sequence, Is.EqualTo(1201));
            var older = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 1000, 1201);
            Assert.That(older[0].Record.Sequence, Is.EqualTo(201)); Assert.That(older.Last().Record.Sequence, Is.EqualTo(1200));
            var response = Record("resume"); response.Response = true; _history.Append(response);
            var paused = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 1000, pausedAt: 10);
            Assert.That(paused.Count, Is.EqualTo(11)); Assert.That(paused.Last().Record.Response, Is.True);
            Assert.That(_history.Read(filter, FORGE_AUDIENCE.DEVELOPER, -1).Count, Is.EqualTo(2201));
            var boundary = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 3, before: 258, group: true).Single();
            Assert.That(boundary.Record.Sequence, Is.EqualTo(255));
            Assert.That(boundary.Count, Is.EqualTo(3));
            var pausedPage = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 16, before: 257, pausedAt: 1);
            Assert.That(pausedPage.Single().Record.Sequence, Is.EqualTo(1));
            Assert.That(_history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 1, before: long.MinValue), Is.Empty);
        }
        /// <summary>Preserves old records and block offsets when appending after an older history page.</summary>
        [Test]
        public void AppendingAfterOlderPagePreservesBlockOffsets()
        {
            var filter = new DiagnosticsFilter { Info = true };
            for (int index = 1; index <= 512; index++) _history.Append(Record("entry " + index));
            Assert.That(_history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 2, before: 256)
                .Select(row => row.Record.Sequence), Is.EqualTo(new long[] { 254, 255 }));
            _history.Append(Record("entry 513"));
            _history.Append(Record("entry 514"));

            var latest = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 4);
            Assert.That(latest.Select(row => row.Record.Message),
                Is.EqualTo(new[] { "entry 511", "entry 512", "entry 513", "entry 514" }));
            var entries = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, -1);
            Assert.That(entries.Select(row => row.Record.Sequence), Is.EqualTo(Enumerable.Range(1, 514).Select(index => (long)index)));
            Assert.That(entries.Select(row => row.Record.Message), Is.EqualTo(Enumerable.Range(1, 514).Select(index => "entry " + index)));
        }

        /// <summary>Groups only adjacent records with identical ordered topics and keeps the first occurrence's timestamp.</summary>
        [Test]
        public void GroupingKeepsTopicBoundariesAndTheOldestVisibleRecord()
        {
            var first = Record("repeat", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Scene", "Metrics");
            first.UtcTicks = 100;
            _history.Append(first);
            var second = Record("repeat", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Scene", "Metrics");
            second.UtcTicks = 200;
            _history.Append(second);
            _history.Append(Record("repeat", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Scene\u001fMetrics"));
            _history.Append(Record("repeat", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Scene", "Metrics"));
            _history.Append(Record("repeat", FORGE_AUDIENCE.DEVELOPER, FORGE_SEVERITY.INFO, "Scene", "Metrics"));
            _history.Append(Record("repeat", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Scene", "Metrics"));
            _history.Append(Record("repeat", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Metrics", "Scene"));

            var rows = _history.Read(new DiagnosticsFilter { Info = true }, FORGE_AUDIENCE.PLAYER, -1, group: true);
            Assert.That(rows.Select(row => row.Record.Sequence), Is.EqualTo(new long[] { 1, 3, 4, 6, 7 }));
            Assert.That(rows.Select(row => row.Count), Is.EqualTo(new[] { 2, 1, 1, 1, 1 }));
            Assert.That(rows[0].Record.UtcTicks, Is.EqualTo(100));
        }
        /// <summary>Groups adjacent visible records across read checkpoints while leaving a filtered occurrence as a boundary.</summary>
        [Test]
        public void GroupedPageCrossesHistoryCheckpoints()
        {
            for (int sequence = 1; sequence <= 96; sequence++)
            {
                var audience = sequence == 61 || sequence == 62 || sequence == 64 || sequence == 65
                    ? FORGE_AUDIENCE.PLAYER : FORGE_AUDIENCE.DEVELOPER;
                var record = Record("checkpoint", audience);
                record.UtcTicks = sequence;
                _history.Append(record);
            }

            var filter = new DiagnosticsFilter { Info = true };
            var latest = _history.Read(filter, FORGE_AUDIENCE.PLAYER, 3, group: true);
            Assert.That(latest.Select(row => row.Record.Sequence), Is.EqualTo(new long[] { 62, 64 }));
            Assert.That(latest.Select(row => row.Count), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(latest[1].Record.UtcTicks, Is.EqualTo(64));
            var older = _history.Read(filter, FORGE_AUDIENCE.PLAYER, 2, before: 64, group: true).Single();
            Assert.That(older.Record.Sequence, Is.EqualTo(61));
            Assert.That(older.Count, Is.EqualTo(2));
        }

        /// <summary>Reads paused history across block and cursor boundaries without hiding permitted responses.</summary>
        [Test]
        public void PausedPagesKeepOnlyEligibleResponsesAfterThePause()
        {
            var filter = new DiagnosticsFilter { Warning = false, Error = false };
            filter.Topics.Add("Game");
            for (int sequence = 1; sequence <= 1048; sequence++)
            {
                var audience = sequence == 521 ? FORGE_AUDIENCE.DEVELOPER : FORGE_AUDIENCE.PLAYER;
                var record = Record("message", audience, FORGE_SEVERITY.INFO, "game");
                record.Response = sequence == 521 || sequence == 791;
                if (record.Response) record.Topics = Array.Empty<string>();
                _history.Append(record);
            }

            var player = _history.Read(filter, FORGE_AUDIENCE.PLAYER, 8, pausedAt: 2, group: true);
            Assert.That(player.Select(row => row.Record.Sequence), Is.EqualTo(new long[] { 1, 791 }));
            Assert.That(player[0].Count, Is.EqualTo(2));
            Assert.That(player[1].Record.Response, Is.True);

            var developer = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 8, pausedAt: 2);
            Assert.That(developer.Select(row => row.Record.Sequence), Is.EqualTo(new long[] { 1, 2, 521, 791 }));
            var older = _history.Read(filter, FORGE_AUDIENCE.DEVELOPER, 8, before: 791, pausedAt: 2);
            Assert.That(older.Select(row => row.Record.Sequence), Is.EqualTo(new long[] { 1, 2, 521 }));
            Assert.That(_history.Read(filter, FORGE_AUDIENCE.PLAYER, 4).Last().Record.Sequence, Is.EqualTo(1048));
            Assert.That(_history.Count, Is.EqualTo(1048));
        }

        /// <summary>Asserts non Matching Hundred Thousand Records Skip Deserialization using isolated fixture state.</summary>
        [Test] public void NonMatchingHundredThousandRecordsSkipDeserialization()
        {
            for (int i = 0; i < 100000; i++) _history.Append(Record("Developer workload " + i, topics: new[] { "Heavy" }));
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) Assert.That(_history.Read(new DiagnosticsFilter(), FORGE_AUDIENCE.PLAYER, 1000), Is.Empty);
            timer.Stop(); TestContext.WriteLine("20 Player-default reads over 100000 nonmatching records: " + timer.ElapsedMilliseconds + " ms; history bytes: " + _history.Bytes);
            Assert.That(timer.Elapsed.TotalSeconds, Is.LessThan(5), "No full JSON scan should occur for nonmatching blocks.");
            _history.Append(Record("player", FORGE_AUDIENCE.PLAYER, FORGE_SEVERITY.INFO, "Visible"));
            var filter = new DiagnosticsFilter(); filter.Topics.Add("Visible");
            Assert.That(_history.Read(filter, FORGE_AUDIENCE.PLAYER, 1000).Single().Record.Message, Is.EqualTo("player"));
        }
        /// <summary>Asserts worker Burst Larger Than Tick Budget Fully Drains On Dispose using isolated fixture state.</summary>
        [Test] public void WorkerBurstLargerThanTickBudgetFullyDrainsOnDispose()
        {
            var service = Service();
            Parallel.For(0, 10000, i => service.Capture(new ForgeLogMessage("worker " + i, FORGE_SEVERITY.INFO, FORGE_AUDIENCE.DEVELOPER, new[] { "Workers" })));
            service.Dispose(); Assert.That(_history.Count, Is.EqualTo(10000)); Assert.That(ForgeLog.CaptureAvailable, Is.False);
            service.Capture(new ForgeLogMessage("after stop", FORGE_SEVERITY.INFO, FORGE_AUDIENCE.DEVELOPER, null));
            service.Tick(); Assert.That(_history.Count, Is.EqualTo(10000));
        }
        /// <summary>Asserts forge Does Not Mirror And External Unity Logs Are Captured Once using isolated fixture state.</summary>
        [Test] public void ForgeDoesNotMirrorAndExternalUnityLogsAreCapturedOnce()
        {
            var service = Service();
            ForgeLog.Info("shared-once", FORGE_AUDIENCE.PLAYER, null, "Route");
            LogAssert.Expect(LogType.Log, "external-once"); Debug.Log("external-once"); service.Tick();
            var all = _history.Read(new DiagnosticsFilter { Info = true }, FORGE_AUDIENCE.DEVELOPER, -1);
            Assert.That(all.Count(x => x.Record.Message == "shared-once"), Is.EqualTo(1)); Assert.That(all.Count(x => x.Record.Message == "external-once"), Is.EqualTo(1));
            Assert.That(all.Single(x => x.Record.Message == "external-once").Record.Audience, Is.EqualTo(FORGE_AUDIENCE.DEVELOPER));
            service.Dispose(); ForgeLog.Info("discarded-without-provider");
            Assert.That(_history.Count, Is.EqualTo(2));
        }
        /// <summary>Asserts preferences Persist Topics Before Logging And Independent Tabs using isolated fixture state.</summary>
        [Test] public void PreferencesPersistTopicsBeforeLoggingAndIndependentTabs()
        {
            ForgeLog.RegisterTopics("RegisteredBeforeFirstLog", "registeredbeforefirstlog"); var service = Service();
            var colour = service.Preferences.TopicColours.Single(x => x.Name == "RegisteredBeforeFirstLog").Assigned;
            service.Preferences.Player.Topics.Add("RegisteredBeforeFirstLog"); service.SelectTab(FORGE_AUDIENCE.DEVELOPER);
            service.Preferences.Developer.Info = true; service.Save(); service.Dispose();
            _service = new DiagnosticsService(new BrickSettingsStore(_directory), _history);
            Assert.That(_service.Preferences.LastTab, Is.EqualTo(FORGE_AUDIENCE.DEVELOPER)); Assert.That(_service.Preferences.Player.Topics.Single(), Is.EqualTo("RegisteredBeforeFirstLog"));
            Assert.That(_service.Preferences.Developer.Topics, Is.Empty); Assert.That(_service.Preferences.Developer.Info, Is.True);
            Assert.That(_service.Preferences.TopicColours.Single(x => x.Name == "RegisteredBeforeFirstLog").Assigned, Is.EqualTo(colour));
        }
        /// <summary>Verifies an idle pump still discovers late topics and notices in-place preference edits.</summary>
        [Test] public void IdleTickSynchronizesLateRegistrationsAndDirectPreferenceEdits()
        {
            const string originalName = "IdleSyncOriginalTopic";
            const string lateName = "IdleSyncLateTopic";
            const string replacementName = "IdleSyncRenamedPreference";
            ForgeLog.RegisterTopics(originalName);
            var service = Service();
            service.Tick();
            int unchangedRevision = service.Revision;
            service.Tick();
            Assert.That(service.Revision, Is.EqualTo(unchangedRevision));

            var colours = service.Preferences.TopicColours;
            var original = colours.Single(topic => topic.Name == originalName);
            original.Colour = Color.magenta;
            service.Tick();
            Assert.That(service.TopicColour(originalName), Is.EqualTo(Color.magenta));

            original.Name = replacementName;
            service.Tick();
            Assert.That(service.TopicColour(replacementName), Is.EqualTo(Color.magenta));
            Assert.That(colours.Single(topic => topic.Name == originalName), Is.Not.SameAs(original));

            Task.Run(() => ForgeLog.RegisterTopics(lateName, lateName.ToLowerInvariant())).Wait();
            service.Tick();
            var late = colours.Single(topic => topic.Name == lateName);
            colours.Remove(late);
            service.Tick();
            Assert.That(colours.Single(topic => topic.Name == lateName), Is.Not.SameAs(late));
            Assert.That(service.History.Count, Is.Zero);

            var saved = new BrickSettingsStore(_directory).Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId);
            Assert.That(saved.TopicColours.Single(topic => topic.Name == replacementName).Colour, Is.EqualTo(Color.magenta));
            Assert.That(saved.TopicColours.Single(topic => topic.Name == lateName).Assigned,
                Is.EqualTo(colours.Single(topic => topic.Name == lateName).Assigned));
        }

        /// <summary>Rejects malformed nested preferences before saving or attaching a provider, preserving the accepted configuration.</summary>
        [Test] public void MalformedNestedPreferencesAreRetainedWithoutLeakingProvider()
        {
            var store = new BrickSettingsStore(_directory);
            store.Save(DiagnosticsBrick.PackageId, new DiagnosticsPreferences());
            string path = Path.Combine(_directory, DiagnosticsBrick.PackageId + ".json"); byte[] accepted = File.ReadAllBytes(path);
            var preferences = new DiagnosticsPreferences { LastTab = (FORGE_AUDIENCE)77 }; preferences.TopicColours.Add(null); preferences.Player.Topics.Add(null);
            Assert.Throws<InvalidDataException>(() => store.Save(DiagnosticsBrick.PackageId, preferences));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(accepted)); Assert.That(ForgeLog.CaptureAvailable, Is.False);
            File.WriteAllText(path, JsonUtility.ToJson(new BrickSettingsRecord { id = DiagnosticsBrick.PackageId, json = JsonUtility.ToJson(preferences) }));
            byte[] damaged = File.ReadAllBytes(path);
            Assert.Throws<InvalidDataException>(() => Service());
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(damaged)); Assert.That(ForgeLog.CaptureAvailable, Is.False);
        }
        /// <summary>Asserts explicit Deferred Response Survives Display Pause And Respects Audience using isolated fixture state.</summary>
        [Test] public void ExplicitDeferredResponseSurvivesDisplayPauseAndRespectsAudience()
        {
            var service = Service(); service.PauseDisplay(true);
            Task.Run(() => ForgeLog.CommandResponse("player deferred", FORGE_AUDIENCE.PLAYER)).Wait();
            ForgeLog.CommandResponse("developer deferred", FORGE_AUDIENCE.DEVELOPER); service.Tick();
            Assert.That(service.ReadPage().Single().Record.Message, Is.EqualTo("player deferred"));
        }
        /// <summary>Asserts cheat Flag Is Sticky Saved And Scene Preflight Does Not Commit using isolated fixture state.</summary>
        [Test] public void CheatFlagIsStickySavedAndScenePreflightDoesNotCommit()
        {
            var session = new DiagnosticsSession(); session.Begin("run", FORGE_CHEAT_POLICY.PLAYER_CHOICE);
            session.CommitEntry("restricted", true); Assert.Throws<InvalidOperationException>(session.EnableCheats);
            Assert.That(session.TryEnter("normal", false, out _), Is.True); Assert.That(session.InNoCheatsZone, Is.True);
            Assert.Throws<InvalidOperationException>(session.EnableCheats); session.CommitEntry("normal", false); session.EnableCheats();
            Assert.That(session.TryEnter("restricted", true, out _), Is.False); var flags = session.CaptureSave(); session.End();
            session.Restore(flags, FORGE_CHEAT_POLICY.PLAYER_CHOICE); Assert.That(session.CheatsEnabled, Is.True);
            session.End(); session.Begin("clean", FORGE_CHEAT_POLICY.FORBIDDEN); Assert.That(session.CheatsEnabled, Is.False); Assert.Throws<InvalidOperationException>(session.EnableCheats);
        }
        /// <summary>Asserts testing Override Never Bypasses Host Authority using isolated fixture state.</summary>
        [Test] public void TestingOverrideNeverBypassesHostAuthority()
        {
            using var network = ForgeDiagnostics.RegisterNetwork(new Network { Host = false, Connected = true });
            var session = new DiagnosticsSession(); session.SetTestingOverride(true); session.Begin("client", FORGE_CHEAT_POLICY.PLAYER_CHOICE, true);
            Assert.Throws<InvalidOperationException>(session.EnableCheats); Assert.That(session.TryEnter("restricted", true, out _), Is.False);
            session.End(); Assert.Throws<InvalidOperationException>(() => session.Begin("required-client", FORGE_CHEAT_POLICY.REQUIRED, true));
        }
        /// <summary>Asserts invalid Policies Fail Closed using isolated fixture state.</summary>
        [Test] public void InvalidPoliciesFailClosed()
        { var session = new DiagnosticsSession(); Assert.Throws<ArgumentOutOfRangeException>(() => session.Begin("bad", (FORGE_CHEAT_POLICY)88)); Assert.That(session.Active, Is.False); }
        /// <summary>Asserts health Checks Are On Demand And Gameplay Changes Are Explicit using isolated fixture state.</summary>
        [Test] public void HealthChecksAreOnDemandAndGameplayChangesAreExplicit()
        {
            var service = Service(); int called = 0;
            using var registration = ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = "test", Id = "OnDemand", Description = "Only requested", Run = () => { called++; return new ForgeCheckResult("OnDemand", FORGE_CHECK_STATUS.PASS, "actual check"); } });
            using var mutation = ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = "test", Id = "Mutation", ChangesGameplay = true, Run = () => { called += 100; return new ForgeCheckResult("Mutation", FORGE_CHECK_STATUS.PASS, "mutated"); } });
            Assert.That(called, Is.Zero); var checks = service.RunChecks("test"); while (checks.MoveNext()) { } Assert.That(called, Is.EqualTo(1));
            checks = service.RunChecks("test", true); while (checks.MoveNext()) { } Assert.That(called, Is.EqualTo(2)); Assert.That(service.CheckResults.Last().Status, Is.EqualTo(FORGE_CHECK_STATUS.FAIL));
        }
        /// <summary>Asserts temporary History Deletes Only Its Own File using isolated fixture state.</summary>
        [Test] public void TemporaryHistoryDeletesOnlyItsOwnFile()
        { string path = _history.Path; Assert.That(File.Exists(path), Is.True); _history.Dispose(); Assert.That(File.Exists(path), Is.False); }
        /// <summary>Asserts stopped Service Cannot Advance Previously Yielded Health Work using isolated fixture state.</summary>
        [Test] public void StoppedServiceCannotAdvancePreviouslyYieldedHealthWork()
        {
            var service = Service(); int called = 0;
            using var token = ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = "stopped", Id = "pending", Run = () => { called++; return new ForgeCheckResult("pending", FORGE_CHECK_STATUS.PASS, "actual"); } });
            var checks = service.RunChecks("stopped"); Assert.That(checks.MoveNext(), Is.True);
            service.Dispose(); Assert.That(checks.MoveNext(), Is.False); Assert.That(called, Is.Zero); Assert.That(service.Checking, Is.False);
        }
        /// <summary>Asserts stopped Policy Preserves Read Only God Fallback using isolated fixture state.</summary>
        [Test] public void StoppedPolicyPreservesReadOnlyGodFallback()
        {
            var service = Service(); QuantumConsoleProcessor.GenerateCommandTable(); service.Dispose(); DiagnosticsService.Current = null;
            Assert.That(ForgeDiagnostics.CommandPolicyAvailable, Is.False);
            Assert.That(Assert.Throws<Exception>(() => QuantumConsoleProcessor.InvokeCommand("time-scale 0")).Message, Does.Contain("read-only"));
            Assert.That(QuantumConsoleProcessor.InvokeCommand("GeurtsGameForge.ListBricks"), Is.TypeOf<string>());
        }
        /// <summary>Asserts real Qc Execution And Help Respect Policy And Reject Nested Commands using isolated fixture state.</summary>
        [Test] public void RealQcExecutionAndHelpRespectPolicyAndRejectNestedCommands()
        {
            var service = Service(); QuantumConsoleProcessor.GenerateCommandTable(); _executions = 0;
            Assert.That(DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.PlayerEcho hello"), Is.EqualTo("hello"));
            Assert.That(Assert.Throws<Exception>(() => DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.DeveloperEcho secret")).Message, Does.Contain("Switch to the Developer tab"));
            Assert.That(_executions, Is.EqualTo(1));
            string playerHelp = (string)DiagnosticsCommandRouter.InvokeForResult("help");
            Assert.That(playerHelp, Does.Contain("GGF.Tests.PlayerEcho")); Assert.That(playerHelp, Does.Not.Contain("GGF.Tests.DeveloperEcho"));
            string[] playerHelpLines = playerHelp.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
            Assert.That(playerHelpLines[0], Is.EqualTo("Commands:"));
            Assert.That(playerHelpLines, Does.Contain("GGF.Tests.PlayerEcho"));
            Assert.That(playerHelpLines.Any(line => line.StartsWith("GGF.Tests.PlayerEcho ", StringComparison.Ordinal)), Is.False,
                "Each Help command name must occupy its own line; signatures and descriptions belong on indented lines below it.");
            int playerCommandLine = Array.IndexOf(playerHelpLines, "GGF.Tests.PlayerEcho");
            Assert.That(playerCommandLine, Is.GreaterThanOrEqualTo(0));
            Assert.That(playerHelpLines[playerCommandLine + 1], Does.StartWith("  "));
            Assert.That(Assert.Throws<Exception>(() => DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.Unclassified")).Message, Does.Contain("no Game Forge policy"));
            service.SelectTab(FORGE_AUDIENCE.DEVELOPER);
            string developerHelp = (string)DiagnosticsCommandRouter.InvokeForResult("help GGF.Tests");
            string[] developerHelpLines = developerHelp.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
            Assert.That(developerHelpLines, Does.Contain("GGF.Tests.PlayerEcho"));
            Assert.That(developerHelpLines, Does.Contain("GGF.Tests.DeveloperEcho"));
            Assert.That(developerHelpLines.Where(line => line.StartsWith("GGF.Tests.", StringComparison.Ordinal)).Distinct().Count(),
                Is.EqualTo(developerHelpLines.Count(line => line.StartsWith("GGF.Tests.", StringComparison.Ordinal))));
            string filteredHelp = (string)DiagnosticsCommandRouter.InvokeForResult("help GGF.Tests.PlayerEcho");
            string[] filteredHelpLines = filteredHelp.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
            int filteredCommandLine = Array.IndexOf(filteredHelpLines, "GGF.Tests.PlayerEcho");
            Assert.That(filteredHelpLines[0], Is.EqualTo("Commands:"));
            Assert.That(filteredCommandLine, Is.GreaterThan(0));
            Assert.That(filteredHelpLines[filteredCommandLine + 1], Does.StartWith("  Parameters: text [PLAYER]"));
            Assert.That((string)DiagnosticsCommandRouter.InvokeForResult("help GGF.Tests.DoesNotExist"), Does.StartWith("No permitted commands match"));
            Assert.That(DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.DeveloperEcho permitted"), Is.EqualTo("permitted"));
            Assert.That(Assert.Throws<Exception>(() => DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.DeveloperEcho {GeurtsGameForge.Diagnostics.SelectTab PLAYER}")).Message, Does.Contain("Nested command"));
            Assert.That(service.Preferences.LastTab, Is.EqualTo(FORGE_AUDIENCE.DEVELOPER));
            Assert.That(Assert.Throws<Exception>(() => DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.Cheat")).Message, Does.Contain("No gameplay session"));
            service.Session.Begin("test", FORGE_CHEAT_POLICY.PLAYER_CHOICE); service.Session.EnableCheats();
            Assert.That(DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.Cheat"), Is.EqualTo("cheat"));
            foreach (var command in QuantumConsoleProcessor.GetAllCommands().Where(x => x.CommandName == "time-scale"))
                Assert.That(DiagnosticsCommandGate.Policy(command) != null, Is.EqualTo(command.ParamCount == 0));
        }
        private static int _executions;
        /// <summary>Asserts actual Qc Router Captures Responses And Errors With Explicit Audience using isolated fixture state.</summary>
        [Test] public void ActualQcRouterCapturesResponsesAndErrorsWithExplicitAudience()
        {
            var service = Service(); QuantumConsoleProcessor.GenerateCommandTable(); service.PauseDisplay(true);
            QuantumConsoleProcessor.InvokeCommand("GGF.Tests.PlayerEcho routed");
            Assert.That(service.ReadPage().Last().Record.Message, Is.EqualTo("routed"));
            QuantumConsoleProcessor.InvokeCommand("GGF.Tests.DeveloperEcho secret");
            var error = service.ReadPage().Last().Record;
            Assert.That(error.Message, Does.Contain("Switch to the Developer tab")); Assert.That(error.Severity, Is.EqualTo(FORGE_SEVERITY.ERROR)); Assert.That(error.Details, Is.Not.Empty);
            QuantumConsoleProcessor.InvokeCommand("GeurtsGameForge.Diagnostics.InternalDispatch forged");
            Assert.That(service.ReadPage().Last().Record.Message, Does.Contain("cannot be called directly"));
            service.SelectTab(FORGE_AUDIENCE.DEVELOPER);
            QuantumConsoleProcessor.InvokeCommand("GGF.Tests.DeveloperEcho ({GeurtsGameForge.Diagnostics.SelectTab PLAYER})");
            Assert.That(service.Preferences.LastTab, Is.EqualTo(FORGE_AUDIENCE.DEVELOPER));
            Assert.That(service.ReadPage().Last().Record.Severity, Is.EqualTo(FORGE_SEVERITY.ERROR));
        }
        /// <summary>Asserts attributed Field Commands Use Safe Metadata using isolated fixture state.</summary>
        [Test] public void AttributedFieldCommandsUseSafeMetadata()
        {
            Service(); QuantumConsoleProcessor.GenerateCommandTable();
            _field = 7; Assert.That(DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.Field"), Is.EqualTo(7));
            DiagnosticsCommandRouter.InvokeForResult("GGF.Tests.Field 9"); Assert.That(_field, Is.EqualTo(9));
        }
        [Command("GGF.Tests.Field"), ForgeCommand(FORGE_AUDIENCE.PLAYER)] private static int _field;
        /// <summary>Echoes text and records the execution of the test's Player command.</summary>
        /// <param name="text">The argument to echo.</param>
        /// <returns>The unchanged text.</returns>
        [Command("GGF.Tests.PlayerEcho"), ForgeCommand(FORGE_AUDIENCE.PLAYER)] private static string PlayerEcho(string text) { _executions++; return text; }
        /// <summary>Echoes text and records the execution of the test's Developer command.</summary>
        /// <param name="text">The argument to echo.</param>
        /// <returns>The unchanged text.</returns>
        [Command("GGF.Tests.DeveloperEcho"), ForgeCommand(FORGE_AUDIENCE.DEVELOPER)] private static string DeveloperEcho(string text) { _executions++; return text; }
        /// <summary>Records execution if a command without an audience policy reaches its handler.</summary>
        /// <returns>A sentinel used to detect unwanted execution.</returns>
        [Command("GGF.Tests.Unclassified")] private static string Unclassified() { _executions++; return "unsafe"; }
        /// <summary>Exercises explicit cheat authorization in a classified Developer command.</summary>
        /// <returns>The success response after authorization.</returns>
        [Command("GGF.Tests.Cheat"), ForgeCommand(FORGE_AUDIENCE.DEVELOPER, Cheat = true)] private static string Cheat() { DiagnosticsService.Current.Session.RequireCheat(); return "cheat"; }
        /// <summary>Asserts gpu Engine Grouping Keeps Physical Engine Identity using isolated fixture state.</summary>
        [Test] public void GpuEngineGroupingKeepsPhysicalEngineIdentity()
        {
            Assert.That(DiagnosticsPerformance.EngineIdentity("pid_1_luid_0x1_phys_0_eng_3_engtype_3D"), Is.EqualTo(DiagnosticsPerformance.EngineIdentity("pid_2_luid_0x1_phys_0_eng_3_engtype_3D")));
            Assert.That(DiagnosticsPerformance.EngineIdentity("pid_1_luid_0x1_phys_0_eng_4_engtype_3D"), Is.Not.EqualTo(DiagnosticsPerformance.EngineIdentity("pid_1_luid_0x1_phys_0_eng_3_engtype_3D")));
            Assert.That(DiagnosticsPerformance.EngineIdentity("_Total"), Is.Null);
        }
        /// <summary>Asserts overlay Layout Clamps Manual Size And Position Inside Canvas using isolated fixture state.</summary>
        [Test] public void OverlayLayoutClampsManualSizeAndPositionInsideCanvas()
        {
            Assert.That(DiagnosticsConsolePanel.ClampOverlaySize(new Vector2(50, 20), new Vector2(1920, 1080)), Is.EqualTo(new Vector2(220, 60)));
            Assert.That(DiagnosticsConsolePanel.ClampOverlaySize(new Vector2(3000, 2000), new Vector2(800, 600)), Is.EqualTo(new Vector2(784, 584)));
            Assert.That(DiagnosticsConsolePanel.ClampOverlaySize(new Vector2(300, 200), new Vector2(180, 50)), Is.EqualTo(new Vector2(164, 34)));
            Assert.That(DiagnosticsConsolePanel.ClampOverlayPosition(new Vector2(200, 100), new Vector2(300, 120), new Vector2(800, 600)), Is.EqualTo(new Vector2(-8, -8)));
            Assert.That(DiagnosticsConsolePanel.ClampOverlayPosition(new Vector2(-900, -700), new Vector2(300, 120), new Vector2(800, 600)), Is.EqualTo(new Vector2(-492, -472)));
        }
        /// <summary>Asserts overlay Preferences Repair Invalid Persisted Layout Without Overwriting Valid Manual Choice using isolated fixture state.</summary>
        [Test] public void OverlayPreferencesRepairInvalidPersistedLayoutWithoutOverwritingValidManualChoice()
        {
            var preferences = new DiagnosticsPreferences { OverlayAutoSize = false, OverlayPosition = new Vector2(-120, -80), OverlaySize = new Vector2(360, 140) };
            preferences.Validate();
            Assert.That(preferences.OverlayAutoSize, Is.False); Assert.That(preferences.OverlayPosition, Is.EqualTo(new Vector2(-120, -80))); Assert.That(preferences.OverlaySize, Is.EqualTo(new Vector2(360, 140)));
            preferences.OverlayPosition = new Vector2(float.NaN, 0); preferences.OverlaySize = new Vector2(10, float.PositiveInfinity); preferences.Validate();
            Assert.That(preferences.OverlayPosition, Is.EqualTo(new Vector2(-16, -16))); Assert.That(preferences.OverlaySize, Is.EqualTo(new Vector2(410, 210)));
        }
        /// <summary>Asserts overlay Resize Grip Uses Font Safe Basic Ascii using isolated fixture state.</summary>
        [Test] public void OverlayResizeGripUsesFontSafeBasicAscii()
        {
            Assert.That(DiagnosticsConsolePanel.ResizeGripLabel, Is.EqualTo("//"));
            Assert.That(DiagnosticsConsolePanel.ResizeGripLabel.All(character => character >= ' ' && character <= '~'), Is.True);
        }
        /// <summary>Loading pre-slider settings retains the former overlay opacity and all saved layout choices.</summary>
        /// <param name="exportedDefaults">Caller-supplied bool input selecting the exported defaults for this operation.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void LegacyOverlaySettingsKeepDefaultTransparencyThroughGodStore(bool exportedDefaults)
        {
            var record = new BrickSettingsRecord
            {
                id = DiagnosticsBrick.PackageId, enabled = false,
                json = "{\"FramesPerSecond\":true,\"OverlayAutoSize\":false,\"OverlayPosition\":{\"x\":-120,\"y\":-80},\"OverlaySize\":{\"x\":360,\"y\":140}}"
            };
            string path = Path.Combine(_directory, DiagnosticsBrick.PackageId + ".json");
            string legacy = JsonUtility.ToJson(record);
            if (!exportedDefaults) File.WriteAllText(path, legacy);
            var store = new BrickSettingsStore(_directory, new BrickSettingsBundle { bricks = exportedDefaults ? new[] { record } : Array.Empty<BrickSettingsRecord>() });

            var preferences = store.Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId);
            Assert.That(preferences.OverlayBackgroundTransparency, Is.EqualTo(12), "God's load must retain the new field initializer when old JSON omits it.");
            preferences.Validate();

            Assert.That(preferences.OverlayBackgroundTransparency, Is.EqualTo(12));
            Assert.That(preferences.FramesPerSecond, Is.True); Assert.That(preferences.OverlayAutoSize, Is.False);
            Assert.That(preferences.OverlayPosition, Is.EqualTo(new Vector2(-120, -80))); Assert.That(preferences.OverlaySize, Is.EqualTo(new Vector2(360, 140)));
            Assert.That(store.Read(DiagnosticsBrick.PackageId).enabled, Is.False);
            if (exportedDefaults) Assert.That(File.Exists(path), Is.False, "Reading exported defaults must not create an override.");
            else Assert.That(File.ReadAllText(path), Is.EqualTo(legacy), "Loading an older record must not rewrite it.");
        }
        /// <summary>The shared store preserves deliberate transparency endpoints and fractional Editor choices.</summary>
        /// <param name="value">The float value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        [TestCase(0f)]
        [TestCase(37.5f)]
        [TestCase(100f)]
        public void OverlayTransparencyPersistsThroughFreshGodStore(float value)
        {
            var store = new BrickSettingsStore(_directory);
            var preferences = store.Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId);
            Assert.That(preferences.OverlayBackgroundTransparency, Is.EqualTo(12));
            store.SetEnabled(DiagnosticsBrick.PackageId, false);
            preferences.OverlayBackgroundTransparency = value;
            store.Save(DiagnosticsBrick.PackageId, preferences);

            var reloaded = new BrickSettingsStore(_directory).Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId);
            reloaded.Validate();

            Assert.That(reloaded.OverlayBackgroundTransparency, Is.EqualTo(value));
            Assert.That(store.Read(DiagnosticsBrick.PackageId).enabled, Is.False, "An appearance preference must not enable its brick.");
        }
        /// <summary>Malformed transparency values cannot create invalid UI alpha values.</summary>
        /// <param name="value">The float value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <param name="expected">Caller-supplied float input selecting the expected for this operation.</param>
        [TestCase(-10f, 0f)]
        [TestCase(110f, 100f)]
        [TestCase(float.NaN, 12f)]
        [TestCase(float.PositiveInfinity, 12f)]
        [TestCase(float.NegativeInfinity, 12f)]
        public void OverlayTransparencyRepairsInvalidValues(float value, float expected)
        {
            var preferences = new DiagnosticsPreferences { OverlayBackgroundTransparency = value };
            preferences.Validate();
            Assert.That(preferences.OverlayBackgroundTransparency, Is.EqualTo(expected));
        }
        /// <summary>Supplies mutable connection and host state for isolated multiplayer policy tests.</summary>
        private sealed class Network : IForgeNetworkContext { public bool Host, Connected; public bool IsConnected => Connected; public bool HasHostAuthority => Host; public int PingMilliseconds => 47; }
    }
}
