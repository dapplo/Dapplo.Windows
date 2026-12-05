// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Runtime.InteropServices;
using Dapplo.Log;
using Dapplo.Windows.Common;
using Dapplo.Windows.Common.Enums;
using Dapplo.Windows.Kernel32;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32;

/// <summary>
///     Helpers for the extended window style, e.g. to make a window click-through: the mouse input goes to the windows below it.
/// </summary>
public static class WindowStyleExtensions
{
    private static readonly LogSource Log = new LogSource();

    /// <summary>
    ///     The extended styles which make a top-level window click-through: WS_EX_LAYERED | WS_EX_TRANSPARENT.
    ///     WS_EX_TRANSPARENT alone only lets the clicks through to sibling windows of the same thread, together with WS_EX_LAYERED the
    ///     hit-testing passes the window by and the clicks go to the windows below it, also of other applications.
    /// </summary>
    public const ExtendedWindowStyleFlags ClickThroughStyles = ExtendedWindowStyleFlags.WS_EX_LAYERED | ExtendedWindowStyleFlags.WS_EX_TRANSPARENT;

    /// <summary>
    ///     The extended style with (clickThrough true) or without (false) <see cref="ClickThroughStyles"/>, all other styles stay as they are.
    ///     This is the style arithmetic of <see cref="SetClickThrough"/>, without calling Windows.
    /// </summary>
    /// <param name="extendedWindowStyle">ExtendedWindowStyleFlags with the current extended style of the window</param>
    /// <param name="clickThrough">bool, true to add WS_EX_LAYERED | WS_EX_TRANSPARENT, false to remove both</param>
    /// <returns>ExtendedWindowStyleFlags with the new extended style</returns>
    public static ExtendedWindowStyleFlags WithClickThrough(this ExtendedWindowStyleFlags extendedWindowStyle, bool clickThrough)
    {
        return clickThrough
            ? extendedWindowStyle | ClickThroughStyles
            : extendedWindowStyle & ~ClickThroughStyles;
    }

    /// <summary>
    ///     Is the extended style click-through, does it have both WS_EX_LAYERED and WS_EX_TRANSPARENT?
    /// </summary>
    /// <param name="extendedWindowStyle">ExtendedWindowStyleFlags</param>
    /// <returns>bool</returns>
    public static bool IsClickThrough(this ExtendedWindowStyleFlags extendedWindowStyle)
    {
        return (extendedWindowStyle & ClickThroughStyles) == ClickThroughStyles;
    }

    /// <summary>
    ///     Read the extended window style (GWL_EXSTYLE) of a window.
    /// </summary>
    /// <param name="hWnd">IntPtr with the window handle</param>
    /// <param name="extendedWindowStyle">ExtendedWindowStyleFlags out, WS_NONE when it can't be read</param>
    /// <returns>bool, false when the style can't be read (e.g. an invalid window handle), use <see cref="Marshal.GetLastWin32Error"/> for the reason</returns>
    public static bool TryGetExtendedWindowStyle(IntPtr hWnd, out ExtendedWindowStyleFlags extendedWindowStyle)
    {
        // 0 is also a valid style, a failure is only signalled by 0 together with a last error, which GetWindowLong(Ptr) doesn't reset on success
        Kernel32Api.SetLastError(0);
        var value = User32Api.GetWindowLongWrapper(hWnd, WindowLongIndex.GWL_EXSTYLE);
        if (value == IntPtr.Zero && Marshal.GetLastWin32Error() != 0)
        {
            extendedWindowStyle = ExtendedWindowStyleFlags.WS_NONE;
            return false;
        }
        extendedWindowStyle = unchecked((ExtendedWindowStyleFlags)(int)value.ToInt64());
        return true;
    }

    /// <summary>
    ///     Read the window style (GWL_STYLE) of a window.
    /// </summary>
    /// <param name="hWnd">IntPtr with the window handle</param>
    /// <param name="windowStyle">WindowStyleFlags out, 0 when it can't be read</param>
    /// <returns>bool, false when the style can't be read (e.g. an invalid window handle), use <see cref="Marshal.GetLastWin32Error"/> for the reason</returns>
    public static bool TryGetWindowStyle(IntPtr hWnd, out WindowStyleFlags windowStyle)
    {
        // 0 is also a valid style, a failure is only signalled by 0 together with a last error, which GetWindowLong(Ptr) doesn't reset on success
        Kernel32Api.SetLastError(0);
        var value = User32Api.GetWindowLongWrapper(hWnd, WindowLongIndex.GWL_STYLE);
        if (value == IntPtr.Zero && Marshal.GetLastWin32Error() != 0)
        {
            windowStyle = 0;
            return false;
        }
        windowStyle = unchecked((WindowStyleFlags)(int)value.ToInt64());
        return true;
    }

    /// <summary>
    ///     Make a top-level window click-through, or undo it: the mouse input goes to the windows below it.
    ///     <para>
    ///         Adding sets WS_EX_LAYERED | WS_EX_TRANSPARENT. A layered window shows nothing until SetLayeredWindowAttributes (or UpdateLayeredWindow) was called,
    ///         so when the window wasn't layered yet this calls <see cref="User32Api.SetLayeredWindowAttributes"/> with alpha 255 (<see cref="LayeredWindowAttributeFlags.Alpha"/>)
    ///         and the window stays fully visible. A window which was already layered keeps its layered attributes (a window which uses UpdateLayeredWindow can't use SetLayeredWindowAttributes).
    ///     </para>
    ///     <para>
    ///         Removing clears both WS_EX_LAYERED and WS_EX_TRANSPARENT, the other extended styles stay as they were.
    ///         Don't remove it from a window which needs WS_EX_LAYERED for itself (e.g. a WPF window with AllowsTransparency), it would no longer be drawn.
    ///     </para>
    /// </summary>
    /// <param name="hWnd">IntPtr with the window handle</param>
    /// <param name="clickThrough">bool, true to let the clicks through, false to let the window get them again</param>
    /// <returns>
    ///     bool, true when the window has the requested state (also when it already had it),
    ///     false when a call failed: the window then keeps the extended style it had, use <see cref="Marshal.GetLastWin32Error"/> for the reason
    ///     (on .NET Framework a failed SetLayeredWindowAttributes is only logged, the last error is then that of restoring the old style).
    /// </returns>
    public static bool SetClickThrough(IntPtr hWnd, bool clickThrough)
    {
        if (!TryGetExtendedWindowStyle(hWnd, out var oldStyle))
        {
            return false;
        }
        var newStyle = oldStyle.WithClickThrough(clickThrough);
        if (newStyle == oldStyle)
        {
            return true;
        }

        // SetWindowLongWrapper clears the last error before the call, a previous style of 0 is no failure without a last error
        if (User32Api.SetExtendedWindowStyle(hWnd, newStyle) == IntPtr.Zero && Marshal.GetLastWin32Error() != 0)
        {
            return false;
        }

        var addedLayered = (oldStyle & ExtendedWindowStyleFlags.WS_EX_LAYERED) == 0 && (newStyle & ExtendedWindowStyleFlags.WS_EX_LAYERED) != 0;
        if (addedLayered && !User32Api.SetLayeredWindowAttributes(hWnd, 0, 255, LayeredWindowAttributeFlags.Alpha))
        {
            var error = Marshal.GetLastWin32Error();
            Log.Warn().WriteLine("SetLayeredWindowAttributes failed for window {0}, restoring the extended style: {1}", hWnd, Win32.GetMessage((Win32Error)error));
            // A layered window without layered attributes shows nothing, so the window gets its old style back
            User32Api.SetExtendedWindowStyle(hWnd, oldStyle);
#if NET
            // Report the error of SetLayeredWindowAttributes, not that of restoring the style
            Marshal.SetLastPInvokeError(error);
#endif
            return false;
        }
        return true;
    }
}
