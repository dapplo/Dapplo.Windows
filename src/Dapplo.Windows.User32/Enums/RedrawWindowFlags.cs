// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The flags of <see cref="User32Api.RedrawWindow(IntPtr, Dapplo.Windows.Common.Structs.NativeRect?, IntPtr, RedrawWindowFlags)"/>,
///     see <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-redrawwindow">RedrawWindow function</a>.
/// </summary>
[Flags]
public enum RedrawWindowFlags : uint
{
    /// <summary>
    ///     RDW_INVALIDATE: Invalidates the rectangle or region (both null: the entire window).
    /// </summary>
    Invalidate = 0x0001,

    /// <summary>
    ///     RDW_INTERNALPAINT: Causes a WM_PAINT message to be posted to the window regardless of whether any portion of the window is invalid.
    /// </summary>
    InternalPaint = 0x0002,

    /// <summary>
    ///     RDW_ERASE: Causes the window to receive a WM_ERASEBKGND message when the window is repainted. Combine it with Invalidate.
    /// </summary>
    Erase = 0x0004,

    /// <summary>
    ///     RDW_VALIDATE: Validates the rectangle or region (both null: the entire window).
    /// </summary>
    Validate = 0x0008,

    /// <summary>
    ///     RDW_NOINTERNALPAINT: Suppresses any pending internal WM_PAINT messages.
    /// </summary>
    NoInternalPaint = 0x0010,

    /// <summary>
    ///     RDW_NOERASE: Suppresses any pending WM_ERASEBKGND messages.
    /// </summary>
    NoErase = 0x0020,

    /// <summary>
    ///     RDW_NOCHILDREN: Excludes child windows, if any, from the repainting operation.
    /// </summary>
    NoChildren = 0x0040,

    /// <summary>
    ///     RDW_ALLCHILDREN: Includes child windows, if any, in the repainting operation.
    /// </summary>
    AllChildren = 0x0080,

    /// <summary>
    ///     RDW_UPDATENOW: Causes the affected windows to receive WM_ERASEBKGND (if needed) and WM_PAINT messages before the function returns.
    /// </summary>
    UpdateNow = 0x0100,

    /// <summary>
    ///     RDW_ERASENOW: Causes the affected windows to receive WM_ERASEBKGND messages, if necessary, before the function returns. WM_PAINT messages are received at the ordinary time.
    /// </summary>
    EraseNow = 0x0200,

    /// <summary>
    ///     RDW_FRAME: Causes any part of the nonclient area of the window that intersects the update region to receive a WM_NCPAINT message.
    /// </summary>
    Frame = 0x0400,

    /// <summary>
    ///     RDW_NOFRAME: Suppresses any pending WM_NCPAINT messages.
    /// </summary>
    NoFrame = 0x0800
}
