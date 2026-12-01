// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     The monitor of a target, DISPLAYCONFIG_TARGET_DEVICE_NAME (DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME).
///     The <see cref="MonitorDevicePath"/> identifies the monitor and the connector, it stays the same after a restart and
///     when the display configuration changes, which makes it the value to persist.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_target_device_name">DISPLAYCONFIG_TARGET_DEVICE_NAME</a>
/// </summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public unsafe struct DisplayConfigTargetDeviceName
{
    private const int FriendlyNameLength = 64;
    private const int DevicePathLength = 128;
    private readonly DisplayConfigDeviceInfoHeader _header;
    private readonly DisplayConfigTargetDeviceNameFlags _flags;
    private readonly VideoOutputTechnology _outputTechnology;
    private readonly ushort _edidManufactureId;
    private readonly ushort _edidProductCodeId;
    private readonly uint _connectorInstance;
    private fixed char _monitorFriendlyDeviceName[FriendlyNameLength];
    private fixed char _monitorDevicePath[DevicePathLength];

    /// <summary>
    ///     Create the request packet for the target of a path
    /// </summary>
    /// <param name="targetInfo">DisplayConfigPathTargetInfo</param>
    public DisplayConfigTargetDeviceName(DisplayConfigPathTargetInfo targetInfo)
    {
        _header = new DisplayConfigDeviceInfoHeader(DisplayConfigDeviceInfoType.GetTargetName, (uint)Marshal.SizeOf<DisplayConfigTargetDeviceName>(), targetInfo.AdapterId, targetInfo.Id);
    }

    /// <summary>
    ///     The header of the request
    /// </summary>
    public DisplayConfigDeviceInfoHeader Header => _header;

    /// <summary>
    ///     Where the names come from and whether the EDID ids are valid
    /// </summary>
    public DisplayConfigTargetDeviceNameFlags Flags => _flags;

    /// <summary>
    ///     The connector of the target
    /// </summary>
    public VideoOutputTechnology OutputTechnology => _outputTechnology;

    /// <summary>
    ///     The manufacture id from the EDID, only valid with <see cref="DisplayConfigTargetDeviceNameFlags.EdidIdsValid"/>
    /// </summary>
    public ushort EdidManufactureId => _edidManufactureId;

    /// <summary>
    ///     The product code from the EDID, only valid with <see cref="DisplayConfigTargetDeviceNameFlags.EdidIdsValid"/>
    /// </summary>
    public ushort EdidProductCodeId => _edidProductCodeId;

    /// <summary>
    ///     The instance of the connector type on the adapter, e.g. 2 for the second HDMI connector
    /// </summary>
    public uint ConnectorInstance => _connectorInstance;

    /// <summary>
    ///     The name of the monitor, e.g. "DELL S2721DGF", empty when Windows has none (often for a built-in panel)
    /// </summary>
    public string MonitorFriendlyDeviceName
    {
        get
        {
            fixed (char* name = _monitorFriendlyDeviceName)
            {
                return FixedStrings.ToString(name, FriendlyNameLength);
            }
        }
    }

    /// <summary>
    ///     The device interface path of the monitor, e.g. \\?\DISPLAY#DELA0B6#5&amp;...&amp;UID4352#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}
    /// </summary>
    public string MonitorDevicePath
    {
        get
        {
            fixed (char* path = _monitorDevicePath)
            {
                return FixedStrings.ToString(path, DevicePathLength);
            }
        }
    }
}
