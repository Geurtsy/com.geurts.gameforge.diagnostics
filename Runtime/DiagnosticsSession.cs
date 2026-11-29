// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Gameplay-session policy; scene transitions never reset sticky cheat state. Game code owns the actual gameplay/save/network changes.</summary>
    public sealed class DiagnosticsSession : IForgeGameplaySession
    {
        public bool Active { get; private set; }
        public bool CheatsEnabled { get; private set; }
        public bool TestingOverride { get; private set; }
        public string SessionId { get; private set; }
        public FORGE_CHEAT_POLICY Policy { get; private set; }
        public bool Multiplayer { get; private set; }
        public bool InNoCheatsZone { get; private set; }
        public event Action Ended;
        public static bool TestingAvailable
        {
            get
            {
#if UNITY_EDITOR || GGF_INTERNAL_TESTS
                return true;
#else
                return false;
#endif
            }
        }
        /// <summary>Begins an explicitly separate gameplay session. End the previous session before starting another.</summary>
        /// <param name="id">Stable identity selecting the requested owner, definition or authored route; existing saved identities are retained.</param>
        /// <param name="policy">Caller-supplied FORGE_CHEAT_POLICY input selecting the policy for this operation.</param>
        /// <param name="multiplayer">Caller-supplied bool input selecting the multiplayer for this operation.</param>
        /// <param name="enableCheats">Caller-supplied bool input selecting the enable cheats for this operation.</param>
        public void Begin(string id, FORGE_CHEAT_POLICY policy, bool multiplayer = false, bool enableCheats = false)
        {
            if (Active) throw new InvalidOperationException("End the current gameplay session before starting another.");
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A gameplay session identity is required.");
            if (!Enum.IsDefined(typeof(FORGE_CHEAT_POLICY), policy)) throw new ArgumentOutOfRangeException(nameof(policy));
            if (policy == FORGE_CHEAT_POLICY.FORBIDDEN && enableCheats && !TestingOverride) throw new InvalidOperationException("This gameplay session forbids cheats.");
            bool enable = policy == FORGE_CHEAT_POLICY.REQUIRED || enableCheats;
            if (enable && multiplayer && !(ForgeDiagnostics.Network?.HasHostAuthority ?? false)) throw new InvalidOperationException("Host/server authority is required for a cheat-enabled multiplayer session.");
            Active = true; SessionId = id; Policy = policy; Multiplayer = multiplayer; CheatsEnabled = enable; InNoCheatsZone = false;
        }
        /// <summary>Ends/discards this gameplay session. The game must release its temporary gameplay state; application log history is unaffected.</summary>
        public void End() { Active = false; CheatsEnabled = false; SessionId = null; Multiplayer = false; InNoCheatsZone = false; Ended?.Invoke(); }
        /// <summary>Enables cheats for the remainder of this gameplay session. There is deliberately no disable/rollback operation.</summary>
        public void EnableCheats()
        {
            RequireActive(); RequireAuthority();
            if (!TestingOverride && (Policy == FORGE_CHEAT_POLICY.FORBIDDEN || InNoCheatsZone)) throw new InvalidOperationException("Cheats are forbidden by this session or current zone.");
            CheatsEnabled = true;
        }
        /// <summary>Checks execution immediately before a gameplay mutation, including host/server authority even with a testing override.</summary>
        public void RequireCheat()
        {
            RequireActive(); RequireAuthority();
            if (!CheatsEnabled) throw new InvalidOperationException("Enable cheats for this gameplay session first. They remain enabled until the session ends.");
            if (!TestingOverride && (Policy == FORGE_CHEAT_POLICY.FORBIDDEN || InNoCheatsZone)) throw new InvalidOperationException("This session or area forbids cheats.");
        }
        /// <summary>Pure preflight before loading a game/scene; leaves the current zone untouched even on success.</summary>
        /// <param name="destination">Caller-supplied string input selecting the destination for this operation.</param>
        /// <param name="noCheats">Caller-supplied bool input selecting the no cheats for this operation.</param>
        /// <param name="reason">Actionable explanation returned to the caller when the requested capability cannot proceed.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool TryEnter(string destination, bool noCheats, out string reason)
        {
            RequireActive();
            if (string.IsNullOrWhiteSpace(destination)) throw new ArgumentException("A destination identity is required.");
            if (CheatsEnabled && noCheats && !TestingOverride) { reason = "This cheat-enabled session cannot enter " + destination + ". End the session and start a clean one."; return false; }
            if (Multiplayer && TestingOverride && noCheats && !(ForgeDiagnostics.Network?.HasHostAuthority ?? false)) { reason = "A client testing override cannot bypass server entry policy."; return false; }
            reason = ""; return true;
        }
        /// <summary>Revalidates and commits policy after a successful transition, before enabling destination gameplay.</summary>
        /// <param name="destination">Caller-supplied string input selecting the destination for this operation.</param>
        /// <param name="noCheats">Caller-supplied bool input selecting the no cheats for this operation.</param>
        public void CommitEntry(string destination, bool noCheats)
        {
            if (!TryEnter(destination, noCheats, out string reason)) throw new InvalidOperationException(reason);
            InNoCheatsZone = noCheats;
        }
        /// <summary>Returns the flag to include in the game's save payload.</summary>
        /// <returns>The ForgeGameplaySaveFlags result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgeGameplaySaveFlags CaptureSave() { RequireActive(); return new ForgeGameplaySaveFlags { SessionId = SessionId, CheatsEnabled = CheatsEnabled }; }
        /// <summary>Restores saved cheat provenance into a new explicit gameplay session.</summary>
        /// <param name="flags">Caller-supplied ForgeGameplaySaveFlags input selecting the flags for this operation.</param>
        /// <param name="policy">Caller-supplied FORGE_CHEAT_POLICY input selecting the policy for this operation.</param>
        /// <param name="multiplayer">Caller-supplied bool input selecting the multiplayer for this operation.</param>
        public void Restore(ForgeGameplaySaveFlags flags, FORGE_CHEAT_POLICY policy, bool multiplayer = false)
        { if (flags == null) throw new ArgumentNullException(nameof(flags)); Begin(flags.SessionId, policy, multiplayer, flags.CheatsEnabled); }
        /// <summary>Activates the visibly labelled testing capability only in Editor/designated internal builds.</summary>
        /// <param name="value">The bool value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        public void SetTestingOverride(bool value)
        {
            if (!TestingAvailable) throw new InvalidOperationException("Testing override is only available in Unity Editor or GGF_INTERNAL_TESTS builds.");
            if (!value && Active && CheatsEnabled && InNoCheatsZone) throw new InvalidOperationException("End the test gameplay session before leaving testing override in a restricted zone.");
            TestingOverride = value;
        }
        /// <summary>Rejects session operations until the game explicitly starts a gameplay session.</summary>
        private void RequireActive() { if (!Active) throw new InvalidOperationException("No gameplay session is active. The game must explicitly start one."); }
        /// <summary>Rejects multiplayer cheat changes without host or server authority.</summary>
        private void RequireAuthority() { if (Multiplayer && !(ForgeDiagnostics.Network?.HasHostAuthority ?? false)) throw new InvalidOperationException("This cheat requires host/server authority; client overrides cannot bypass it."); }
    }
}
