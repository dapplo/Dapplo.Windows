// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Dapplo.Windows.Magnification.Enums;

/// <summary>
///     The window styles of the magnifier control (<see cref="MagnificationApi.MagnifierClass"/>), combine them with the WindowStyleFlags of CreateWindowEx.
///     See <a href="https://learn.microsoft.com/windows/win32/winauto/magapi/magapi-magnifier-styles">Magnifier Control Styles</a>
/// </summary>
[Flags]
public enum MagnifierStyles : uint
{
    /// <summary>
    ///     No magnifier specific style
    /// </summary>
    None = 0,

    /// <summary>
    ///     MS_SHOWMAGNIFIEDCURSOR: Displays the magnified system cursor along with the magnified screen content.
    /// </summary>
    ShowMagnifiedCursor = 0x0001,

    /// <summary>
    ///     MS_CLIPAROUNDCURSOR: Clips the area of the magnifier window that surrounds the system cursor.
    ///     This style enables the user to see screen content that is behind the magnifier window.
    /// </summary>
    ClipAroundCursor = 0x0002,

    /// <summary>
    ///     MS_INVERTCOLORS: Displays the magnified screen content using inverted colors.
    /// </summary>
    InvertColors = 0x0004
}
