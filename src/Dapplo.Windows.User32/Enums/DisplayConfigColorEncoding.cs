// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The color encoding of a display, DISPLAYCONFIG_COLOR_ENCODING.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ne-wingdi-displayconfig_color_encoding">DISPLAYCONFIG_COLOR_ENCODING</a>
/// </summary>
public enum DisplayConfigColorEncoding : uint
{
    /// <summary>
    ///     DISPLAYCONFIG_COLOR_ENCODING_RGB
    /// </summary>
    Rgb = 0,

    /// <summary>
    ///     DISPLAYCONFIG_COLOR_ENCODING_YCBCR444
    /// </summary>
    YCbCr444 = 1,

    /// <summary>
    ///     DISPLAYCONFIG_COLOR_ENCODING_YCBCR422
    /// </summary>
    YCbCr422 = 2,

    /// <summary>
    ///     DISPLAYCONFIG_COLOR_ENCODING_YCBCR420
    /// </summary>
    YCbCr420 = 3,

    /// <summary>
    ///     DISPLAYCONFIG_COLOR_ENCODING_INTENSITY
    /// </summary>
    Intensity = 4
}
