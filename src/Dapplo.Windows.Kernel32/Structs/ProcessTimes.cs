// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Dapplo.Windows.Kernel32.Structs;

/// <summary>
///     The timing information of a process, as returned by <see cref="Kernel32Api.TryGetProcessTimes"/>.
///     See <a href="https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-getprocesstimes">GetProcessTimes function</a>
/// </summary>
public readonly struct ProcessTimes
{
    /// <summary>
    ///     Create the ProcessTimes from the FILETIME values of GetProcessTimes
    /// </summary>
    /// <param name="creationTime">long, FILETIME of the creation</param>
    /// <param name="exitTime">long, FILETIME of the exit, 0 when the process is still running</param>
    /// <param name="kernelTime">long, the time spent in kernel mode in 100-nanosecond units</param>
    /// <param name="userTime">long, the time spent in user mode in 100-nanosecond units</param>
    public ProcessTimes(long creationTime, long exitTime, long kernelTime, long userTime)
    {
        CreationTime = DateTimeOffset.FromFileTime(creationTime);
        ExitTime = exitTime == 0 ? null : DateTimeOffset.FromFileTime(exitTime);
        KernelTime = TimeSpan.FromTicks(kernelTime);
        UserTime = TimeSpan.FromTicks(userTime);
    }

    /// <summary>
    ///     When the process was created
    /// </summary>
    public DateTimeOffset CreationTime { get; }

    /// <summary>
    ///     When the process exited, null while it is running
    /// </summary>
    public DateTimeOffset? ExitTime { get; }

    /// <summary>
    ///     The time the process has executed in kernel mode (all threads together)
    /// </summary>
    public TimeSpan KernelTime { get; }

    /// <summary>
    ///     The time the process has executed in user mode (all threads together)
    /// </summary>
    public TimeSpan UserTime { get; }

    /// <summary>
    ///     The CPU time of the process: <see cref="KernelTime"/> + <see cref="UserTime"/>
    /// </summary>
    public TimeSpan TotalProcessorTime => KernelTime + UserTime;
}
