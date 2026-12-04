// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Runtime.InteropServices;
using Dapplo.Windows.Common.Structs;
using Dapplo.Windows.Magnification.Enums;
using Dapplo.Windows.Magnification.Structs;

namespace Dapplo.Windows.Magnification;

/// <summary>
///     The Windows Magnification API (magnification.dll): a magnifier control which shows the screen content enlarged,
///     full screen magnification and the system cursor.
///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/">Magnification API</a>
/// </summary>
/// <remarks>
///     Call <see cref="EnsureInitialized"/> before using the other functions, and create the magnifier control with
///     User32Api.CreateWindowEx and the class <see cref="MagnifierClass"/> as a child of a layered window.
///     <see cref="LiveMagnifier"/> does all of this.
/// </remarks>
public static class MagnificationApi
{
    private const string MagnificationDll = "Magnification.dll";
    private static readonly object InitializeLock = new();
    private static bool? _isInitialized;

    /// <summary>
    ///     The window class of the magnifier control (WC_MAGNIFIER), available after <see cref="EnsureInitialized"/>
    /// </summary>
    public const string MagnifierClass = "Magnifier";

    /// <summary>
    ///     Calls <see cref="MagInitialize"/> once for the process, the result is remembered.
    ///     Never calls <see cref="MagUninitialize"/>: the magnifier run-time objects live as long as the process.
    /// </summary>
    /// <returns>true when the Magnification API can be used, false when Windows has no magnification (e.g. Server Core) or it failed to initialize</returns>
    public static bool EnsureInitialized()
    {
        lock (InitializeLock)
        {
            if (_isInitialized.HasValue)
            {
                return _isInitialized.Value;
            }
            try
            {
                _isInitialized = MagInitialize();
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                _isInitialized = false;
            }
            return _isInitialized.Value;
        }
    }

    /// <summary>
    ///     Creates and initializes the magnifier run-time objects. Every call must be balanced with <see cref="MagUninitialize"/>,
    ///     use <see cref="EnsureInitialized"/> to initialize once for the process.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-maginitialize">MagInitialize function</a>
    /// </summary>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagInitialize();

    /// <summary>
    ///     Destroys the magnifier run-time objects.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-maguninitialize">MagUninitialize function</a>
    /// </summary>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagUninitialize();

    /// <summary>
    ///     Shows or hides the system cursor. Hiding it is the way to draw an own cursor over a magnified screen.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-magshowsystemcursor">MagShowSystemCursor function</a>
    /// </summary>
    /// <param name="showCursor">true to show the system cursor, false to hide it</param>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagShowSystemCursor([MarshalAs(UnmanagedType.Bool)] bool showCursor);

    /// <summary>
    ///     Sets the source rectangle for the magnification window: the part of the screen it shows, magnified by its transformation.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-magsetwindowsource">MagSetWindowSource function</a>
    /// </summary>
    /// <param name="hWnd">IntPtr with the magnifier control</param>
    /// <param name="source">NativeRect with the source in screen coordinates</param>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagSetWindowSource(IntPtr hWnd, NativeRect source);

    /// <summary>
    ///     Sets the transformation matrix for a magnifier control, use <see cref="MagTransform.Scale"/> for a magnification factor.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-magsetwindowtransform">MagSetWindowTransform function</a>
    /// </summary>
    /// <param name="hWnd">IntPtr with the magnifier control</param>
    /// <param name="transform">MagTransform</param>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagSetWindowTransform(IntPtr hWnd, ref MagTransform transform);

    /// <summary>
    ///     Sets the list of windows to be magnified or the list of windows to be excluded from magnification.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-magsetwindowfilterlist">MagSetWindowFilterList function</a>
    /// </summary>
    /// <param name="hWnd">IntPtr with the magnifier control</param>
    /// <param name="filterMode">MagnifierFilterMode, only Exclude is supported since Windows 7</param>
    /// <param name="count">int with the number of windows in the list</param>
    /// <param name="windows">IntPtr array with the windows</param>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagSetWindowFilterList(IntPtr hWnd, MagnifierFilterMode filterMode, int count, [In] IntPtr[] windows);

    /// <summary>
    ///     Changes the magnification settings for the full-screen magnifier.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-magsetfullscreentransform">MagSetFullscreenTransform function</a>
    /// </summary>
    /// <param name="magnificationLevel">float with the magnification factor, 1.0 is no magnification, at most 4096</param>
    /// <param name="xOffset">int with the x coordinate of the upper-left corner of the magnified area, relative to the upper-left corner of the primary monitor, in unmagnified coordinates</param>
    /// <param name="yOffset">int with the y coordinate of the upper-left corner of the magnified area</param>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagSetFullscreenTransform(float magnificationLevel, int xOffset, int yOffset);

    /// <summary>
    ///     Retrieves the magnification settings for the full-screen magnifier.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-maggetfullscreentransform">MagGetFullscreenTransform function</a>
    /// </summary>
    /// <param name="magnificationLevel">float with the magnification factor</param>
    /// <param name="xOffset">int with the x coordinate of the upper-left corner of the magnified area</param>
    /// <param name="yOffset">int with the y coordinate of the upper-left corner of the magnified area</param>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagGetFullscreenTransform(out float magnificationLevel, out int xOffset, out int yOffset);

    /// <summary>
    ///     Sets the current active input transformation for pen and touch input, so input on the magnified screen reaches the right place.
    ///     The calling process must have UIAccess privileges.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-magsetinputtransform">MagSetInputTransform function</a>
    /// </summary>
    /// <param name="enabled">true to enable the input transformation, false to disable it</param>
    /// <param name="source">NativeRect with the source of the magnification, in unmagnified screen coordinates</param>
    /// <param name="destination">NativeRect with the destination of the magnification, in screen coordinates</param>
    /// <returns>true on success</returns>
    [DllImport(MagnificationDll, SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MagSetInputTransform([MarshalAs(UnmanagedType.Bool)] bool enabled, [In] ref NativeRect source, [In] ref NativeRect destination);
}
