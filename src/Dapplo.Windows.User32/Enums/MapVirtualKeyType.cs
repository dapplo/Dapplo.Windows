// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The translation which <see cref="User32Api.MapVirtualKey"/> and <see cref="User32Api.MapVirtualKeyEx"/> do,
///     see <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-mapvirtualkeyw">MapVirtualKeyW</a>.
/// </summary>
public enum MapVirtualKeyType : uint
{
    /// <summary>
    ///     MAPVK_VK_TO_VSC: The code is a virtual-key code and is translated into a scan code. If it is a virtual-key code that does
    ///     not distinguish between left- and right-hand keys, the left-hand scan code is returned. If there is no translation,
    ///     the function returns 0.
    /// </summary>
    VirtualKeyToScanCode = 0,

    /// <summary>
    ///     MAPVK_VSC_TO_VK: The code is a scan code and is translated into a virtual-key code that does not distinguish between
    ///     left- and right-hand keys. If there is no translation, the function returns 0.
    /// </summary>
    ScanCodeToVirtualKey = 1,

    /// <summary>
    ///     MAPVK_VK_TO_CHAR: The code is a virtual-key code and is translated into an unshifted character value in the low order word
    ///     of the return value. Dead keys (diacritics) are indicated by setting the top bit of the return value. If there is
    ///     no translation, the function returns 0.
    /// </summary>
    VirtualKeyToChar = 2,

    /// <summary>
    ///     MAPVK_VSC_TO_VK_EX: The code is a scan code and is translated into a virtual-key code that distinguishes between left- and
    ///     right-hand keys. If there is no translation, the function returns 0.
    /// </summary>
    ScanCodeToVirtualKeyEx = 3,

    /// <summary>
    ///     MAPVK_VK_TO_VSC_EX: The code is a virtual-key code and is translated into a scan code. If it is a virtual-key code that does
    ///     not distinguish between left- and right-hand keys, the left-hand scan code is returned. If the scan code is an
    ///     extended scan code, the high byte of the returned value contains 0xE0 or 0xE1. If there is no translation, the function returns 0.
    /// </summary>
    VirtualKeyToScanCodeEx = 4
}
