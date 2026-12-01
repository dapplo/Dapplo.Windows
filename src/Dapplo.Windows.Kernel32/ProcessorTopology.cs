// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using Dapplo.Windows.Kernel32.Enums;

namespace Dapplo.Windows.Kernel32;

/// <summary>
///     The physical cores of the processor(s), parsed from the records of <see cref="Kernel32Api.GetLogicalProcessorInformationEx"/>.
///     Use <see cref="ProcessorCores"/> for the topology of this computer.
/// </summary>
public sealed class ProcessorTopology
{
    // SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX: LOGICAL_PROCESSOR_RELATIONSHIP Relationship (4), DWORD Size (4), then the union
    private const int RecordHeaderSize = 8;
    // PROCESSOR_RELATIONSHIP: BYTE Flags, BYTE EfficiencyClass, BYTE Reserved[20], WORD GroupCount, GROUP_AFFINITY GroupMask[ANYSIZE_ARRAY]
    private const int FlagsOffset = RecordHeaderSize;
    private const int EfficiencyClassOffset = RecordHeaderSize + 1;
    private const int GroupCountOffset = RecordHeaderSize + 22;
    // GroupMask starts at offset 24 of the PROCESSOR_RELATIONSHIP, which is aligned for the KAFFINITY of both 32 and 64 bit
    private const int GroupMaskOffset = RecordHeaderSize + 24;

    /// <summary>
    ///     A topology without cores, used when the information can't be retrieved
    /// </summary>
    public static ProcessorTopology Empty { get; } = new ProcessorTopology(Array.Empty<ProcessorCore>());

    /// <summary>
    ///     Create a topology from the given cores
    /// </summary>
    /// <param name="cores">IReadOnlyList of ProcessorCore</param>
    public ProcessorTopology(IReadOnlyList<ProcessorCore> cores)
    {
        Cores = cores ?? Array.Empty<ProcessorCore>();
        PhysicalCoreCount = Cores.Count;
        if (PhysicalCoreCount == 0)
        {
            return;
        }

        byte lowestClass = byte.MaxValue;
        byte highestClass = byte.MinValue;
        foreach (var core in Cores)
        {
            LogicalProcessorCount += core.LogicalProcessorCount;
            if (core.EfficiencyClass < lowestClass)
            {
                lowestClass = core.EfficiencyClass;
            }
            if (core.EfficiencyClass > highestClass)
            {
                highestClass = core.EfficiencyClass;
            }
        }

        IsHybrid = lowestClass != highestClass;
        HighestEfficiencyClass = highestClass;
        foreach (var core in Cores)
        {
            if (core.EfficiencyClass != highestClass)
            {
                continue;
            }
            PerformanceCoreCount++;
            PerformanceLogicalProcessorCount += core.LogicalProcessorCount;
        }
    }

    /// <summary>
    ///     One entry per physical core, empty when the information couldn't be retrieved
    /// </summary>
    public IReadOnlyList<ProcessorCore> Cores { get; }

    /// <summary>
    ///     The number of physical cores, 0 when unknown
    /// </summary>
    public int PhysicalCoreCount { get; }

    /// <summary>
    ///     The number of logical processors of all cores, 0 when unknown
    /// </summary>
    public int LogicalProcessorCount { get; }

    /// <summary>
    ///     True when the cores have more than one distinct efficiency class, e.g. performance and efficiency cores
    /// </summary>
    public bool IsHybrid { get; }

    /// <summary>
    ///     The efficiency class of the performance cores (the highest efficiency class), 0 for a non-hybrid CPU
    /// </summary>
    public byte HighestEfficiencyClass { get; }

    /// <summary>
    ///     The number of cores with the highest efficiency class: the performance cores of a hybrid CPU, all cores of a non-hybrid CPU, 0 when unknown
    /// </summary>
    public int PerformanceCoreCount { get; }

    /// <summary>
    ///     The number of logical processors of the performance cores (see <see cref="PerformanceCoreCount"/>), 0 when unknown
    /// </summary>
    public int PerformanceLogicalProcessorCount { get; }

    /// <summary>
    ///     Parse the variable-size SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX records, as returned by <see cref="Kernel32Api.GetLogicalProcessorInformationEx"/>,
    ///     in the layout of the current process (the size of the KAFFINITY masks is <see cref="IntPtr.Size"/>).
    ///     Records of other relationships than <see cref="LogicalProcessorRelationship.ProcessorCore"/> are skipped, the walk stops at a malformed record.
    /// </summary>
    /// <param name="buffer">ReadOnlySpan of byte with the records</param>
    /// <returns>ProcessorTopology, this doesn't throw</returns>
    public static ProcessorTopology FromBuffer(ReadOnlySpan<byte> buffer)
    {
        int pointerSize = IntPtr.Size;
        // GROUP_AFFINITY: KAFFINITY Mask, WORD Group, WORD Reserved[3], so 16 bytes for 64 bit and 12 for 32 bit
        int groupAffinitySize = pointerSize + 4 * sizeof(ushort);
        var cores = new List<ProcessorCore>();
        int offset = 0;
        while (buffer.Length - offset >= RecordHeaderSize)
        {
            var relationship = (LogicalProcessorRelationship)BinaryPrimitives.ReadInt32LittleEndian(buffer.Slice(offset));
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(buffer.Slice(offset + 4));
            if (size < RecordHeaderSize || size > (uint)(buffer.Length - offset))
            {
                // Malformed, stop here
                break;
            }

            var record = buffer.Slice(offset, (int)size);
            offset += (int)size;
            if (relationship != LogicalProcessorRelationship.ProcessorCore || record.Length < GroupMaskOffset)
            {
                continue;
            }

            var flags = (ProcessorRelationshipFlags)record[FlagsOffset];
            byte efficiencyClass = record[EfficiencyClassOffset];
            int groupCount = BinaryPrimitives.ReadUInt16LittleEndian(record.Slice(GroupCountOffset));
            groupCount = Math.Min(groupCount, (record.Length - GroupMaskOffset) / groupAffinitySize);

            int logicalProcessors = 0;
            ushort firstGroup = 0;
            ulong firstMask = 0;
            for (int i = 0; i < groupCount; i++)
            {
                var groupAffinity = record.Slice(GroupMaskOffset + i * groupAffinitySize, groupAffinitySize);
                ulong mask = pointerSize == 8
                    ? BinaryPrimitives.ReadUInt64LittleEndian(groupAffinity)
                    : BinaryPrimitives.ReadUInt32LittleEndian(groupAffinity);
                ushort group = BinaryPrimitives.ReadUInt16LittleEndian(groupAffinity.Slice(pointerSize));
                if (i == 0)
                {
                    firstGroup = group;
                    firstMask = mask;
                }
                logicalProcessors += CountBits(mask);
            }

            cores.Add(new ProcessorCore(efficiencyClass, logicalProcessors, firstGroup, firstMask, flags));
        }

        return cores.Count == 0 ? Empty : new ProcessorTopology(cores);
    }

    private static int CountBits(ulong value)
    {
        int count = 0;
        while (value != 0)
        {
            value &= value - 1;
            count++;
        }
        return count;
    }
}
