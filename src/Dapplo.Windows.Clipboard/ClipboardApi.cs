// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Runtime.InteropServices;

namespace Dapplo.Windows.Clipboard;

/// <summary>
///     The clipboard functions of user32 which are public. Prefer <see cref="ClipboardNative.Access"/> or ClipboardNative.UseAsync:
///     they open the clipboard with retries, serialize the access within the process and always close it.
///     Use these e.g. in tests which need to block the clipboard, or to see who has it open.
/// </summary>
public static class ClipboardApi
{
    private const string User32 = "user32";

    /// <summary>
    ///     Opens the clipboard for examination and prevents other applications from modifying the clipboard content.
    ///     Every successful call must be followed by <see cref="CloseClipboard"/> on the same thread.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-openclipboard">OpenClipboard function</a>
    /// </summary>
    /// <param name="hWndNewOwner">IntPtr with the window which gets the clipboard open. If this parameter is IntPtr.Zero, the open clipboard is associated with the current task.</param>
    /// <returns>true if the clipboard is opened, otherwise call GetLastError (e.g. another window has it open)</returns>
    [DllImport(User32, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool OpenClipboard(IntPtr hWndNewOwner);

    /// <summary>
    ///     Closes the clipboard, which was opened with <see cref="OpenClipboard"/> on this thread.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-closeclipboard">CloseClipboard function</a>
    /// </summary>
    /// <returns>true if the clipboard is closed, otherwise call GetLastError</returns>
    [DllImport(User32, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool CloseClipboard();

    /// <summary>
    ///     Retrieves the window which currently has the clipboard open. <see cref="ClipboardNative.OpenClipboardWindow"/> returns the same.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getopenclipboardwindow">GetOpenClipboardWindow function</a>
    /// </summary>
    /// <returns>IntPtr with the window, IntPtr.Zero when the clipboard isn't open, or was opened without a window</returns>
    [DllImport(User32, ExactSpelling = true)]
    public static extern IntPtr GetOpenClipboardWindow();

    /// <summary>
    ///     Places data on the clipboard in a specified clipboard format.
    ///     The window must be the current clipboard owner, and the application must have called <see cref="OpenClipboard"/>.
    ///     (When responding to the WM_RENDERFORMAT and WM_RENDERALLFORMATS messages, the clipboard owner must not call OpenClipboard before calling SetClipboardData.)
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setclipboarddata">SetClipboardData function</a>
    /// </summary>
    /// <param name="format">uint with the clipboard format</param>
    /// <param name="memory">IntPtr to the global memory (GlobalAlloc with GMEM_MOVEABLE), the system owns it after a successful call; IntPtr.Zero for delayed rendering</param>
    /// <returns>IntPtr with the handle of the data, IntPtr.Zero when an error occurred (GetLastError)</returns>
    [DllImport(User32, SetLastError = true, ExactSpelling = true)]
    public static extern IntPtr SetClipboardData(uint format, IntPtr memory);
}
