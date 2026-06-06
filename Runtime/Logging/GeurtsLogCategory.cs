// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Defines the first-slice runtime categories available to Geurts diagnostics logging and filtering.
    /// </summary>
    public enum GEURTS_LOG_CATEGORY
    {
        /// <summary>
        /// Core framework and bootstrap diagnostics.
        /// </summary>
        CORE = 0,

        /// <summary>
        /// Diagnostics brick setup, state, command, and validation output.
        /// </summary>
        DIAGNOSTICS = 1,

        /// <summary>
        /// Runtime performance monitoring, sampling, and overlay output.
        /// </summary>
        PERFORMANCE = 2,

        /// <summary>
        /// Multiplayer, networking, replication, and connection diagnostics.
        /// </summary>
        MULTIPLAYER = 3,

        /// <summary>
        /// Artificial intelligence, agent, decision, and behaviour diagnostics.
        /// </summary>
        ARTIFICIAL_INTELLIGENCE = 4,

        /// <summary>
        /// Gameplay systems, mechanics, rules, and state diagnostics.
        /// </summary>
        GAMEPLAY = 5,

        /// <summary>
        /// User interface, menu, HUD, and interaction diagnostics.
        /// </summary>
        USER_INTERFACE = 6,

        /// <summary>
        /// Audio playback, mixer, music, voice, and sound effect diagnostics.
        /// </summary>
        AUDIO = 7,

        /// <summary>
        /// Save, load, persistence, and profile diagnostics.
        /// </summary>
        SAVE_LOAD = 8,

        /// <summary>
        /// Scene loading, transition, bootstrap, and additive scene diagnostics.
        /// </summary>
        SCENE_LOADING = 9,

        /// <summary>
        /// Player input, control mapping, device, and rebinding diagnostics.
        /// </summary>
        INPUT = 10,

        /// <summary>
        /// Runtime settings, configuration, and option diagnostics.
        /// </summary>
        SETTINGS = 11,

        /// <summary>
        /// Player-facing bug report and issue export diagnostics.
        /// </summary>
        BUG_REPORTS = 12
    }
}
