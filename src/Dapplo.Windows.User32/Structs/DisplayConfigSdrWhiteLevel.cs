// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     The brightness of SDR content (white) on a target in advanced color mode, DISPLAYCONFIG_SDR_WHITE_LEVEL (DISPLAYCONFIG_DEVICE_INFO_GET_SDR_WHITE_LEVEL).
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_sdr_white_level">DISPLAYCONFIG_SDR_WHITE_LEVEL</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct DisplayConfigSdrWhiteLevel
{
    private readonly DisplayConfigDeviceInfoHeader _header;
    private readonly uint _sdrWhiteLevel;

    /// <summary>
    ///     Create the request packet for the target of a path
    /// </summary>
    /// <param name="targetInfo">DisplayConfigPathTargetInfo</param>
    public DisplayConfigSdrWhiteLevel(DisplayConfigPathTargetInfo targetInfo) : this(targetInfo.AdapterId, targetInfo.Id)
    {
    }

    /// <summary>
    ///     Create the request packet for a target
    /// </summary>
    /// <param name="adapterId">Luid of the adapter</param>
    /// <param name="targetId">uint with the target id</param>
    public DisplayConfigSdrWhiteLevel(Luid adapterId, uint targetId)
    {
        _header = new DisplayConfigDeviceInfoHeader(DisplayConfigDeviceInfoType.GetSdrWhiteLevel, (uint)Marshal.SizeOf<DisplayConfigSdrWhiteLevel>(), adapterId, targetId);
        _sdrWhiteLevel = 0;
    }

    /// <summary>
    ///     The header of the request
    /// </summary>
    public DisplayConfigDeviceInfoHeader Header => _header;

    /// <summary>
    ///     The raw SDRWhiteLevel: 1000 is 80 nits (the sRGB reference white)
    /// </summary>
    public uint SdrWhiteLevel => _sdrWhiteLevel;

    /// <summary>
    ///     The SDR white level in nits (SDRWhiteLevel * 80 / 1000)
    /// </summary>
    public float SdrWhiteLevelInNits => _sdrWhiteLevel * 80f / 1000f;
}
