// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The clockwise rotation of a display, DISPLAYCONFIG_ROTATION.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ne-wingdi-displayconfig_rotation">DISPLAYCONFIG_ROTATION</a>
/// </summary>
public enum DisplayConfigRotation : uint
{
    /// <summary>
    ///     DISPLAYCONFIG_ROTATION_IDENTITY: not rotated.
    /// </summary>
    Identity = 1,

    /// <summary>
    ///     DISPLAYCONFIG_ROTATION_ROTATE90
    /// </summary>
    Rotate90 = 2,

    /// <summary>
    ///     DISPLAYCONFIG_ROTATION_ROTATE180
    /// </summary>
    Rotate180 = 3,

    /// <summary>
    ///     DISPLAYCONFIG_ROTATION_ROTATE270
    /// </summary>
    Rotate270 = 4
}
