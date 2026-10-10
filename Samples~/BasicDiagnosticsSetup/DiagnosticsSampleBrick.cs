// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using QFSW.QC;
using UnityEngine;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Diagnostics.Sample
{
    /// <summary>Small game-owned fixture demonstrating real session, save, entry, inspection and health hooks without a networking/save framework.</summary>
    [Brick, Preserve]
    public sealed class DiagnosticsSampleBrick : IBrick
    {
        private static DiagnosticsSampleBrick _current;
        private int _coins;
        private string _zone = "Menu";
        public string Id => "com.geurts.gameforge.diagnosticssample";
        public string DisplayName => "Geurts Game Forge Diagnostics integration sample";
        public string Version => "0.7.0";
        public string[] Dependencies => new[] { BrickHost.GodId };
        private static IForgeGameplaySession Session
        {
            get
            {
                if (BrickHost.Current != null && BrickHost.Current.TryGet<IForgeGameplaySession>(out var session)) return session;
                throw new InvalidOperationException("Enable Diagnostics in God's Brick Manager to run the session-policy sample.");
            }
        }
        /// <summary>Registers domain-owned facts without running a health check or beginning a gameplay session.</summary>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        public void Start(BrickContext context)
        {
            _current = this; ForgeLog.RegisterTopics("SampleGame", "Inventory");
            context.Own(ForgeDiagnostics.Register(new ForgeInspection { Owner = Id, Id = "Coins", Label = "Sample coins", Audience = FORGE_AUDIENCE.PLAYER, Read = () => _coins.ToString() }));
            context.Own(ForgeDiagnostics.Register(new ForgeInspection { Owner = Id, Id = "Zone", Label = "Current sample zone", Audience = FORGE_AUDIENCE.DEVELOPER, Read = () => _zone }));
            context.Own(ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = Id, Id = "Inventory", Description = "Sample inventory invariant", Run = () => new ForgeCheckResult("Inventory", _coins >= 0 ? FORGE_CHECK_STATUS.PASS : FORGE_CHECK_STATUS.FAIL, "Current coins: " + _coins, _coins >= 0 ? "" : "Repair the sample inventory owner; Diagnostics does not change it.") }));
            context.Own(ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = Id, Id = "GrantCoin", Description = "Exercise the real sample coin-grant path", Deep = true, ChangesGameplay = true, Run = () =>
            { int before = _coins; AddCoins(1); return new ForgeCheckResult("GrantCoin", _coins == before + 1 ? FORGE_CHECK_STATUS.PASS : FORGE_CHECK_STATUS.FAIL, "Granted one real sample coin. Cheat changes persist until this sample session ends."); } }));
            ForgeLog.Info("Diagnostics sample registered; start a gameplay session explicitly.", FORGE_AUDIENCE.DEVELOPER, null, "SampleGame");
        }
        /// <summary>Withdraws only this sample's state; God owns registration cleanup and Diagnostics owns its own service.</summary>
        public void Stop() { if (_current == this) _current = null; }
        [Command("GeurtsGameForge.Sample.Begin", "Begins a PLAYER_CHOICE, FORBIDDEN or REQUIRED gameplay session; default PLAYER_CHOICE."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Begin(FORGE_CHEAT_POLICY policy = FORGE_CHEAT_POLICY.PLAYER_CHOICE)
        { Session.Begin(Guid.NewGuid().ToString("N"), policy); _current._coins = 0; _current._zone = "Playground"; return "Sample gameplay started: " + policy; }
        [Command("GeurtsGameForge.Sample.End", "Explicitly ends/discards the sample gameplay session; application history stays available."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string End() { Session.End(); _current._coins = 0; _current._zone = "Menu"; return "Sample session ended. A new clean run can now begin."; }
        [Command("GeurtsGameForge.Sample.Enter", "Tries a zone transition. noCheats marks restricted content; simulateFailure proves preflight cannot change current-zone policy."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Enter(string zone, bool noCheats, bool simulateFailure = false)
        {
            if (!Session.TryEnter(zone, noCheats, out string reason)) return reason;
            if (simulateFailure) return "Destination loading failed. Current zone and policy were not changed.";
            // A real scene loader would complete preparation here, then commit before enabling destination gameplay.
            Session.CommitEntry(zone, noCheats); _current._zone = zone; return "Entered " + zone;
        }
        [Command("GeurtsGameForge.Sample.AddCoins", "Grants real sample coins; requires the session's cheat flag and host authority where applicable."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER, Cheat = true), Preserve]
        private static string AddCoins(int count)
        {
            Session.RequireCheat(); if (count <= 0 || count > 100000) throw new ArgumentOutOfRangeException(nameof(count));
            _current._coins = checked(_current._coins + count);
            ForgeLog.Info("Granted " + count + " sample coins.", FORGE_AUDIENCE.PLAYER, null, "SampleGame", "Inventory"); return "Coins: " + _current._coins;
        }
        [Serializable] private sealed class SaveData { public ForgeGameplaySaveFlags Flags; public int Coins; }
        private static string SavePath => Path.Combine(Application.persistentDataPath, "GeurtsDiagnosticsSampleSave.json");
        [Command("GeurtsGameForge.Sample.Save", "Writes the sample game's save payload, including irreversible session cheat provenance. Not a log export."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Save()
        { File.WriteAllText(SavePath, JsonUtility.ToJson(new SaveData { Flags = Session.CaptureSave(), Coins = _current._coins })); return "Sample save written with its cheat flag."; }
        [Command("GeurtsGameForge.Sample.Load", "Restores the sample save into a new session. End the current session first."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Load()
        {
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            if (data == null || data.Flags == null || data.Coins < 0) throw new InvalidDataException("Invalid sample save.");
            Session.Restore(data.Flags, FORGE_CHEAT_POLICY.PLAYER_CHOICE); _current._coins = data.Coins; _current._zone = "Playground";
            return "Restored sample coins and saved cheat provenance.";
        }
    }
}
