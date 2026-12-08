// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Dapplo.Windows.Icons.Enums;
using Dapplo.Windows.User32;
using Dapplo.Windows.User32.Structs;
using System;
using System.Runtime.InteropServices;

namespace Dapplo.Windows.Icons;

/// <summary>
/// Win32 native methods for Icon
/// </summary>
public static class NativeCursorMethods
{
    /// <summary>
    ///     Retrieves information about the global cursor, this calls <see cref="User32Api.GetCursorInfo"/>.
    /// </summary>
    /// <param name="cursorInfo">CursorInfo structure to fill</param>
    /// <returns>bool</returns>
    [Obsolete("Use User32Api.GetCursorInfo, this will be removed in the next major version.")]
    public static bool GetCursorInfo(ref CursorInfo cursorInfo) => User32Api.GetCursorInfo(ref cursorInfo);

    [DllImport(User32Api.User32, SetLastError = true, CharSet = CharSet.Unicode)]
    internal static extern IntPtr LoadImage(IntPtr hInst, IntPtr name, ImageType type, int cx, int cy, LoadImageFlags fuLoad);

    [DllImport(User32Api.User32, SetLastError = true, CharSet = CharSet.Unicode)]
    internal static extern IntPtr LoadImage(IntPtr hInst, string name, ImageType type, int cx, int cy, LoadImageFlags fuLoad);

    [DllImport(User32Api.User32, SetLastError = true)]
    internal static extern IntPtr CopyImage(IntPtr hInst, ImageType type, int cx, int cy, CopyImageFlags flags);

    /// <summary>
    /// LoadCursor for a standard cursor (hInstance NULL), this returns the shared handle which must not be destroyed
    /// </summary>
    [DllImport(User32Api.User32, SetLastError = true, EntryPoint = "LoadCursorW")]
    internal static extern IntPtr LoadCursor(IntPtr hInstance, IntPtr cursorName);
}