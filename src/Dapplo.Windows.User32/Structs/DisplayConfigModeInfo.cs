// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     A source mode, target mode or desktop image of the display configuration, DISPLAYCONFIG_MODE_INFO.
///     Only the header is available, the mode itself (a union of 48 bytes) is kept as it is.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_mode_info">DISPLAYCONFIG_MODE_INFO</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
[SuppressMessage("Sonar Code Smell", "S1144:Unused private types or members should be removed", Justification = "Interop!")]
public unsafe struct DisplayConfigModeInfo
{
    private readonly DisplayConfigModeInfoType _infoType;
    private readonly uint _id;
    private readonly Luid _adapterId;
    // The union of DISPLAYCONFIG_TARGET_MODE, DISPLAYCONFIG_SOURCE_MODE and DISPLAYCONFIG_DESKTOP_IMAGE_INFO, 8 byte aligned
#pragma warning disable CS0169 // The mode is only kept for the native side
    private fixed ulong _modeInfo[6];
#pragma warning restore CS0169

    /// <summary>
    ///     What the mode describes
    /// </summary>
    public DisplayConfigModeInfoType InfoType => _infoType;

    /// <summary>
    ///     The source or target id
    /// </summary>
    public uint Id => _id;

    /// <summary>
    ///     The adapter, only valid until the next restart.
    /// </summary>
    public Luid AdapterId => _adapterId;
}
