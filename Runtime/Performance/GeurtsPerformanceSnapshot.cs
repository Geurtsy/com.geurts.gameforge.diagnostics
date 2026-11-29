// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
using System;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Immutable performance metrics captured at one runtime sampling point.
    /// </summary>
    [Serializable]
    public readonly struct GeurtsPerformanceSnapshot
    {
        /// <summary>
        /// Ping value used when no network metrics provider is available.
        /// </summary>
        public const int UNAVAILABLE_PING_MILLISECONDS = -1;

        /// <summary>
        /// Network rate or packet loss value used when no network metrics provider is available.
        /// </summary>
        public const float UNAVAILABLE_NETWORK_VALUE = -1f;

        /// <summary>
        /// Gets the sampled frames per second value, clamped to zero or greater.
        /// </summary>
        public float FramesPerSecond { get; }

        /// <summary>
        /// Gets the sampled managed and native runtime memory usage in bytes, clamped to zero or greater.
        /// </summary>
        public long UsedMemoryBytes { get; }

        /// <summary>
        /// Gets the sampled runtime memory usage in megabytes.
        /// </summary>
        public float UsedMemoryMegabytes => UsedMemoryBytes / 1048576f;

        /// <summary>
        /// Gets the sampled network ping in milliseconds, or <see cref="UNAVAILABLE_PING_MILLISECONDS" /> when unavailable.
        /// </summary>
        public int PingMilliseconds { get; }

        /// <summary>
        /// Gets the sampled packet loss percentage, or <see cref="UNAVAILABLE_NETWORK_VALUE" /> when unavailable.
        /// </summary>
        public float PacketLossPercent { get; }

        /// <summary>
        /// Gets the sampled upload rate in kilobytes per second, or <see cref="UNAVAILABLE_NETWORK_VALUE" /> when unavailable.
        /// </summary>
        public float UploadKilobytesPerSecond { get; }

        /// <summary>
        /// Gets the sampled download rate in kilobytes per second, or <see cref="UNAVAILABLE_NETWORK_VALUE" /> when unavailable.
        /// </summary>
        public float DownloadKilobytesPerSecond { get; }

        /// <summary>
        /// Gets whether this snapshot contains real network metrics from a registered provider.
        /// </summary>
        public bool NetworkMetricsAvailable { get; }

        /// <summary>
        /// Gets the runtime sample time in seconds, usually sourced from Time.realtimeSinceStartup.
        /// </summary>
        public float SampleTimeSeconds { get; }

        /// <summary>
        /// Creates an immutable performance snapshot with FPS, memory, and network metrics.
        /// </summary>
        /// <param name="framesPerSecond">The sampled frames per second value.</param>
        /// <param name="usedMemoryBytes">The sampled runtime memory usage in bytes.</param>
        /// <param name="pingMilliseconds">The sampled network ping in milliseconds.</param>
        /// <param name="packetLossPercent">The sampled packet loss percentage.</param>
        /// <param name="uploadKilobytesPerSecond">The sampled upload rate in kilobytes per second.</param>
        /// <param name="downloadKilobytesPerSecond">The sampled download rate in kilobytes per second.</param>
        /// <param name="networkMetricsAvailable">Whether the supplied network values came from a real network metrics provider.</param>
        /// <param name="sampleTimeSeconds">The runtime sample time in seconds.</param>
        public GeurtsPerformanceSnapshot(
            float framesPerSecond,
            long usedMemoryBytes,
            int pingMilliseconds,
            float packetLossPercent,
            float uploadKilobytesPerSecond,
            float downloadKilobytesPerSecond,
            bool networkMetricsAvailable,
            float sampleTimeSeconds)
        {
            FramesPerSecond = Math.Max(0f, framesPerSecond);
            UsedMemoryBytes = Math.Max(0L, usedMemoryBytes);
            NetworkMetricsAvailable = networkMetricsAvailable;
            SampleTimeSeconds = Math.Max(0f, sampleTimeSeconds);

            if (networkMetricsAvailable)
            {
                PingMilliseconds = Math.Max(0, pingMilliseconds);
                PacketLossPercent = Clamp(packetLossPercent, 0f, 100f);
                UploadKilobytesPerSecond = Math.Max(0f, uploadKilobytesPerSecond);
                DownloadKilobytesPerSecond = Math.Max(0f, downloadKilobytesPerSecond);
                return;
            }

            PingMilliseconds = UNAVAILABLE_PING_MILLISECONDS;
            PacketLossPercent = UNAVAILABLE_NETWORK_VALUE;
            UploadKilobytesPerSecond = UNAVAILABLE_NETWORK_VALUE;
            DownloadKilobytesPerSecond = UNAVAILABLE_NETWORK_VALUE;
        }

        /// <summary>
        /// Creates a performance snapshot where FPS and memory are available but network metrics are explicitly unavailable.
        /// </summary>
        /// <param name="framesPerSecond">The sampled frames per second value.</param>
        /// <param name="usedMemoryBytes">The sampled runtime memory usage in bytes.</param>
        /// <param name="sampleTimeSeconds">The runtime sample time in seconds.</param>
        /// <returns>A snapshot that uses unavailable sentinel values for network metrics.</returns>
        public static GeurtsPerformanceSnapshot CreateUnavailableNetworkSnapshot(
            float framesPerSecond,
            long usedMemoryBytes,
            float sampleTimeSeconds)
        {
            return new GeurtsPerformanceSnapshot(
                framesPerSecond,
                usedMemoryBytes,
                UNAVAILABLE_PING_MILLISECONDS,
                UNAVAILABLE_NETWORK_VALUE,
                UNAVAILABLE_NETWORK_VALUE,
                UNAVAILABLE_NETWORK_VALUE,
                false,
                sampleTimeSeconds);
        }

        /// <summary>
        /// Creates a readable diagnostics summary for console output, exports, and simple overlay debugging.
        /// </summary>
        /// <returns>A readable one-line summary of the performance snapshot.</returns>
        public override string ToString()
        {
            string networkText = NetworkMetricsAvailable
                ? $"Ping {PingMilliseconds} ms, Loss {PacketLossPercent:0.##}%, Up {UploadKilobytesPerSecond:0.##} KB/s, Down {DownloadKilobytesPerSecond:0.##} KB/s"
                : "Network Unavailable";

            return $"FPS {FramesPerSecond:0.##}, Memory {UsedMemoryMegabytes:0.##} MB, {networkText}";
        }

        /// <summary>Restricts a performance value to its inclusive bounds.</summary>
        /// <param name="value">The value to constrain.</param>
        /// <param name="minimum">The lower bound.</param>
        /// <param name="maximum">The upper bound.</param>
        /// <returns>The value constrained to those bounds.</returns>
        private static float Clamp(float value, float minimum, float maximum)
        {
            if (value < minimum)
            {
                return minimum;
            }

            return value > maximum ? maximum : value;
        }
    }
}
