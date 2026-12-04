// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The child windows which <see cref="User32Api.ChildWindowFromPointEx"/> skips,
///     see <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-childwindowfrompointex">ChildWindowFromPointEx</a>.
/// </summary>
[Flags]
public enum ChildWindowFromPointFlags : uint
{
    /// <summary>
    ///     CWP_ALL: Does not skip any child windows
    /// </summary>
    All = 0x0000,

    /// <summary>
    ///     CWP_SKIPINVISIBLE: Skips invisible child windows
    /// </summary>
    SkipInvisible = 0x0001,

    /// <summary>
    ///     CWP_SKIPDISABLED: Skips disabled child windows
    /// </summary>
    SkipDisabled = 0x0002,

    /// <summary>
    ///     CWP_SKIPTRANSPARENT: Skips transparent child windows (WS_EX_TRANSPARENT)
    /// </summary>
    SkipTransparent = 0x0004
}
