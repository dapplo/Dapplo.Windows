// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     The header of every request packet of DisplayConfigGetDeviceInfo, DISPLAYCONFIG_DEVICE_INFO_HEADER.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_device_info_header">DISPLAYCONFIG_DEVICE_INFO_HEADER</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct DisplayConfigDeviceInfoHeader
{
    private readonly DisplayConfigDeviceInfoType _type;
    private readonly uint _size;
    private readonly Luid _adapterId;
    private readonly uint _id;

    /// <summary>
    ///     Create a header
    /// </summary>
    /// <param name="type">DisplayConfigDeviceInfoType</param>
    /// <param name="size">uint with the size of the complete request packet</param>
    /// <param name="adapterId">Luid of the adapter</param>
    /// <param name="id">uint with the source or target id</param>
    public DisplayConfigDeviceInfoHeader(DisplayConfigDeviceInfoType type, uint size, Luid adapterId, uint id)
    {
        _type = type;
        _size = size;
        _adapterId = adapterId;
        _id = id;
    }

    /// <summary>
    ///     The kind of information requested
    /// </summary>
    public DisplayConfigDeviceInfoType Type => _type;

    /// <summary>
    ///     The size of the complete request packet, including this header
    /// </summary>
    public uint Size => _size;

    /// <summary>
    ///     The adapter
    /// </summary>
    public Luid AdapterId => _adapterId;

    /// <summary>
    ///     The source or target id
    /// </summary>
    public uint Id => _id;
}
