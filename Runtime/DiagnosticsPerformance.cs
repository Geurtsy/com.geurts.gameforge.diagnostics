// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>A detached set of sampled performance metrics with availability tracked independently from displayed values.</summary>
    public sealed class DiagnosticsPerformanceSnapshot
    {
        public double GpuPercent;
        public ulong ProcessBytes, SystemUsedBytes, SystemTotalBytes, DedicatedBytes, SharedBytes;
        public bool ProcessAvailable, SystemAvailable, GpuAvailable, GraphicsMemoryAvailable;
        public bool RamAvailable => ProcessAvailable && SystemAvailable;
        public string Error = "Sampling…";
        public DateTime Utc;
    }
    /// <summary>Windows PDH and native RAM sampling. GPU counters describe PC-wide busiest engine and dedicated/shared adapter usage.</summary>
    public sealed class DiagnosticsPerformance : IDisposable
    {
        private readonly ManualResetEvent _stop = new ManualResetEvent(false);
        private Thread _worker;
        private DiagnosticsPerformanceSnapshot _snapshot = new DiagnosticsPerformanceSnapshot();
        private float _elapsed, _frames, _fps;
        private bool _disposed;
        public DiagnosticsPerformanceSnapshot Snapshot => Volatile.Read(ref _snapshot);
        /// <summary>Starts one cancellable native sampler. No Unity API is called from its thread.</summary>
        public void Start()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DiagnosticsPerformance));
            if (_worker != null) return;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            _worker = new Thread(SampleLoop) { IsBackground = true, Name = "Geurts Diagnostics Windows metrics" }; _worker.Start();
#else
            _snapshot = new DiagnosticsPerformanceSnapshot { Error = "Windows PC metrics are unavailable on this platform." };
#endif
        }
        /// <summary>Measures frames per real elapsed second on the main thread.</summary>
        /// <param name="unscaledDeltaTime">Caller-supplied float input selecting the unscaled delta time for this operation.</param>
        public void Tick(float unscaledDeltaTime) { _frames++; _elapsed += unscaledDeltaTime; if (_elapsed >= .5f) { _fps = _frames / _elapsed; _frames = 0; _elapsed = 0; } }
        /// <summary>Formats only individually selected metrics, with truthful unavailable/stale labels.</summary>
        /// <param name="p">Caller-supplied DiagnosticsPreferences input selecting the p for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string Format(DiagnosticsPreferences p)
        {
            bool windowsMetrics = p.ProcessMemory || p.SystemMemory || p.GpuUtilization || p.GraphicsMemory;
            if (!windowsMetrics && !p.FramesPerSecond && !p.Ping) return string.Empty;

            var s = Snapshot;
            var text = new StringBuilder();
            if (p.FramesPerSecond) text.AppendLine("FPS  " + _fps.ToString("0.0"));
            if (p.ProcessMemory) text.AppendLine("Game RAM (working set)  " + (s.ProcessAvailable ? MiB(s.ProcessBytes) : "Unavailable"));
            if (p.SystemMemory) text.AppendLine("PC RAM  " + (s.SystemAvailable ? MiB(s.SystemUsedBytes) + " / " + MiB(s.SystemTotalBytes) : "Unavailable"));
            if (p.GpuUtilization) text.AppendLine("GPU (PC busiest engine)  " + (s.GpuAvailable ? s.GpuPercent.ToString("0.0") + "%" : s.Error));
            if (p.GraphicsMemory) text.AppendLine("Graphics memory (PC)  " + (s.GraphicsMemoryAvailable ? MiB(s.DedicatedBytes) + " dedicated / " + MiB(s.SharedBytes) + " shared" : s.Error));
            if (p.Ping)
            {
                try { var network = ForgeDiagnostics.Network; text.AppendLine("Ping  " + (network == null || !network.IsConnected ? "0 ms" : Math.Max(0, network.PingMilliseconds) + " ms")); }
                catch (Exception error) { text.AppendLine("Ping unavailable: " + error.Message); }
            }
            if (windowsMetrics && s.Utc != default && (DateTime.UtcNow - s.Utc).TotalSeconds > 4)
                text.AppendLine("Windows metrics are stale.");
            return text.ToString().TrimEnd();
        }
        /// <summary>Formats a byte count as mebibytes with one decimal place.</summary>
        /// <param name="bytes">The byte count to format.</param>
        /// <returns>The formatted size with its MiB unit.</returns>
        private static string MiB(ulong bytes) => (bytes / 1048576d).ToString("0.0") + " MiB";
        /// <summary>Samples process memory and Windows performance counters until the worker is stopped.</summary>
        private void SampleLoop()
        {
            IntPtr query = IntPtr.Zero, engines = IntPtr.Zero, dedicated = IntPtr.Zero, shared = IntPtr.Zero;
            uint setup = 1, gpuStatus = 1, memoryStatus = 1;
            string gpuError = "Unavailable — Windows GPU counters/driver";
            using var counters = new CounterReader();
            var groups = new Dictionary<string, double>(StringComparer.Ordinal);
            try
            {
                try
                {
                    setup = PdhOpenQueryW(null, UIntPtr.Zero, out query);
                    gpuStatus = setup == 0 ? PdhAddEnglishCounterW(query, @"\GPU Engine(*)\Utilization Percentage", UIntPtr.Zero, out engines) : setup;
                    memoryStatus = setup == 0 ? PdhAddEnglishCounterW(query, @"\GPU Adapter Memory(*)\Dedicated Usage", UIntPtr.Zero, out dedicated) : setup;
                    if (memoryStatus == 0) memoryStatus = PdhAddEnglishCounterW(query, @"\GPU Adapter Memory(*)\Shared Usage", UIntPtr.Zero, out shared);
                    if (setup == 0) PdhCollectQueryData(query);
                    gpuError += " (query 0x" + setup.ToString("X") + ", GPU 0x" + gpuStatus.ToString("X") + ", memory 0x" + memoryStatus.ToString("X") + ")";
                }
                catch (Exception error) { setup = 1; gpuError = "GPU unavailable: " + error.Message; }
                while (!_stop.WaitOne(1000))
                {
                    var s = new DiagnosticsPerformanceSnapshot { Utc = DateTime.UtcNow, Error = gpuError };
                    // Independent calls: losing a graphics counter never disables healthy RAM metrics.
                    try
                    {
                        var ram = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
                        s.SystemAvailable = GlobalMemoryStatusEx(ref ram);
                        if (s.SystemAvailable) { s.SystemTotalBytes = ram.TotalPhys; s.SystemUsedBytes = ram.TotalPhys - ram.AvailPhys; }
                    }
                    catch (Exception) { s.SystemAvailable = false; }
                    try
                    {
                        var process = new ProcessMemory { Cb = (uint)Marshal.SizeOf<ProcessMemory>() };
                        s.ProcessAvailable = GetProcessMemoryInfo(GetCurrentProcess(), ref process, process.Cb);
                        if (s.ProcessAvailable) s.ProcessBytes = process.Working.ToUInt64();
                    }
                    catch (Exception) { s.ProcessAvailable = false; }
                    try
                    {
                        uint collection = setup == 0 ? PdhCollectQueryData(query) : setup;
                        if (setup == 0 && collection == 0)
                        {
                            if (gpuStatus == 0)
                            {
                                groups.Clear();
                                foreach (var item in counters.Read(engines, 0x200, includeNames: true))
                                {
                                    string engine = EngineIdentity(item.NameText);
                                    if (engine == null || double.IsNaN(item.Value.Double) || double.IsInfinity(item.Value.Double)) continue;
                                    groups.TryGetValue(engine, out double value); groups[engine] = value + Math.Max(0, item.Value.Double);
                                }
                                foreach (var value in groups.Values) s.GpuPercent = Math.Max(s.GpuPercent, Math.Min(100, value));
                                s.GpuAvailable = groups.Count > 0;
                            }
                            if (memoryStatus == 0)
                            {
                                var dedicatedValues = counters.Read(dedicated, 0x400, includeNames: false);
                                bool dedicatedAvailable = dedicatedValues.Count > 0;
                                foreach (var item in dedicatedValues) s.DedicatedBytes += (ulong)Math.Max(0, item.Value.Large);
                                var sharedValues = counters.Read(shared, 0x400, includeNames: false);
                                foreach (var item in sharedValues) s.SharedBytes += (ulong)Math.Max(0, item.Value.Large);
                                s.GraphicsMemoryAvailable = dedicatedAvailable && sharedValues.Count > 0;
                            }
                        }
                        else s.Error = gpuError + "; collect 0x" + collection.ToString("X");
                    }
                    catch (Exception error) { s.GpuAvailable = false; s.GraphicsMemoryAvailable = false; s.Error = "GPU unavailable: " + error.Message; }
                    Volatile.Write(ref _snapshot, s);
                }
            }
            finally
            {
                try { if (query != IntPtr.Zero) PdhCloseQuery(query); }
                finally { _stop.Dispose(); }
            }
        }
        /// <summary>Removes process identity while preserving physical adapter/engine identity for utilization aggregation.</summary>
        /// <param name="name">Caller-supplied string input selecting the name for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string EngineIdentity(string name)
        {
            if (name == null || !name.StartsWith("pid_", StringComparison.Ordinal)) return null;
            int luid = name.IndexOf("_luid_", StringComparison.Ordinal);
            if (luid < 0 || name.IndexOf("_phys_", StringComparison.Ordinal) < 0 || name.IndexOf("_eng_", StringComparison.Ordinal) < 0) return null;
            return name.Substring(luid + 1);
        }
        /// <summary>Owns one sampler's reusable PDH buffer and decoded counter values.</summary>
        private sealed class CounterReader : IDisposable
        {
            private static readonly int ItemSize = Marshal.SizeOf<PdhItem>();
            private readonly List<CounterValue> _values = new List<CounterValue>();
            private IntPtr _buffer;
            private uint _capacity;

            /// <summary>Reads stable copies of counter values for consumption before the next read.</summary>
            /// <param name="counter">The open performance counter.</param>
            /// <param name="format">The requested PDH data format.</param>
            /// <param name="includeNames">Whether the caller groups instances by their names.</param>
            /// <returns>The reusable values list, empty when the counter is unavailable.</returns>
            internal List<CounterValue> Read(IntPtr counter, uint format, bool includeNames)
            {
                const uint MoreData = 0x800007D2;
                _values.Clear();
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    // PDH only guarantees the required size when probed with a null buffer.
                    uint size = 0;
                    uint status = PdhGetFormattedCounterArrayW(counter, format, ref size, out _, IntPtr.Zero);
                    if (status != MoreData || size == 0 || size > int.MaxValue) break;
                    if (size > _capacity)
                    {
                        _buffer = _buffer == IntPtr.Zero ? Marshal.AllocHGlobal((int)size) : Marshal.ReAllocHGlobal(_buffer, (IntPtr)size);
                        _capacity = size;
                    }
                    size = _capacity;
                    status = PdhGetFormattedCounterArrayW(counter, format, ref size, out uint count, _buffer);
                    if (status == MoreData) continue;
                    if (status != 0 || size > _capacity || count > size / (uint)ItemSize) break;
                    for (int i = 0; i < count; i++)
                    {
                        var item = Marshal.PtrToStructure<PdhItem>(IntPtr.Add(_buffer, i * ItemSize));
                        if (item.Value.Status <= 1)
                            _values.Add(new CounterValue { NameText = includeNames ? Marshal.PtrToStringUni(item.Name) : null, Value = item.Value });
                    }
                    break;
                }
                return _values;
            }

            /// <summary>Releases the native buffer owned by this worker.</summary>
            public void Dispose()
            {
                if (_buffer == IntPtr.Zero) return;
                Marshal.FreeHGlobal(_buffer);
                _buffer = IntPtr.Zero;
                _capacity = 0;
            }
        }
        /// <summary>Stops and joins the owned worker before releasing its wait handle.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            try { _stop.Set(); } catch (ObjectDisposedException) { }
            if (_worker == null) _stop.Dispose();
            else _worker.Join(1500); // Worker owns its handle until native collection returns; never block Unity indefinitely.
            _worker = null;
        }
        private struct CounterValue { public string NameText; public PdhValue Value; }
        [StructLayout(LayoutKind.Explicit, Size = 16)] private struct PdhValue { [FieldOffset(0)] public uint Status; [FieldOffset(8)] public double Double; [FieldOffset(8)] public long Large; }
        [StructLayout(LayoutKind.Sequential)] private struct PdhItem { public IntPtr Name; public PdhValue Value; }
        [StructLayout(LayoutKind.Sequential)] private struct MemoryStatus { public uint Length, Load; public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended; }
        [StructLayout(LayoutKind.Sequential)] private struct ProcessMemory { public uint Cb, PageFaults; public UIntPtr PeakWorking, Working, PeakPaged, Paged, PeakNonPaged, NonPaged, PageFile, PeakPageFile, Private; }
        /// <summary>Opens a Windows performance data query.</summary>
        /// <param name="source">The performance data source, or null for live data.</param>
        /// <param name="userData">The value associated with the query.</param>
        /// <param name="query">Receives the opened query handle.</param>
        /// <returns>The PDH status code.</returns>
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern uint PdhOpenQueryW(string source, UIntPtr userData, out IntPtr query);
        /// <summary>Adds an English-named counter to a Windows performance data query.</summary>
        /// <param name="query">The open query handle.</param>
        /// <param name="path">The English counter path.</param>
        /// <param name="userData">The value associated with the counter.</param>
        /// <param name="counter">Receives the counter handle.</param>
        /// <returns>The PDH status code.</returns>
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern uint PdhAddEnglishCounterW(IntPtr query, string path, UIntPtr userData, out IntPtr counter);
        /// <summary>Collects the current data for each counter in a Windows performance query.</summary>
        /// <param name="query">The open query handle.</param>
        /// <returns>The PDH status code.</returns>
        [DllImport("pdh.dll", ExactSpelling = true)] private static extern uint PdhCollectQueryData(IntPtr query);
        /// <summary>Retrieves formatted instances of a Windows performance counter or reports the required buffer size.</summary>
        /// <param name="counter">The open counter handle.</param>
        /// <param name="format">The requested PDH value format.</param>
        /// <param name="size">The buffer capacity in bytes, updated with the required size.</param>
        /// <param name="count">Receives the number of counter instances.</param>
        /// <param name="buffer">The output buffer, or a null pointer to query the size.</param>
        /// <returns>The PDH status code.</returns>
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint size, out uint count, IntPtr buffer);
        /// <summary>Closes a Windows performance data query and its counters.</summary>
        /// <param name="query">The handle to close.</param>
        /// <returns>The PDH status code.</returns>
        [DllImport("pdh.dll", ExactSpelling = true)] private static extern uint PdhCloseQuery(IntPtr query);
        /// <summary>Gets the Windows pseudo-handle for the current process.</summary>
        /// <returns>The current process pseudo-handle.</returns>
        [DllImport("kernel32.dll", ExactSpelling = true)] private static extern IntPtr GetCurrentProcess();
        /// <summary>Reads Windows system memory availability and capacity.</summary>
        /// <param name="status">The initialized native memory status structure to populate.</param>
        /// <returns>Whether Windows returned memory status.</returns>
        [DllImport("kernel32.dll", ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
        /// <summary>Reads memory usage counters for the selected Windows process.</summary>
        /// <param name="process">The process handle.</param>
        /// <param name="counters">The native memory counter structure to populate.</param>
        /// <param name="size">The structure size in bytes.</param>
        /// <returns>Whether Windows returned the counters.</returns>
        [DllImport("psapi.dll", ExactSpelling = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetProcessMemoryInfo(IntPtr process, ref ProcessMemory counters, uint size);
    }
}
