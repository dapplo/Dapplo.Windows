// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     What a DISPLAYCONFIG_MODE_INFO describes, DISPLAYCONFIG_MODE_INFO_TYPE.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ne-wingdi-displayconfig_mode_info_type">DISPLAYCONFIG_MODE_INFO_TYPE</a>
/// </summary>
public enum DisplayConfigModeInfoType : uint
{
    /// <summary>
    ///     DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE: a source mode.
    /// </summary>
    Source = 1,

    /// <summary>
    ///     DISPLAYCONFIG_MODE_INFO_TYPE_TARGET: a target mode.
    /// </summary>
    Target = 2,

    /// <summary>
    ///     DISPLAYCONFIG_MODE_INFO_TYPE_DESKTOP_IMAGE: desktop image information.
    /// </summary>
    DesktopImage = 3
}
