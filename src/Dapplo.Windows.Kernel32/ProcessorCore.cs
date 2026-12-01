// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using Dapplo.Windows.Kernel32.Enums;

namespace Dapplo.Windows.Kernel32;

/// <summary>
///     One physical processor core, from a RelationProcessorCore record of <see cref="Kernel32Api.GetLogicalProcessorInformationEx"/>
/// </summary>
public sealed class ProcessorCore
{
    /// <summary>
    ///     Create a ProcessorCore
    /// </summary>
    /// <param name="efficiencyClass">byte, higher is more performant, 0 on all cores of a non-hybrid CPU</param>
    /// <param name="logicalProcessorCount">int, the number of logical processors of the core</param>
    /// <param name="group">ushort, the processor group of the core</param>
    /// <param name="affinityMask">ulong, the logical processors of the core in its group</param>
    /// <param name="flags">ProcessorRelationshipFlags</param>
    public ProcessorCore(byte efficiencyClass, int logicalProcessorCount, ushort group, ulong affinityMask, ProcessorRelationshipFlags flags)
    {
        EfficiencyClass = efficiencyClass;
        LogicalProcessorCount = logicalProcessorCount;
        Group = group;
        AffinityMask = affinityMask;
        Flags = flags;
    }

    /// <summary>
    ///     The efficiency class of the core: a higher value is a more performant (and less efficient) core.
    ///     On a hybrid CPU the performance cores have the highest value, on a non-hybrid CPU it is 0 for all cores.
    /// </summary>
    public byte EfficiencyClass { get; }

    /// <summary>
    ///     The number of logical processors of this core (2 for a core with SMT / Hyper-Threading), counted from the group affinity masks
    /// </summary>
    public int LogicalProcessorCount { get; }

    /// <summary>
    ///     The processor group of the core (the first group, a core is always in one group)
    /// </summary>
    public ushort Group { get; }

    /// <summary>
    ///     The affinity mask of the logical processors of this core within <see cref="Group"/>
    /// </summary>
    public ulong AffinityMask { get; }

    /// <summary>
    ///     The flags of the core, <see cref="ProcessorRelationshipFlags.Smt"/> when it has more than one logical processor
    /// </summary>
    public ProcessorRelationshipFlags Flags { get; }

    /// <summary>
    ///     True when the core has simultaneous multithreading (LTP_PC_SMT)
    /// </summary>
    public bool IsSmt => (Flags & ProcessorRelationshipFlags.Smt) != 0;

    /// <inheritdoc />
    public override string ToString() => $"Core in group {Group}, efficiency class {EfficiencyClass}, {LogicalProcessorCount} logical processor(s), mask 0x{AffinityMask:X}";
}
