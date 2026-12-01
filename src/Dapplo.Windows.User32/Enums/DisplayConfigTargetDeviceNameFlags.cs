// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;

namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The flags of a DISPLAYCONFIG_TARGET_DEVICE_NAME, DISPLAYCONFIG_TARGET_DEVICE_NAME_FLAGS.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_target_device_name_flags">DISPLAYCONFIG_TARGET_DEVICE_NAME_FLAGS</a>
/// </summary>
[Flags]
public enum DisplayConfigTargetDeviceNameFlags : uint
{
    /// <summary>
    ///     No flags
    /// </summary>
    None = 0,

    /// <summary>
    ///     friendlyNameFromEdid: the friendly name comes from the EDID of the monitor.
    /// </summary>
    FriendlyNameFromEdid = 0x1,

    /// <summary>
    ///     friendlyNameForced: the target is forced with no detectable monitor attached, the friendly name is a default.
    /// </summary>
    FriendlyNameForced = 0x2,

    /// <summary>
    ///     edidIdsValid: the EDID manufacture id and product code id are valid.
    /// </summary>
    EdidIdsValid = 0x4
}
