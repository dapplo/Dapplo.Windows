// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The dwFlags of <see cref="User32Api.SetLayeredWindowAttributes"/> and <see cref="User32Api.GetLayeredWindowAttributes"/>,
///     see <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setlayeredwindowattributes">SetLayeredWindowAttributes</a>.
/// </summary>
[Flags]
public enum LayeredWindowAttributeFlags : uint
{
    /// <summary>
    ///     Neither the color key nor the alpha is used.
    /// </summary>
    None = 0,

    /// <summary>
    ///     LWA_COLORKEY: the pixels with the color key (crKey) are transparent.
    /// </summary>
    ColorKey = 0x1,

    /// <summary>
    ///     LWA_ALPHA: the alpha (bAlpha) sets the opacity of the whole window, 0 is fully transparent and 255 opaque.
    /// </summary>
    Alpha = 0x2
}
