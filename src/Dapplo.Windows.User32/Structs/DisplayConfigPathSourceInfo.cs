// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     The source of a display path, DISPLAYCONFIG_PATH_SOURCE_INFO.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_path_source_info">DISPLAYCONFIG_PATH_SOURCE_INFO</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct DisplayConfigPathSourceInfo
{
    private readonly Luid _adapterId;
    private readonly uint _id;
    private readonly uint _modeInfoIdx;
    private readonly uint _statusFlags;

    /// <summary>
    ///     The adapter of the source, only valid until the next restart.
    /// </summary>
    public Luid AdapterId => _adapterId;

    /// <summary>
    ///     The id of the source on the adapter, only valid until the display configuration changes.
    /// </summary>
    public uint Id => _id;

    /// <summary>
    ///     The index into the mode array, or with QDC_VIRTUAL_MODE_AWARE the clone group id (low 16 bits) and source mode index (high 16 bits).
    ///     0xFFFFFFFF when there is no mode.
    /// </summary>
    public uint ModeInfoIndex => _modeInfoIdx;

    /// <summary>
    ///     DISPLAYCONFIG_SOURCE_IN_USE (0x1) when the source is in use by an active path.
    /// </summary>
    public uint StatusFlags => _statusFlags;
}
