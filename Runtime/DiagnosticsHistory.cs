// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Append-only temporary session history. Sparse indexing keeps record bodies off the managed heap.</summary>
    public sealed class DiagnosticsHistory : IDisposable
    {
        private const int BlockSize = 256;
        private const int CheckpointSpan = 32;
        private readonly FileStream _stream;
        private readonly BinaryWriter _writer;
        private readonly BinaryReader _reader;
        private readonly List<Block> _blocks = new List<Block>();
        /// <summary>Stores sparse file offsets and per-audience summaries for a history block.</summary>
        private sealed class Block
        {
            public readonly long[] Checkpoints = new long[BlockSize / CheckpointSpan];
            public readonly Summary Player = new Summary(), Developer = new Summary();
        }
        /// <summary>Records which topics, severities and command responses occur in one audience's block.</summary>
        private sealed class Summary
        {
            public int Severities;
            public bool Response;
            public readonly HashSet<string> Topics = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            /// <summary>Checks whether the block can contain a row that passes the selected filter.</summary>
            /// <param name="filter">The severity and topic filter for the requested audience.</param>
            /// <returns>Whether the block needs a record-level scan.</returns>
            public bool Matches(DiagnosticsFilter filter)
            {
                if (Response || (filter.Info && (Severities & 1) != 0) || (filter.Warning && (Severities & 2) != 0) || (filter.Error && (Severities & 4) != 0)) return true;
                foreach (string topic in filter.Topics) if (Topics.Contains(topic)) return true;
                return false;
            }
        }
        private bool _disposed;
        private bool _appendCursorValid = true;
        private long _appendOffset;
        public string Path { get; }
        public long Count { get; private set; }
        public long Bytes => _stream.Length;
        /// <summary>Creates a new uniquely named history file; never reuses another launch's log.</summary>
        public DiagnosticsHistory(string directory)
        {
            Directory.CreateDirectory(directory);
            Path = System.IO.Path.Combine(directory, "GeurtsDiagnostics-" + Guid.NewGuid().ToString("N") + ".session");
            _stream = new FileStream(Path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read, 65536, FileOptions.DeleteOnClose);
            _writer = new BinaryWriter(_stream, Encoding.UTF8, true); _reader = new BinaryReader(_stream, Encoding.UTF8, true);
        }
        /// <summary>Retains every original occurrence, including repetitions hidden by presentation grouping.</summary>
        /// <param name="record">Caller-supplied DiagnosticsRecord input selecting the record for this operation.</param>
        public void Append(DiagnosticsRecord record)
        {
            record.Sequence = Count + 1;
            string serialized = JsonUtility.ToJson(record);
            // Pages share this stream. Resume at the last successful write only when a read or failure moved its cursor.
            if (!_appendCursorValid) _stream.Position = _appendOffset;
            _appendCursorValid = false;
            _writer.Write(serialized);
            long nextOffset = _stream.Position;
            int blockOffset = (int)(Count % BlockSize);
            if (blockOffset == 0) _blocks.Add(new Block());
            var block = _blocks[_blocks.Count - 1];
            if (blockOffset % CheckpointSpan == 0) block.Checkpoints[blockOffset / CheckpointSpan] = _appendOffset;
            var summary = record.Audience == FORGE_AUDIENCE.PLAYER ? block.Player : block.Developer;
            summary.Severities |= 1 << (int)record.Severity; summary.Response |= record.Response;
            foreach (string topic in record.Topics) summary.Topics.Add(topic);
            Count++;
            _appendOffset = nextOffset;
            _appendCursorValid = true;
        }

        /// <summary>Flushes the bounded file buffer before reading or completing a capture batch.</summary>
        internal void Flush()
        {
            try { _writer.Flush(); }
            catch { _appendCursorValid = false; throw; }
        }
        /// <summary>Reads a bounded page of matching records before an exclusive sequence, scanning disk blocks newest first.</summary>
        /// <param name="filter">Caller-supplied DiagnosticsFilter input selecting the filter for this operation.</param>
        /// <param name="tab">Caller-supplied Geurts.GameForge.God.FORGE_AUDIENCE input selecting the tab for this operation.</param>
        /// <param name="limit">Caller-supplied int input selecting the limit for this operation.</param>
        /// <param name="before">Caller-supplied long input selecting the before for this operation.</param>
        /// <param name="pausedAt">Caller-supplied long input selecting the paused at for this operation.</param>
        /// <param name="group">Caller-supplied bool input selecting the group for this operation.</param>
        /// <returns>The List&lt;DiagnosticsRow&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public List<DiagnosticsRow> Read(DiagnosticsFilter filter, Geurts.GameForge.God.FORGE_AUDIENCE tab, int limit, long before = long.MaxValue, long pausedAt = long.MaxValue, bool group = false)
        {
            Flush();
            long end = before > 1 ? Math.Min(Count, before - 1) : 0;
            var rows = new List<DiagnosticsRow>();
            List<DiagnosticsRecord> section = null;
            DiagnosticsRow currentRow = null;
            int loaded = 0;
            bool playerOnly = tab == FORGE_AUDIENCE.PLAYER;
            for (int block = (int)((end - 1) / BlockSize); end > 0 && block >= 0; block--)
            {
                var index = _blocks[block];
                long blockStart = (long)block * BlockSize;
                long blockEnd = Math.Min(end, blockStart + BlockSize);
                // Only audience-eligible responses can make records after the pause visible.
                if (blockEnd > pausedAt && !index.Player.Response && (playerOnly || !index.Developer.Response))
                    blockEnd = pausedAt;
                if (blockEnd <= blockStart || (!index.Player.Matches(filter) && (playerOnly || !index.Developer.Matches(filter)))) continue;

                while (blockEnd > blockStart)
                {
                    // Read enough candidates for the remaining page from the nearest earlier checkpoint.
                    // If filters leave the page short, continue with the preceding slice in the same block.
                    long sliceStart = blockStart;
                    if (limit > 0 && blockEnd - blockStart > limit - loaded)
                    {
                        long firstCandidate = blockEnd - (limit - loaded);
                        sliceStart = firstCandidate - firstCandidate % CheckpointSpan;
                    }

                    _appendCursorValid = false;
                    _stream.Position = index.Checkpoints[(int)((sliceStart - blockStart) / CheckpointSpan)];
                    section ??= new List<DiagnosticsRecord>(BlockSize);
                    section.Clear();
                    for (long i = sliceStart; i < blockEnd; i++)
                    {
                        var record = JsonUtility.FromJson<DiagnosticsRecord>(_reader.ReadString());
                        if (record.Sequence < before && (record.Sequence <= pausedAt || record.Response) && filter.Allows(record, tab)) section.Add(record);
                    }
                    for (int i = section.Count - 1; i >= 0; i--)
                    {
                        var record = section[i];
                        // Descending matches are adjacent only when there was no filtered record between them.
                        if (group && currentRow != null && currentRow.Record.Sequence - 1 == record.Sequence && Same(currentRow.Record, record))
                        {
                            currentRow.Record = record;
                            currentRow.Count++;
                        }
                        else
                        {
                            currentRow = new DiagnosticsRow { Record = record };
                            rows.Add(currentRow);
                        }
                        if (limit > 0 && ++loaded == limit) break;
                    }
                    if (limit > 0 && loaded == limit) break;
                    blockEnd = sliceStart;
                }
                if (limit > 0 && loaded == limit) break;
            }
            rows.Reverse();
            return rows;
        }
        /// <summary>Compares original record content for consecutive grouping within a page.</summary>
        /// <param name="a">The first captured record.</param>
        /// <param name="b">The next sequence's record.</param>
        /// <returns>Whether the records share the grouping fields.</returns>
        private static bool Same(DiagnosticsRecord a, DiagnosticsRecord b)
            => a.Message == b.Message && a.Details == b.Details && a.ContextName == b.ContextName && a.Severity == b.Severity
                && a.Audience == b.Audience && a.Response == b.Response && a.Topics.AsSpan().SequenceEqual(b.Topics.AsSpan());
        /// <summary>Closes and removes this exact temporary session file at application exit.</summary>
        public void Dispose() { if (_disposed) return; _disposed = true; _writer.Dispose(); _reader.Dispose(); _stream.Dispose(); }
    }
}
