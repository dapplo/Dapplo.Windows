// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The scan line ordering of a video signal, DISPLAYCONFIG_SCANLINE_ORDERING.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ne-wingdi-displayconfig_scanline_ordering">DISPLAYCONFIG_SCANLINE_ORDERING</a>
/// </summary>
public enum DisplayConfigScanLineOrdering : uint
{
    /// <summary>
    ///     DISPLAYCONFIG_SCANLINE_ORDERING_UNSPECIFIED
    /// </summary>
    Unspecified = 0,

    /// <summary>
    ///     DISPLAYCONFIG_SCANLINE_ORDERING_PROGRESSIVE
    /// </summary>
    Progressive = 1,

    /// <summary>
    ///     DISPLAYCONFIG_SCANLINE_ORDERING_INTERLACED (upper field first)
    /// </summary>
    Interlaced = 2,

    /// <summary>
    ///     DISPLAYCONFIG_SCANLINE_ORDERING_INTERLACED_LOWERFIELDFIRST
    /// </summary>
    InterlacedLowerFieldFirst = 3
}
