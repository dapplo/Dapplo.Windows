// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;

namespace Dapplo.Windows.Kernel32.Enums;

/// <summary>
///     The Flags of a PROCESSOR_RELATIONSHIP record.
///     See <a href="https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-processor_relationship">PROCESSOR_RELATIONSHIP structure</a>
/// </summary>
[Flags]
public enum ProcessorRelationshipFlags : byte
{
    /// <summary>
    ///     No flags
    /// </summary>
    None = 0,

    /// <summary>
    ///     LTP_PC_SMT: the core has more than one logical processor (simultaneous multithreading, Hyper-Threading)
    /// </summary>
    Smt = 1
}
