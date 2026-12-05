// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Dapplo.Windows.Common.Structs;
using Dapplo.Windows.DesktopWindowsManager;
using Dapplo.Windows.Kernel32;
using Dapplo.Windows.Magnification.Enums;
using Dapplo.Windows.Magnification.Structs;
using Dapplo.Windows.Messages.Enums;
using Dapplo.Windows.Messages.Native;
using Dapplo.Windows.User32;
using Dapplo.Windows.User32.Enums;
using Dapplo.Windows.User32.Structs;

namespace Dapplo.Windows.Magnification;

/// <summary>
///     A live magnifier: a click-through window over an area of the screen, which shows a part of the screen enlarged while the applications keep running.
///     This is how the LiveZoom of ZoomIt works: a layered, transparent host window with the magnifier control of the Magnification API as its child.
///     Windows which are passed as excluded (e.g. an overlay which draws over the magnified screen) are left out of what it shows.
/// </summary>
/// <remarks>
///     The windows belong to the thread which calls <see cref="Start(NativeRect, IntPtr, IntPtr[])"/>: that thread must run a message loop (e.g. the UI thread of WPF or Windows Forms),
///     and <see cref="Show"/>, <see cref="Refresh"/> and <see cref="Dispose"/> should be called on it.
///     The magnifier control doesn't repaint by itself: call <see cref="Refresh"/> for every frame (e.g. from a timer or CompositionTarget.Rendering).
///     Screen captures (also screen sharing) see the magnified content, the excluded windows are not magnified.
/// </remarks>
public sealed class LiveMagnifier : IDisposable
{
    private const string HostClassName = "Dapplo.Windows.Magnification.LiveMagnifier";
    private static readonly IntPtr HwndTopmost = new(-1);
    private static readonly object RegisterLock = new();
    // Kept referenced for the lifetime of the process: the window class is never unregistered
    private static readonly WndProc HostWindowProc = User32Api.DefWindowProc;
    private static bool _isHostClassRegistered;

    private readonly IntPtr _host;
    private readonly IntPtr _magnifier;
    private readonly int _threadId;
    private NativeRect _source = NativeRect.Empty;
    private double _zoom;
    private int _disposed;
    private MagnifierStyles _styles;

    private LiveMagnifier(IntPtr host, IntPtr magnifier, NativeRect area, MagnifierStyles styles)
    {
        _host = host;
        _magnifier = magnifier;
        _styles = styles;
        _threadId = Kernel32Api.GetCurrentThreadId();
        Area = area;
    }

    /// <summary>
    ///     The area of the screen which the magnifier covers, in screen coordinates (pixels)
    /// </summary>
    public NativeRect Area { get; }

    /// <summary>
    ///     The handle of the host window, a layered, click-through, top-most tool window
    /// </summary>
    public IntPtr HostHandle => _host;

    /// <summary>
    ///     The handle of the magnifier control, a child of <see cref="HostHandle"/>
    /// </summary>
    public IntPtr MagnifierHandle => _magnifier;

    /// <summary>
    ///     Creates the live magnifier over an area of the screen and shows it, without magnification until <see cref="Show"/> is called.
    /// </summary>
    /// <param name="area">NativeRect with the area of the screen which the magnifier covers, e.g. the bounds of a monitor</param>
    /// <param name="insertAfter">IntPtr with the window which the magnifier is placed right below, IntPtr.Zero to make it the top-most window</param>
    /// <param name="excluded">The windows which the magnifier leaves out of what it shows, e.g. the window which is placed above it</param>
    /// <returns>LiveMagnifier, or null when the Magnification API isn't available or the windows can't be created</returns>
    public static LiveMagnifier Start(NativeRect area, IntPtr insertAfter = default, params IntPtr[] excluded)
    {
        return Start(area, insertAfter, MagnifierStyles.None, excluded);
    }

    /// <summary>
    ///     Creates the live magnifier over an area of the screen and shows it, without magnification until <see cref="Show"/> is called.
    /// </summary>
    /// <param name="area">NativeRect with the area of the screen which the magnifier covers, e.g. the bounds of a monitor</param>
    /// <param name="insertAfter">IntPtr with the window which the magnifier is placed right below, IntPtr.Zero to make it the top-most window</param>
    /// <param name="magnifierStyles">MagnifierStyles, e.g. ShowMagnifiedCursor to show the cursor magnified too</param>
    /// <param name="excluded">The windows which the magnifier leaves out of what it shows, e.g. the window which is placed above it</param>
    /// <returns>LiveMagnifier, or null when the Magnification API isn't available or the windows can't be created</returns>
    public static LiveMagnifier Start(NativeRect area, IntPtr insertAfter, MagnifierStyles magnifierStyles, params IntPtr[] excluded)
    {
        if (area.IsEmpty || !MagnificationApi.EnsureInitialized())
        {
            return null;
        }
        var hInstance = Kernel32Api.GetModuleHandle(null);
        if (!EnsureHostClassRegistered(hInstance))
        {
            return null;
        }

        // Not in the taskbar or Alt+Tab, never activated, the mouse input goes through to the windows below.
        // The magnifier control needs a layered host, it is opaque.
        const ExtendedWindowStyleFlags hostExtendedStyle = ExtendedWindowStyleFlags.WS_EX_LAYERED | ExtendedWindowStyleFlags.WS_EX_TRANSPARENT |
                                                           ExtendedWindowStyleFlags.WS_EX_TOOLWINDOW | ExtendedWindowStyleFlags.WS_EX_TOPMOST |
                                                           ExtendedWindowStyleFlags.WS_EX_NOACTIVATE;
        var host = User32Api.CreateWindowEx(hostExtendedStyle, HostClassName, "Dapplo live magnifier", WindowStyleFlags.WS_POPUP | WindowStyleFlags.WS_CLIPCHILDREN,
            area.Left, area.Top, area.Width, area.Height, IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
        if (host == IntPtr.Zero)
        {
            return null;
        }
        var magnifier = IntPtr.Zero;
        try
        {
            if (!User32Api.SetLayeredWindowAttributes(host, 0, 255, LayeredWindowAttributeFlags.Alpha))
            {
                return null;
            }
            var magnifierStyle = WindowStyleFlags.WS_CHILD | WindowStyleFlags.WS_VISIBLE | (WindowStyleFlags)(int)magnifierStyles;
            magnifier = User32Api.CreateWindowEx(0, MagnificationApi.MagnifierClass, "Dapplo magnifier", magnifierStyle,
                0, 0, area.Width, area.Height, host, IntPtr.Zero, hInstance, IntPtr.Zero);
            if (magnifier == IntPtr.Zero)
            {
                return null;
            }
            Exclude(magnifier, excluded);
            var identity = MagTransform.Identity;
            MagnificationApi.MagSetWindowTransform(magnifier, ref identity);
            MagnificationApi.MagSetWindowSource(magnifier, area);
            User32Api.SetWindowPos(host, insertAfter == IntPtr.Zero ? HwndTopmost : insertAfter, area.Left, area.Top, area.Width, area.Height,
                WindowPos.SWP_NOACTIVATE | WindowPos.SWP_SHOWWINDOW);
            var liveMagnifier = new LiveMagnifier(host, magnifier, area, magnifierStyles);
            host = IntPtr.Zero;
            return liveMagnifier;
        }
        finally
        {
            if (host != IntPtr.Zero)
            {
                // Failed: the magnifier control is a child, it goes with its host
                User32Api.DestroyWindow(host);
            }
        }
    }

    /// <summary>
    ///     Shows the source (pixels of the screen) enlarged by the zoom, and repaints the magnifier.
    ///     For the magnified source to fill the magnifier, the source is the size of <see cref="Area"/> divided by the zoom.
    /// </summary>
    /// <param name="source">NativeRect with the part of the screen to show, in screen coordinates</param>
    /// <param name="zoom">double with the magnification factor, 1 is no magnification</param>
    public void Show(NativeRect source, double zoom)
    {
        if (IsDisposed)
        {
            return;
        }
        if (zoom != _zoom)
        {
            _zoom = zoom;
            var transform = MagTransform.Scale((float)zoom);
            MagnificationApi.MagSetWindowTransform(_magnifier, ref transform);
        }
        if (!source.Equals(_source))
        {
            _source = source;
            MagnificationApi.MagSetWindowSource(_magnifier, source);
        }
        Refresh();
    }

    /// <summary>
    ///     Repaints the magnifier with what is on the screen now, before this returns. The magnifier control doesn't repaint by itself: call this for every frame.
    ///     The control paints on WM_PAINT, which Windows only takes from the message queue when it holds no posted messages: a caller which posts the next frame
    ///     to its own thread (SynchronizationContext.Post, Dispatcher.BeginInvoke) would never get one. So the magnifier is invalidated and painted directly
    ///     (UpdateWindow), call this on the thread which called <see cref="Start(NativeRect, IntPtr, IntPtr[])"/>.
    /// </summary>
    public void Refresh()
    {
        if (IsDisposed)
        {
            return;
        }
        User32Api.InvalidateRect(_magnifier, null, false);
        User32Api.UpdateWindow(_magnifier);
    }

    /// <summary>
    ///     The magnifier control styles which are in use, e.g. <see cref="MagnifierStyles.ShowMagnifiedCursor"/>
    /// </summary>
    public MagnifierStyles Styles => _styles;

    /// <summary>
    ///     Changes the magnifier control styles while the magnifier runs, e.g. to show the magnified cursor only while the zoomed area is under the cursor.
    ///     The magnifier is repainted with the new styles.
    /// </summary>
    /// <param name="styles">MagnifierStyles, these replace the current ones</param>
    /// <returns>true when the styles were changed (or already were these), false when disposed or the window style couldn't be changed</returns>
    public bool SetStyles(MagnifierStyles styles)
    {
        if (IsDisposed)
        {
            return false;
        }
        if (styles == _styles)
        {
            return true;
        }
        if (!WindowStyleExtensions.TryGetWindowStyle(_magnifier, out var windowStyle))
        {
            return false;
        }
        const int allMagnifierStyles = (int)(MagnifierStyles.ShowMagnifiedCursor | MagnifierStyles.ClipAroundCursor | MagnifierStyles.InvertColors);
        var newWindowStyle = (WindowStyleFlags)(((int)windowStyle & ~allMagnifierStyles) | (int)styles);
        User32Api.SetWindowStyle(_magnifier, newWindowStyle);
        if (!WindowStyleExtensions.TryGetWindowStyle(_magnifier, out windowStyle) || windowStyle != newWindowStyle)
        {
            return false;
        }
        _styles = styles;
        Refresh();
        return true;
    }

    /// <summary>
    ///     Changes the windows which the magnifier leaves out of what it shows
    /// </summary>
    /// <param name="excluded">The windows to leave out</param>
    /// <returns>true when all windows are excluded</returns>
    public bool SetExcluded(params IntPtr[] excluded)
    {
        return !IsDisposed && Exclude(_magnifier, excluded);
    }

    /// <summary>
    ///     True when the magnifier was disposed
    /// </summary>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>
    ///     Removes the magnifier from the screen. On the thread which created it the windows are destroyed and this waits (DwmFlush) until they are
    ///     gone from the screen, so a screen capture right after this doesn't see the magnifier. On another thread the host is closed with WM_CLOSE.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }
        if (Kernel32Api.GetCurrentThreadId() != _threadId)
        {
            // DestroyWindow only works on the thread of the window, DefWindowProc destroys it for WM_CLOSE
            User32Api.PostMessage(_host, WindowsMessages.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            return;
        }
        // The magnifier control is a child, it goes with its host
        User32Api.DestroyWindow(_host);
        try
        {
            DwmApi.DwmFlush();
        }
        catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
        {
            // No DWM, nothing to wait for
        }
    }

    private static bool Exclude(IntPtr magnifier, IntPtr[] excluded)
    {
        var windows = new List<IntPtr>();
        if (excluded != null)
        {
            foreach (var window in excluded)
            {
                if (window != IntPtr.Zero && !windows.Contains(window))
                {
                    windows.Add(window);
                }
            }
        }
        if (MagnificationApi.MagSetWindowFilterList(magnifier, MagnifierFilterMode.Exclude, windows.Count, windows.ToArray()))
        {
            return true;
        }
        // Some systems accept fewer windows, at least exclude the first
        if (windows.Count > 1)
        {
            MagnificationApi.MagSetWindowFilterList(magnifier, MagnifierFilterMode.Exclude, 1, new[] { windows[0] });
        }
        return false;
    }

    private static bool EnsureHostClassRegistered(IntPtr hInstance)
    {
        lock (RegisterLock)
        {
            if (_isHostClassRegistered)
            {
                return true;
            }
            var windowClass = WndClassEx.Create();
            windowClass.LpfnWndProc = Marshal.GetFunctionPointerForDelegate(HostWindowProc);
            windowClass.HInstance = hInstance;
            windowClass.ClassName = HostClassName;
            // ERROR_CLASS_ALREADY_EXISTS (1410): registered by another copy of this assembly, e.g. in another AppDomain
            _isHostClassRegistered = User32Api.RegisterClassEx(ref windowClass) != 0 || Marshal.GetLastWin32Error() == 1410;
            return _isHostClassRegistered;
        }
    }
}
