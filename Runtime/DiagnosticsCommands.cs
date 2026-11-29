// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God;
using QFSW.QC;
using QFSW.QC.Suggestors;
using QFSW.QC.Utilities;
using UnityEngine;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Quantum Console injection runs after macro expansion and before parsing/execution, including nested expressions.</summary>
    [Preserve]
    public sealed class DiagnosticsCommandGate : IQcPreprocessor, IQcSuggestionFilter
    {
        public int Priority => int.MinValue;
        private static readonly HashSet<string> _help = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "help", "man", "manual", "commands", "all-commands", "user-commands" };
        /// <summary>Enforces command classification and session/authority policy before any target method runs.</summary>
        /// <param name="text">Caller-supplied string input selecting the text for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string Process(string text)
        {
            var service = DiagnosticsService.Current;
            if (service == null) return text;
            var parts = text.Trim().SplitScoped(' ').Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
            if (parts.Length == 0) return text;
            if (parts.Skip(1).Any(x => x.StartsWith("{", StringComparison.Ordinal))) throw new InvalidOperationException("Nested command expressions are not supported by this policy adapter. Run each classified command separately.");
            string name = parts[0].Split('<')[0];
            if (name == DiagnosticsCommandRouter.DispatchName)
            {
                if (!DiagnosticsCommandRouter.PermittedTicket(parts)) throw new InvalidOperationException("The internal dispatcher cannot be called directly.");
                return text;
            }
            if (_help.Contains(name))
                return "GeurtsGameForge.Diagnostics.Help" + (parts.Length > 1 ? " " + parts[1] : "");
            var matches = QuantumConsoleProcessor.GetAllCommands().Where(x => x.CommandName == name && (x.ParamCount == parts.Length - 1 || (x.HasParamsArgument && parts.Length - 1 >= x.ParamCount - 1))).ToArray();
            if (matches.Length == 0) throw new InvalidOperationException("Use the full registered command name and a supported parameter count. Run GeurtsGameForge.Diagnostics.Help for permitted signatures.");
            foreach (var command in matches)
            {
                var policy = Policy(command);
                if (policy == null) throw new InvalidOperationException("This command has no Game Forge policy. Its owner must register Player/Developer and Cheat classification before runtime use: " + name);
                if (policy.Audience == FORGE_AUDIENCE.DEVELOPER && service.Preferences.LastTab == FORGE_AUDIENCE.PLAYER) throw new InvalidOperationException("Switch to the Developer tab to run " + name + ".");
                if (policy.Cheat) service.Session.RequireCheat();
                Type returnType = ReturnType(command);
                if (command.MethodData.IsDefined(typeof(System.Runtime.CompilerServices.AsyncStateMachineAttribute), false) || returnType == typeof(object) || typeof(System.Threading.Tasks.Task).IsAssignableFrom(returnType) || typeof(System.Collections.IEnumerator).IsAssignableFrom(returnType) || typeof(IEnumerable<ICommandAction>).IsAssignableFrom(returnType))
                    throw new InvalidOperationException("Async command owners must use an explicit Game Forge response adapter so audience classification is retained.");
            }
            return text;
        }
        /// <summary>Resolves command result types, including supported Quantum Console field commands.</summary>
        /// <param name="command">The discovered command metadata.</param>
        /// <returns>The type used to classify the command's response behavior.</returns>
        private static Type ReturnType(CommandData command)
        {
            // QC's public field-command metadata uses a MethodInfo subclass whose ReturnType is not implemented.
            // Resolve ordinary fields through public reflection; delegate fields require an explicit method adapter.
            try { return command.MethodData.ReturnType; }
            catch (NotImplementedException)
            {
                var field = command.MethodData.DeclaringType.GetField(command.MethodData.Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
                if (field == null || typeof(Delegate).IsAssignableFrom(field.FieldType)) throw new InvalidOperationException("Delegate field commands require a classified method adapter.");
                return command.MethodData.GetParameters().Length == 0 ? field.FieldType : typeof(void);
            }
        }
        /// <summary>Filters QC's actual command and command-name suggestions; arbitrary macro suggestions are not exposed.</summary>
        /// <param name="suggestion">Caller-supplied IQcSuggestion input selecting the suggestion for this operation.</param>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public bool IsSuggestionPermitted(IQcSuggestion suggestion, SuggestionContext context)
        {
            if (DiagnosticsService.Current == null) return true;
            if (suggestion is CommandSuggestion command) return Visible(command.Command);
            var commands = QuantumConsoleProcessor.GetAllCommands().Where(x => x.CommandName == suggestion.PrimarySignature).ToArray();
            if (commands.Length > 0) return commands.Any(Visible);
            if (context.Depth == 0) return false;
            return true;
        }
        /// <summary>Returns policy declared on a real QC command method.</summary>
        /// <param name="command">Caller-supplied CommandData input selecting the command for this operation.</param>
        /// <returns>The ForgeCommandAttribute result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeCommandAttribute Policy(CommandData command)
        {
            var method = command.MethodData;
            var declared = method.GetCustomAttribute<ForgeCommandAttribute>();
            if (declared != null) return declared;
            if (method.IsSpecialName)
            {
                string propertyName = method.Name.StartsWith("get_") || method.Name.StartsWith("set_") ? method.Name.Substring(4) : null;
                if (propertyName != null) declared = method.DeclaringType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)?.GetCustomAttribute<ForgeCommandAttribute>();
                if (declared != null) return declared;
            }
            // Narrow adapters for installed read-only QC utilities. Never authorize a setter or new overload by alias.
            if (!method.IsStatic || method.IsGenericMethod || command.HasParamsArgument) return null;
            string assembly = method.DeclaringType.Assembly.GetName().Name, type = method.DeclaringType.FullName;
            var parameters = method.GetParameters();
            if (assembly == "QFSW.QC" && type == "QFSW.QC.QuantumConsoleProcessor" && method.Name == "get_LoadedCommandCount" && parameters.Length == 0 && command.CommandName == "command-count") return new ForgeCommandAttribute(FORGE_AUDIENCE.DEVELOPER);
            if (assembly != "QFSW.QC.Extras") return null;
            string key = type + "." + method.Name + ":" + command.CommandName;
            bool allowed = parameters.Length == 0 && new[] {
                "QFSW.QC.Extras.GraphicsCommands.get_MaxFPS:max-fps", "QFSW.QC.Extras.GraphicsCommands.get_VSync:vsync", "QFSW.QC.Extras.GraphicsCommands.get_MSAA:msaa",
                "QFSW.QC.Extras.ScreenCommands.get_Fullscreen:fullscreen", "QFSW.QC.Extras.ScreenCommands.get_DPI:screen-dpi", "QFSW.QC.Extras.ScreenCommands.GetCurrentResolution:current-resolution",
                "QFSW.QC.Extras.ScreenCommands.GetSupportedResolutions:supported-resolutions", "QFSW.QC.Extras.TimeCommands.get_TimeScale:time-scale",
                "QFSW.QC.Extras.SceneCommands.GetAllScenes:all-scenes", "QFSW.QC.Extras.SceneCommands.GetLoadedScenes:loaded-scenes", "QFSW.QC.Extras.SceneCommands.GetCurrentScene:active-scene",
                "QFSW.QC.Extras.UtilCommands.GetSceneHierarchy:get-scene-hierarchy" }.Contains(key);
            allowed |= parameters.Length == 1 && ((key == "QFSW.QC.Extras.UtilCommands.ExtractObjectInfo:get-object-info" && parameters[0].ParameterType == typeof(GameObject)) || (key == "QFSW.QC.Extras.TypeCommands.GetEnumInfo:enum-info" && parameters[0].ParameterType == typeof(Type)));
            return allowed ? new ForgeCommandAttribute(FORGE_AUDIENCE.DEVELOPER) : null;
        }
        /// <summary>Describes commands permitted in the selected tab without hiding a Cheat command's enablement instructions.</summary>
        /// <param name="command">Caller-supplied CommandData input selecting the command for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public static bool Visible(CommandData command)
        {
            var policy = Policy(command);
            return policy != null && (policy.Audience == FORGE_AUDIENCE.PLAYER || DiagnosticsService.Current?.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER);
        }
    }

    /// <summary>Full-name commands share the same service and preferences as runtime and Odin views.</summary>
    [Preserve]
    public static class DiagnosticsCommands
    {
        private static DiagnosticsService Service => DiagnosticsService.Current ?? throw new InvalidOperationException("Diagnostics is stopped. Enable it in God's Brick Manager.");
        /// <summary>Formats the currently permitted command signatures and help details.</summary>
        /// <param name="commandName">An optional command-name search term.</param>
        /// <returns>The matching command help or current empty result message.</returns>
        [Command("GeurtsGameForge.Diagnostics.Help", "Lists permitted real Quantum Console commands, classifications and parameter guidance."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Help(string commandName = "")
        {
            string[] commands = QuantumConsoleProcessor.GetAllCommands().Where(DiagnosticsCommandGate.Visible)
                .Where(x => string.IsNullOrEmpty(commandName) || x.CommandName.IndexOf(commandName, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(x => x.CommandName, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.CommandSignature, StringComparer.OrdinalIgnoreCase)
                .GroupBy(x => x.CommandName, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.Key + "\n" + string.Join("\n", group.Select(command => "  " + HelpDetails(command))))
                .ToArray();
            return commands.Length == 0 ? "No permitted commands match '" + commandName + "'." : "Commands:\n\n" + string.Join("\n\n", commands);
        }

        /// <summary>Formats one command signature's parameter, audience and policy details.</summary>
        /// <param name="command">The visible Quantum Console command.</param>
        /// <returns>The command's concise help description.</returns>
        private static string HelpDetails(CommandData command)
        {
            string parameters = string.Join(" ", new[] { command.GenericSignature, command.ParameterSignature }.Where(value => !string.IsNullOrWhiteSpace(value)));
            var policy = DiagnosticsCommandGate.Policy(command);
            string details = "Parameters: " + (string.IsNullOrEmpty(parameters) ? "(none)" : parameters) + " [" + policy.Audience + (policy.Cheat ? ", Cheat" : "") + "]";
            return string.IsNullOrWhiteSpace(command.CommandDescription) ? details : details + " — " + command.CommandDescription;
        }
        /// <summary>Selects the approved log and command audience for the current console.</summary>
        /// <param name="tab">The requested Player or Developer tab.</param>
        /// <returns>Confirmation of the selected tab.</returns>
        [Command("GeurtsGameForge.Diagnostics.SelectTab", "Select PLAYER or DEVELOPER freely. This grants no testing override."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string SelectTab(FORGE_AUDIENCE tab) { Service.SelectTab(tab); return "Selected " + tab + "."; }
        /// <summary>Updates one registered topic's filter selection for the active audience.</summary>
        /// <param name="topic">The registered topic name.</param>
        /// <param name="enabled">Whether to include the topic.</param>
        /// <returns>Confirmation of the saved topic selection.</returns>
        [Command("GeurtsGameForge.Diagnostics.Listen", "Select/unselect one registered topic in the current tab; includes earlier session history. Multiple topics match ANY."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Listen(string topic, bool enabled = true)
        {
            var entry = Service.Preferences.TopicColours.Find(x => string.Equals(x.Name, topic, StringComparison.OrdinalIgnoreCase));
            if (entry == null) throw new ArgumentException("Unknown topic. Systems must register topics before logging.");
            Service.Preferences.Filter.Topics.RemoveAll(x => string.Equals(x, entry.Name, StringComparison.OrdinalIgnoreCase));
            if (enabled) Service.Preferences.Filter.Topics.Add(entry.Name); Service.Save(); return entry.Name + (enabled ? " selected." : " unselected.");
        }
        /// <summary>Updates one severity override on the active audience filter.</summary>
        /// <param name="severity">The severity to change.</param>
        /// <param name="enabled">Whether to always include the severity.</param>
        /// <returns>Confirmation of the saved override.</returns>
        [Command("GeurtsGameForge.Diagnostics.AlwaysShow", "Changes INFO, WARNING or ERROR override for the current tab. Audience classification is always respected."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string AlwaysShow(FORGE_SEVERITY severity, bool enabled)
        {
            var filter = Service.Preferences.Filter;
            if (severity == FORGE_SEVERITY.INFO) filter.Info = enabled; else if (severity == FORGE_SEVERITY.WARNING) filter.Warning = enabled; else filter.Error = enabled;
            Service.Save(); return severity + " override " + enabled;
        }
        /// <summary>Toggles display pause while capture continues.</summary>
        /// <param name="paused">Whether live log display should pause.</param>
        /// <returns>Confirmation of the display state.</returns>
        [Command("GeurtsGameForge.Diagnostics.DisplayPause", "Pauses/resumes live log display only; capture and command results continue."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string DisplayPause(bool paused) { Service.PauseDisplay(paused); return paused ? "Log display paused. Recording continues." : "Log display resumed."; }
        /// <summary>Sets the number of original records loaded in a history page.</summary>
        /// <param name="count">The requested bound, or minus one for unlimited.</param>
        /// <returns>The service's limit and performance guidance.</returns>
        [Command("GeurtsGameForge.Diagnostics.HistoryLimit", "Sets loaded record count, default 1000. -1 is unlimited and can reduce performance. Retention never changes."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string HistoryLimit(int count) => Service.SetHistoryLimit(count);
        /// <summary>Toggles repeat grouping for history presentation and saves the preference.</summary>
        /// <param name="enabled">Whether to group adjacent identical records.</param>
        /// <returns>Confirmation of the grouping state.</returns>
        [Command("GeurtsGameForge.Diagnostics.GroupRepeats", "Groups consecutive identical records without deleting any original occurrence."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string GroupRepeats(bool enabled) { Service.Preferences.GroupConsecutiveRepeats = enabled; Service.Save(); return "Consecutive grouping " + enabled; }
        /// <summary>Saves a custom or assigned-default color for one registered topic.</summary>
        /// <param name="topic">The registered topic name.</param>
        /// <param name="colour">The hexadecimal color or reset instruction.</param>
        /// <returns>Confirmation of the saved topic color.</returns>
        [Command("GeurtsGameForge.Diagnostics.TopicColour", "Sets a registered topic colour using #RRGGBB or resets with the word reset."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string TopicColour(string topic, string colour)
        {
            var entry = Service.Preferences.TopicColours.Find(x => string.Equals(x.Name, topic, StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException("Unknown topic.");
            if (colour.Equals("reset", StringComparison.OrdinalIgnoreCase)) entry.Colour = entry.Assigned;
            else { if (!ColorUtility.TryParseHtmlString(colour, out var parsed)) throw new ArgumentException("Use #RRGGBB or reset."); entry.Colour = parsed; }
            Service.Save(); return "Topic colour saved.";
        }
        /// <summary>Requests ordinary health checks for the selected owner or all owners.</summary>
        /// <param name="owner">The optional system identity to inspect.</param>
        /// <returns>Confirmation that checks were requested.</returns>
        [Command("GeurtsGameForge.Diagnostics.Health", "Runs requested health checks. Optional owner is a brick/system identity; does not run deep gameplay tests."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        private static string Health(string owner = "") { DiagnosticsRuntime.StartChecks(string.IsNullOrEmpty(owner) ? null : owner, false); return "Health checks requested. Open Health for live results."; }
        /// <summary>Requests the opt-in deep health path, which applies its own gameplay authority checks.</summary>
        /// <param name="owner">The optional system identity to inspect.</param>
        /// <returns>Confirmation that deep checks were requested.</returns>
        [Command("GeurtsGameForge.Diagnostics.DeepHealth", "Explicitly requests deep system tests; each gameplay-changing check separately requires enabled cheats and authority."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        private static string DeepHealth(string owner = "") { DiagnosticsRuntime.StartChecks(string.IsNullOrEmpty(owner) ? null : owner, true); return "Deep health checks requested."; }
        /// <summary>Reads inspection values visible to the active audience through their guarded callbacks.</summary>
        /// <returns>The current label and value lines.</returns>
        [Command("GeurtsGameForge.Diagnostics.Inspect", "Reads registered values allowed in the current tab without changing them."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Inspect() => string.Join("\n", ForgeDiagnostics.Values.Where(x => x.Audience == FORGE_AUDIENCE.PLAYER || Service.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER).Select(x => x.Label + ": " + ReadValue(x)));
        /// <summary>Reads safely so one failing game-owned inspector never breaks the diagnostics UI.</summary>
        /// <param name="value">The ForgeInspection value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string ReadValue(ForgeInspection value) { try { return value.Read() ?? "(null)"; } catch (Exception error) { return "Unavailable: " + error.Message; } }
        /// <summary>Requests cheat permission through the current gameplay session policy.</summary>
        /// <returns>Confirmation of the resulting session flag.</returns>
        [Command("GeurtsGameForge.Diagnostics.EnableCheats", "Enables cheats until the current explicit gameplay session ends, subject to game and host policy."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string EnableCheats() { Service.Session.EnableCheats(); return "Cheats enabled for this gameplay session. Saved games retain this flag."; }
        /// <summary>Changes the eligible development testing override through the session owner.</summary>
        /// <param name="enabled">Whether to request the override.</param>
        /// <returns>The session's resulting override state.</returns>
        [Command("GeurtsGameForge.Diagnostics.TestingOverride", "Editor/GGF_INTERNAL_TESTS only. This never bypasses multiplayer host/server authority."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        private static string TestingOverride(bool enabled) { Service.Session.SetTestingOverride(enabled); return "TESTING OVERRIDE " + (enabled ? "ACTIVE" : "OFF"); }
        /// <summary>Routes an authorized gameplay pause or resume to the runtime owner.</summary>
        /// <param name="paused">Whether to pause gameplay.</param>
        /// <returns>Confirmation of the gameplay state.</returns>
        [Command("GeurtsGameForge.Diagnostics.PauseGameplay", "Sets gameplay time scale to zero or restores it; requires session cheat permission. Console and recording continue."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER, Cheat = true), Preserve]
        private static string PauseGameplay(bool paused) { DiagnosticsRuntime.PauseGameplay(paused); return "Gameplay " + (paused ? "paused" : "resumed"); }
        /// <summary>Emits the configured test message through the shared Diagnostics capture route.</summary>
        /// <returns>Confirmation that the test emission was requested.</returns>
        [Command("GeurtsGameForge.Diagnostics.TestLog", "Emits the retained test message through the shared project logging facade."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        private static string TestLog() { ForgeLog.Info(Service.Preferences.TestMessage, FORGE_AUDIENCE.DEVELOPER, null, "Diagnostics"); return "Test log emitted."; }
        /// <summary>Changes one runtime metrics display preference and leaves the other metric choices intact.</summary>
        /// <param name="metric">The supported metric name.</param>
        /// <param name="enabled">Whether to display the selected metric.</param>
        /// <returns>Confirmation of the saved metric choice.</returns>
        [Command("GeurtsGameForge.Diagnostics.Overlay", "Toggles FramesPerSecond, ProcessMemory, SystemMemory, GpuUtilization, GraphicsMemory or Ping independently."), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        private static string Overlay(string metric, bool enabled)
        {
            var p = Service.Preferences;
            switch (metric.ToLowerInvariant())
            {
                case "framespersecond": p.FramesPerSecond = enabled; break;
                case "processmemory": p.ProcessMemory = enabled; break;
                case "systemmemory": p.SystemMemory = enabled; break;
                case "gpuutilization": p.GpuUtilization = enabled; break;
                case "graphicsmemory": p.GraphicsMemory = enabled; break;
                case "ping": p.Ping = enabled; break;
                default: throw new ArgumentException("Use FramesPerSecond, ProcessMemory, SystemMemory, GpuUtilization, GraphicsMemory or Ping.");
            }
            Service.Save(); return metric + " overlay " + enabled;
        }
    }
}
