// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using QFSW.QC;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Diagnostics-authored bootstrap console references. Runtime behavior is acquired only by the enabled Diagnostics brick.</summary>
    [DisallowMultipleComponent]
    public sealed class DiagnosticsConsoleBridge : MonoBehaviour
    {
        [FoldoutGroup("Help"), ShowInInspector, MultiLineProperty, ReadOnly]
        private string Help => "Enable Diagnostics and use Diagnostics Console Setup to implant into saved SCN_BigBang after God's bootstrap. Assign its Quantum Console and optional gameplay InputActionAssets here. In Play, backquote opens the console; its separate input lease suspends only the previously enabled maps, then restores them on close or Diagnostics shutdown. Example: list your gameplay action asset to keep movement inactive while typing. The open console stays in front of game UI, including UI created later; closing restores temporary ordering. Keep bridge and console in the retained ordinary bootstrap. Missing or conflicting bindings appear in Diagnostics status; no automatic scene repair occurs.";
        [Tooltip("The scene-owned console in the retained SCN_BigBang. Diagnostics acquires its input and presentation connection when enabled."), Required, ForgeSection("Developer console"), BoxGroup("Developer console/Values", false), SerializeField]
        private QuantumConsole _console;
        [Tooltip("Optional gameplay action assets whose enabled maps are suspended while the console is open."), ForgeSection("Gameplay input"), BoxGroup("Gameplay input/Values", false), SerializeField]
        private InputActionAsset[] _gameplayInput = Array.Empty<InputActionAsset>();
        public QuantumConsole Console => _console;
        public InputActionAsset[] GameplayInput => (InputActionAsset[])(_gameplayInput ?? Array.Empty<InputActionAsset>()).Clone();
        public static event Action BindingsChanged;
        /// <summary>Configures the selected authored instance during explicit Diagnostics setup.</summary>
        /// <param name="console">Caller-supplied QuantumConsole input selecting the console for this operation.</param>
        /// <param name="gameplayInput">Caller-supplied InputActionAsset[] input selecting the gameplay input for this operation.</param>
        public void Configure(QuantumConsole console, InputActionAsset[] gameplayInput)
        { _console = console; _gameplayInput = (InputActionAsset[])(gameplayInput ?? Array.Empty<InputActionAsset>()).Clone(); BindingsChanged?.Invoke(); }
        /// <summary>Notifies the runtime owner that this authored console binding became active.</summary>
        private void OnEnable() => BindingsChanged?.Invoke();
        /// <summary>Notifies the runtime owner that this authored console binding became inactive.</summary>
        private void OnDisable() => BindingsChanged?.Invoke();
        /// <summary>Clears retained console-binding observers before a new Unity execution context.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetExecutionContext() { BindingsChanged = null; }
    }

    /// <summary>One service-owned input focus binding. It owns no logging interceptor, time scale or scene persistence.</summary>
    public sealed class DiagnosticsConsoleConnection : IDisposable
    {
        private readonly InputActionAsset[] _assets;
        private ForgeInputSuspensionLease _lease;
        private readonly DiagnosticsConsoleForeground _foreground;
        private bool _disposed;
        public QuantumConsole Console { get; }
        /// <summary>Binds an existing bootstrap console to gameplay action maps until Diagnostics stops.</summary>
        public DiagnosticsConsoleConnection(QuantumConsole console, InputActionAsset[] assets)
        {
            Console = console; _assets = assets ?? Array.Empty<InputActionAsset>();
            if (!console) throw new ArgumentException("An authored console is required.");
            var canvas = console.GetComponentInParent<Canvas>(true);
            if (canvas) _foreground = new DiagnosticsConsoleForeground(canvas.rootCanvas);
            console.OnActivate += PauseInput; console.OnDeactivate += ResumeInput;
            SceneManager.sceneLoaded += SceneLoaded;
            if (console.IsActive) PauseInput();
        }
        /// <summary>Updates the input pause lease for an open console after the scene load completes.</summary>
        /// <param name="scene">The scene that finished loading.</param>
        /// <param name="mode">The native scene load mode.</param>
        private void SceneLoaded(Scene scene, LoadSceneMode mode) { if (Console && Console.IsActive) PauseInput(); }
        /// <summary>Acquires a separate lease so a concurrent scene transition cannot restore input while the console is open.</summary>
        public void PauseInput()
        {
            if (_disposed) return;
            _foreground?.Open();
            if (_lease == null || _lease.IsDisposed) _lease = ForgeInputSuspension.Acquire(Maps());
            else _lease.Add(Maps());
        }
        /// <summary>Enumerates current player maps and explicitly configured gameplay maps for the lease.</summary>
        /// <returns>The maps to suspend while the console owns input.</returns>
        private IEnumerable<InputActionMap> Maps()
        {
            foreach (var player in PlayerInput.all) yield return player.currentActionMap;
            foreach (var asset in _assets) if (asset) foreach (var map in asset.actionMaps) yield return map;
        }
        /// <summary>Releases exactly the maps suspended by this binding.</summary>
        public void ResumeInput() { try { _foreground?.Dispose(); } finally { try { _lease?.Dispose(); } finally { _lease = null; } } }
        /// <summary>Closes presentation and releases all callbacks and input, including during a partial startup.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; SceneManager.sceneLoaded -= SceneLoaded;
            try { if (Console) { Console.OnActivate -= PauseInput; Console.OnDeactivate -= ResumeInput; if (Console.IsActive) Console.Deactivate(); } }
            finally { ResumeInput(); }
        }
    }

    /// <summary>Diagnostics runtime owner. Old God components remain passive records and are consumed without serialized writes.</summary>
    internal sealed class DiagnosticsConsoleOwner : IDisposable
    {
        private DiagnosticsConsoleConnection _connection;
        private InputActionAsset[] _inputs = Array.Empty<InputActionAsset>();
        private IDisposable _accessor;
        private readonly DiagnosticsService _service;
        private bool _disposed;
        /// <summary>Observes bootstrap console bindings and exposes the active console through God.</summary>
        /// <param name="service">The Diagnostics service receiving console status.</param>
        internal DiagnosticsConsoleOwner(DiagnosticsService service)
        {
            _service = service;
            _accessor = DeveloperConsoleBridge.RegisterPresentation(() => _connection?.Console);
            DeveloperConsoleBridge.BindingsChanged += Rebind; DiagnosticsConsoleBridge.BindingsChanged += Rebind;
            SceneManager.sceneLoaded += SceneLoaded; SceneManager.sceneUnloaded += SceneUnloaded;
            Rebind();
        }
        /// <summary>Refreshes ownership when a scene loads.</summary>
        /// <param name="scene">The scene that finished loading.</param>
        /// <param name="mode">The native scene load mode.</param>
        private void SceneLoaded(Scene scene, LoadSceneMode mode) => Rebind();
        /// <summary>Refreshes ownership after Unity unloads a scene.</summary>
        /// <param name="scene">The scene that finished unloading.</param>
        private void SceneUnloaded(Scene scene) => Rebind();
        /// <summary>Re-resolves the unique authored or legacy bootstrap console and replaces stale input bindings.</summary>
        private void Rebind()
        {
            if (_disposed) return;
            try
            {
                Scene scene = ForgeBootstrap.RequireOwnershipScene();
                var roots = scene.GetRootGameObjects();
                var authored = roots.SelectMany(root => root.GetComponentsInChildren<DiagnosticsConsoleBridge>(true)).Where(item => item.isActiveAndEnabled).ToArray();
                var legacy = roots.SelectMany(root => root.GetComponentsInChildren<DeveloperConsoleBridge>(true)).Where(item => item.isActiveAndEnabled).ToArray();
                if (roots.SelectMany(root => root.GetComponentsInChildren<QuantumConsole>(true)).Count() > 1) throw new InvalidOperationException("Resolve duplicate Quantum Consoles in SCN_BigBang before binding Diagnostics.");
                if (authored.Length > 1 || (authored.Length == 0 && legacy.Length > 1)) throw new InvalidOperationException("Resolve duplicate console bridges in SCN_BigBang through Diagnostics.");
                QuantumConsole console = authored.Length == 1 ? authored[0].Console : legacy.Length == 1 ? legacy[0].ConfiguredConsole : null;
                if (!console) { ReleaseBinding(); _service.SetConsoleError("No authored bootstrap console. Use Diagnostics > Console setup when you need one."); return; }
                if (console.gameObject.scene != scene) throw new InvalidOperationException("The configured console must belong to the retained bootstrap scene.");
                var inputs = authored.Length == 1 ? authored[0].GameplayInput : legacy[0].GameplayInput;
                if (_connection?.Console != console || !_inputs.SequenceEqual(inputs))
                {
                    ReleaseBinding(); _inputs = inputs;
                    _connection = new DiagnosticsConsoleConnection(console, inputs);
                }
                _service.SetConsoleError(null);
            }
            catch (Exception error) { ReleaseBinding(); _service.SetConsoleError("Console binding unavailable: " + error.Message); }
        }
        /// <summary>Releases the current console connection and reports failures through the owner.</summary>
        private void ReleaseBinding()
        {
            var previous = _connection; _connection = null; _inputs = Array.Empty<InputActionAsset>();
            try { previous?.Dispose(); }
            catch (Exception error) { _service.SetConsoleError("Console cleanup failed: " + error.Message); }
        }
        /// <summary>Unsubscribes from bootstrap and scene notifications and releases the owned connection and God accessor.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DeveloperConsoleBridge.BindingsChanged -= Rebind; DiagnosticsConsoleBridge.BindingsChanged -= Rebind;
            SceneManager.sceneLoaded -= SceneLoaded; SceneManager.sceneUnloaded -= SceneUnloaded;
            try { ReleaseBinding(); } finally { _accessor?.Dispose(); _accessor = null; }
        }
    }
}
