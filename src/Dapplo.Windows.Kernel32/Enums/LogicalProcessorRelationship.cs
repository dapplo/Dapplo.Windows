// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Dapplo.Windows.Kernel32.Enums;

/// <summary>
///     The LOGICAL_PROCESSOR_RELATIONSHIP values for <see cref="Kernel32Api.GetLogicalProcessorInformationEx"/>.
///     See <a href="https://learn.microsoft.com/en-us/windows/win32/api/winnt/ne-winnt-logical_processor_relationship">LOGICAL_PROCESSOR_RELATIONSHIP enumeration</a>
/// </summary>
public enum LogicalProcessorRelationship
{
    /// <summary>
    ///     RelationProcessorCore: the logical processors share a single processor core, the record is a PROCESSOR_RELATIONSHIP
    /// </summary>
    ProcessorCore = 0,

    /// <summary>
    ///     RelationNumaNode: the logical processors are part of the same NUMA node
    /// </summary>
    NumaNode = 1,

    /// <summary>
    ///     RelationCache: the logical processors share a cache
    /// </summary>
    Cache = 2,

    /// <summary>
    ///     RelationProcessorPackage: the logical processors share a physical package, the record is a PROCESSOR_RELATIONSHIP
    /// </summary>
    ProcessorPackage = 3,

    /// <summary>
    ///     RelationGroup: the logical processors share a processor group
    /// </summary>
    Group = 4,

    /// <summary>
    ///     RelationProcessorDie: the logical processors share a processor die, the record is a PROCESSOR_RELATIONSHIP
    /// </summary>
    ProcessorDie = 5,

    /// <summary>
    ///     RelationNumaNodeEx: like NumaNode, but with all the processor groups of the node
    /// </summary>
    NumaNodeEx = 6,

    /// <summary>
    ///     RelationProcessorModule: the logical processors share a processor module, the record is a PROCESSOR_RELATIONSHIP
    /// </summary>
    ProcessorModule = 7,

    /// <summary>
    ///     RelationAll: all relationships
    /// </summary>
    All = 0xffff
}
