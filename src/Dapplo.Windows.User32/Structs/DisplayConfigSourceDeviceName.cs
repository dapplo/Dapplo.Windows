// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     The GDI device name of a source, DISPLAYCONFIG_SOURCE_DEVICE_NAME (DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME).
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_source_device_name">DISPLAYCONFIG_SOURCE_DEVICE_NAME</a>
/// </summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public unsafe struct DisplayConfigSourceDeviceName
{
    private const int CchDeviceName = 32;
    private readonly DisplayConfigDeviceInfoHeader _header;
    private fixed char _viewGdiDeviceName[CchDeviceName];

    /// <summary>
    ///     Create the request packet for the source of a path
    /// </summary>
    /// <param name="sourceInfo">DisplayConfigPathSourceInfo</param>
    public DisplayConfigSourceDeviceName(DisplayConfigPathSourceInfo sourceInfo)
    {
        _header = new DisplayConfigDeviceInfoHeader(DisplayConfigDeviceInfoType.GetSourceName, (uint)Marshal.SizeOf<DisplayConfigSourceDeviceName>(), sourceInfo.AdapterId, sourceInfo.Id);
    }

    /// <summary>
    ///     The header of the request
    /// </summary>
    public DisplayConfigDeviceInfoHeader Header => _header;

    /// <summary>
    ///     The GDI device name of the source, e.g. \\.\DISPLAY1, which is the DeviceName of MONITORINFOEX and DisplayInfo
    /// </summary>
    public string ViewGdiDeviceName
    {
        get
        {
            fixed (char* name = _viewGdiDeviceName)
            {
                return FixedStrings.ToString(name, CchDeviceName);
            }
        }
    }
}
