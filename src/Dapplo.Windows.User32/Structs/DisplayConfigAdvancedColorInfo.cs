// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     The advanced color (HDR) state of a target, DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO (DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO).
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_get_advanced_color_info">DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct DisplayConfigAdvancedColorInfo
{
    private readonly DisplayConfigDeviceInfoHeader _header;
    private readonly uint _value;
    private readonly DisplayConfigColorEncoding _colorEncoding;
    private readonly uint _bitsPerColorChannel;

    /// <summary>
    ///     Create the request packet for the target of a path
    /// </summary>
    /// <param name="targetInfo">DisplayConfigPathTargetInfo</param>
    public DisplayConfigAdvancedColorInfo(DisplayConfigPathTargetInfo targetInfo) : this(targetInfo.AdapterId, targetInfo.Id)
    {
    }

    /// <summary>
    ///     Create the request packet for a target
    /// </summary>
    /// <param name="adapterId">Luid of the adapter</param>
    /// <param name="targetId">uint with the target id</param>
    public DisplayConfigAdvancedColorInfo(Luid adapterId, uint targetId)
    {
        _header = new DisplayConfigDeviceInfoHeader(DisplayConfigDeviceInfoType.GetAdvancedColorInfo, (uint)Marshal.SizeOf<DisplayConfigAdvancedColorInfo>(), adapterId, targetId);
        _value = 0;
        _colorEncoding = DisplayConfigColorEncoding.Rgb;
        _bitsPerColorChannel = 0;
    }

    /// <summary>
    ///     The header of the request
    /// </summary>
    public DisplayConfigDeviceInfoHeader Header => _header;

    /// <summary>
    ///     The raw bit field (advancedColorSupported, advancedColorEnabled, wideColorEnforced, advancedColorForceDisabled)
    /// </summary>
    public uint Value => _value;

    /// <summary>
    ///     advancedColorSupported: the display supports advanced color (HDR)
    /// </summary>
    public bool IsAdvancedColorSupported => (_value & 0x1) != 0;

    /// <summary>
    ///     advancedColorEnabled: advanced color is enabled. This is also true for an SDR display with
    ///     wide color gamut / automatic color management enforced, see <see cref="IsWideColorEnforced"/>.
    /// </summary>
    public bool IsAdvancedColorEnabled => (_value & 0x2) != 0;

    /// <summary>
    ///     wideColorEnforced: wide color gamut is enforced on an SDR display (advanced color without HDR)
    /// </summary>
    public bool IsWideColorEnforced => (_value & 0x4) != 0;

    /// <summary>
    ///     advancedColorForceDisabled: advanced color is disabled by a policy
    /// </summary>
    public bool IsAdvancedColorForceDisabled => (_value & 0x8) != 0;

    /// <summary>
    ///     The color encoding of the output
    /// </summary>
    public DisplayConfigColorEncoding ColorEncoding => _colorEncoding;

    /// <summary>
    ///     The bits per color channel of the output, e.g. 8 or 10
    /// </summary>
    public uint BitsPerColorChannel => _bitsPerColorChannel;
}
