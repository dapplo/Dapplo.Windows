// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     A display path: a source (what Windows renders, with its GDI name \\.\DISPLAYn) connected to a target (the monitor), DISPLAYCONFIG_PATH_INFO.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_path_info">DISPLAYCONFIG_PATH_INFO</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct DisplayConfigPathInfo
{
    private readonly DisplayConfigPathSourceInfo _sourceInfo;
    private readonly DisplayConfigPathTargetInfo _targetInfo;
    private readonly uint _flags;

    /// <summary>
    ///     The source of the path
    /// </summary>
    public DisplayConfigPathSourceInfo SourceInfo => _sourceInfo;

    /// <summary>
    ///     The target of the path
    /// </summary>
    public DisplayConfigPathTargetInfo TargetInfo => _targetInfo;

    /// <summary>
    ///     DISPLAYCONFIG_PATH_ACTIVE (0x1) when the path is active, DISPLAYCONFIG_PATH_SUPPORT_VIRTUAL_MODE (0x8)
    /// </summary>
    public uint Flags => _flags;

    /// <summary>
    ///     True when DISPLAYCONFIG_PATH_ACTIVE is set
    /// </summary>
    public bool IsActive => (_flags & 0x1) != 0;
}
