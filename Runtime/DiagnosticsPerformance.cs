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
        /// <param name="p">The active overlay preferences selecting which metrics to display.</param>
        /// <returns>The formatted metric text, or an empty string when no metrics are enabled.</returns>
        public string Format(DiagnosticsPreferences p)
        {
            if (!(p.FramesPerSecond || p.ProcessMemory || p.SystemMemory || p.GpuUtilization || p.GraphicsMemory || p.Ping)) return string.Empty;

            var s = Snapshot;
            var text = new StringBuilder();
            bool stale = s.Utc != default && (DateTime.UtcNow - s.Utc).TotalSeconds > 4;
            if (p.FramesPerSecond) text.Append("FPS  ").AppendLine(_fps.ToString("0.0"));
            if (p.ProcessMemory)
            {
                text.Append("Game RAM (working set)  ");
                if (s.ProcessAvailable) AppendMebibytes(text, s.ProcessBytes).AppendLine();
                else text.AppendLine("Unavailable");
            }
            if (p.SystemMemory)
            {
                text.Append("PC RAM  ");
                if (s.SystemAvailable)
                {
                    AppendMebibytes(text, s.SystemUsedBytes).Append(" / ");
                    AppendMebibytes(text, s.SystemTotalBytes).AppendLine();
                }
                else text.AppendLine("Unavailable");
            }
            if (p.GpuUtilization)
            {
                text.Append("GPU (PC busiest engine)  ");
                if (s.GpuAvailable) text.Append(s.GpuPercent.ToString("0.0")).AppendLine("%");
                else text.AppendLine(s.Error);
            }
            if (p.GraphicsMemory)
            {
                text.Append("Graphics memory (PC)  ");
                if (s.GraphicsMemoryAvailable)
                {
                    AppendMebibytes(text, s.DedicatedBytes).Append(" dedicated / ");
                    AppendMebibytes(text, s.SharedBytes).AppendLine(" shared");
                }
                else text.AppendLine(s.Error);
            }
            if (p.Ping)
            {
                try
                {
                    var network = ForgeDiagnostics.Network;
                    int milliseconds = network == null || !network.IsConnected ? 0 : Math.Max(0, network.PingMilliseconds);
                    text.Append("Ping  ").Append(milliseconds).AppendLine(" ms");
                }
                catch (Exception error) { text.Append("Ping unavailable: ").AppendLine(error.Message); }
            }
            if (stale && text.Length > 0) text.AppendLine("Windows metrics are stale.");
            // Trim the buffer before producing the one final string for the overlay.
            while (text.Length > 0 && char.IsWhiteSpace(text[text.Length - 1])) text.Length--;
            return text.ToString();
        }
        /// <summary>Appends a byte count as mebibytes with one decimal place.</summary>
        /// <param name="text">The buffer receiving the formatted size.</param>
        /// <param name="bytes">The byte count to format.</param>
        /// <returns>The same buffer for appending subsequent text.</returns>
        private static StringBuilder AppendMebibytes(StringBuilder text, ulong bytes) => text.Append((bytes / 1048576d).ToString("0.0")).Append(" MiB");
        /// <summary>Samples process memory and Windows performance counters until the worker is stopped.</summary>
        private void SampleLoop()
        {
            IntPtr query = IntPtr.Zero, engines = IntPtr.Zero, dedicated = IntPtr.Zero, shared = IntPtr.Zero;
            uint setup = 1, gpuStatus = 1, memoryStatus = 1;
            string gpuError = "Unavailable — Windows GPU counters/driver";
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
                                var groups = new Dictionary<string, double>();
                                foreach (var item in ReadCounter(engines, 0x200))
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
                                var dedicatedValues = ReadCounter(dedicated, 0x400); var sharedValues = ReadCounter(shared, 0x400);
                                foreach (var item in dedicatedValues) s.DedicatedBytes += (ulong)Math.Max(0, item.Value.Large);
                                foreach (var item in sharedValues) s.SharedBytes += (ulong)Math.Max(0, item.Value.Large);
                                s.GraphicsMemoryAvailable = dedicatedValues.Count > 0 && sharedValues.Count > 0;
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
        /// <summary>Reads the formatted instances of a Windows performance counter and retries when the buffer size changes.</summary>
        /// <param name="counter">The open performance counter.</param>
        /// <param name="format">The requested PDH value format.</param>
        /// <returns>The copied counter instances, or an empty list when unavailable.</returns>
        private static List<CounterValue> ReadCounter(IntPtr counter, uint format)
        {
            const uint MoreData = 0x800007D2;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                uint size = 0, count;
                uint status = PdhGetFormattedCounterArrayW(counter, format, ref size, out count, IntPtr.Zero);
                if (status != MoreData || size == 0) return new List<CounterValue>();
                IntPtr buffer = Marshal.AllocHGlobal((int)size);
                try
                {
                    status = PdhGetFormattedCounterArrayW(counter, format, ref size, out count, buffer);
                    if (status == MoreData) continue;
                    var values = new List<CounterValue>();
                    if (status != 0) return values;
                    for (int i = 0; i < count; i++)
                    {
                        var item = Marshal.PtrToStructure<PdhItem>(IntPtr.Add(buffer, i * Marshal.SizeOf<PdhItem>()));
                        // Names reside inside the temporary buffer; copy before releasing it.
                        if (item.Value.Status <= 1) values.Add(new CounterValue { NameText = Marshal.PtrToStringUni(item.Name), Value = item.Value });
                    }
                    return values;
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            return new List<CounterValue>();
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
