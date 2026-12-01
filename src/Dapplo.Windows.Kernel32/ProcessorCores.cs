// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Dapplo.Windows.Kernel32.Enums;

namespace Dapplo.Windows.Kernel32;

/// <summary>
///     The physical cores of this computer, e.g. to use only the performance cores of a hybrid CPU (Intel 12th generation and later) for a compute-heavy workload.
///     The topology is read once (it doesn't change while a process runs) and cached. Nothing here throws:
///     when the information can't be retrieved the list is empty and the counts are 0, so a caller can fall back to its default.
/// </summary>
/// <example>
///     if (ProcessorCores.IsHybrid) sessionOptions.IntraOpNumThreads = ProcessorCores.PerformanceCoreCount;
/// </example>
public static class ProcessorCores
{
    private const int ErrorInsufficientBuffer = 122;
    private static readonly Lazy<ProcessorTopology> LazyTopology = new Lazy<ProcessorTopology>(ReadTopology);

    /// <summary>
    ///     The cached topology of this computer, <see cref="ProcessorTopology.Empty"/> when it couldn't be retrieved
    /// </summary>
    public static ProcessorTopology Topology => LazyTopology.Value;

    /// <summary>
    ///     One entry per physical core, empty when the information couldn't be retrieved
    /// </summary>
    /// <returns>IReadOnlyList of ProcessorCore</returns>
    public static IReadOnlyList<ProcessorCore> GetCores() => Topology.Cores;

    /// <summary>
    ///     The number of physical cores, 0 when unknown
    /// </summary>
    public static int PhysicalCoreCount => Topology.PhysicalCoreCount;

    /// <summary>
    ///     True when the CPU has cores of more than one efficiency class (performance and efficiency cores)
    /// </summary>
    public static bool IsHybrid => Topology.IsHybrid;

    /// <summary>
    ///     The number of performance cores (the cores with the highest efficiency class), all cores on a non-hybrid CPU, 0 when unknown
    /// </summary>
    public static int PerformanceCoreCount => Topology.PerformanceCoreCount;

    private static ProcessorTopology ReadTopology()
    {
        try
        {
            uint length = 0;
            if (Kernel32Api.GetLogicalProcessorInformationEx(LogicalProcessorRelationship.ProcessorCore, IntPtr.Zero, ref length))
            {
                // Nothing to return
                return ProcessorTopology.Empty;
            }

            // Retry a few times, in case the required size changes in between (a processor is added)
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (Marshal.GetLastWin32Error() != ErrorInsufficientBuffer || length == 0)
                {
                    return ProcessorTopology.Empty;
                }

                var buffer = new byte[length];
                var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                bool success;
                try
                {
                    success = Kernel32Api.GetLogicalProcessorInformationEx(LogicalProcessorRelationship.ProcessorCore, handle.AddrOfPinnedObject(), ref length);
                }
                finally
                {
                    handle.Free();
                }

                if (success)
                {
                    return ProcessorTopology.FromBuffer(new ReadOnlySpan<byte>(buffer, 0, (int)Math.Min(length, (uint)buffer.Length)));
                }
            }
        }
        catch
        {
            // Never throw, the caller falls back to its default
        }

        return ProcessorTopology.Empty;
    }
}
