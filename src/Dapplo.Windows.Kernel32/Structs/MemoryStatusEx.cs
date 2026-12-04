// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace Dapplo.Windows.Kernel32.Structs;

/// <summary>
///     Information about the current state of both physical and virtual memory, including extended memory.
///     See <a href="https://learn.microsoft.com/windows/win32/api/sysinfoapi/ns-sysinfoapi-memorystatusex">MEMORYSTATUSEX structure</a>
/// </summary>
/// <remarks>Use <see cref="Create"/>, GlobalMemoryStatusEx needs the length of the structure to be set.</remarks>
[StructLayout(LayoutKind.Sequential)]
public struct MemoryStatusEx
{
    private uint _length;
    private uint _memoryLoad;
    private ulong _totalPhys;
    private ulong _availPhys;
    private ulong _totalPageFile;
    private ulong _availPageFile;
    private ulong _totalVirtual;
    private ulong _availVirtual;
    private ulong _availExtendedVirtual;

    /// <summary>
    ///     The approximate percentage of physical memory that is in use (0 indicates no memory use and 100 indicates full memory use).
    /// </summary>
    public uint MemoryLoad => _memoryLoad;

    /// <summary>
    ///     The amount of actual physical memory, in bytes.
    /// </summary>
    public ulong TotalPhysical => _totalPhys;

    /// <summary>
    ///     The amount of physical memory currently available, in bytes.
    /// </summary>
    public ulong AvailablePhysical => _availPhys;

    /// <summary>
    ///     The current committed memory limit for the system or the current process, whichever is smaller, in bytes.
    /// </summary>
    public ulong TotalPageFile => _totalPageFile;

    /// <summary>
    ///     The maximum amount of memory the current process can commit, in bytes.
    /// </summary>
    public ulong AvailablePageFile => _availPageFile;

    /// <summary>
    ///     The size of the user-mode portion of the virtual address space of the calling process, in bytes.
    /// </summary>
    public ulong TotalVirtual => _totalVirtual;

    /// <summary>
    ///     The amount of unreserved and uncommitted memory currently in the user-mode portion of the virtual address space of the calling process, in bytes.
    /// </summary>
    public ulong AvailableVirtual => _availVirtual;

    /// <summary>
    ///     Reserved, always 0.
    /// </summary>
    public ulong AvailableExtendedVirtual => _availExtendedVirtual;

    /// <summary>
    ///     Factory for the structure, sets the length
    /// </summary>
    /// <returns>MemoryStatusEx</returns>
    public static MemoryStatusEx Create()
    {
        return new MemoryStatusEx
        {
            _length = (uint)Marshal.SizeOf<MemoryStatusEx>()
        };
    }
}
