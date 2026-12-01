// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     How a source mode is scaled to the target, DISPLAYCONFIG_SCALING.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ne-wingdi-displayconfig_scaling">DISPLAYCONFIG_SCALING</a>
/// </summary>
public enum DisplayConfigScaling : uint
{
    /// <summary>
    ///     DISPLAYCONFIG_SCALING_IDENTITY: no scaling.
    /// </summary>
    Identity = 1,

    /// <summary>
    ///     DISPLAYCONFIG_SCALING_CENTERED: centered without scaling.
    /// </summary>
    Centered = 2,

    /// <summary>
    ///     DISPLAYCONFIG_SCALING_STRETCHED: stretched to the target.
    /// </summary>
    Stretched = 3,

    /// <summary>
    ///     DISPLAYCONFIG_SCALING_ASPECTRATIOCENTEREDMAX: scaled up as much as possible with the aspect ratio kept.
    /// </summary>
    AspectRatioCenteredMax = 4,

    /// <summary>
    ///     DISPLAYCONFIG_SCALING_CUSTOM: custom scaling.
    /// </summary>
    Custom = 5,

    /// <summary>
    ///     DISPLAYCONFIG_SCALING_PREFERRED: the scaling preferred by the driver.
    /// </summary>
    Preferred = 128
}
