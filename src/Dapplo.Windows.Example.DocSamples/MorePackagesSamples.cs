// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.Linq;
using System.Reactive.Linq;
using Dapplo.Windows.Advapi32;
using Dapplo.Windows.Citrix;
using Dapplo.Windows.Common;
using Dapplo.Windows.DesktopWindowsManager;
using Dapplo.Windows.Devices;
using Dapplo.Windows.EmbeddedBrowser;
using Dapplo.Windows.Common.Structs;
using Dapplo.Windows.Kernel32;
using Dapplo.Windows.Magnification;
using Dapplo.Windows.Magnification.Enums;
using Dapplo.Windows.Multimedia;
using Dapplo.Windows.Multimedia.Enums;
using Dapplo.Windows.Shell32;
using Dapplo.Windows.User32;
using Microsoft.Win32;

namespace Dapplo.Windows.Example.DocSamples;

/// <summary>
/// Samples for doc/articles/more-packages.md
/// </summary>
public static class MorePackagesSamples
{
    public static void WindowsVersionCheck()
    {
        #region WindowsVersionCheck
        // The real version, also without an application manifest
        Console.WriteLine($"Windows {WindowsVersion.WinVersion}");
        if (WindowsVersion.IsWindows11OrLater)
        {
            Console.WriteLine("Rounded corners are available");
        }
        #endregion
    }

    public static void Citrix()
    {
        #region Citrix
        if (WinFrame.IsIcaSession)
        {
            Console.WriteLine($"Citrix session, client {WinFrame.GetClientName()} ({WinFrame.GetClientIpAddress()})");
        }
        #endregion
    }

    public static void Dwm(IntPtr hWnd)
    {
        #region Dwm
        // The window bounds as the user sees them, without the invisible resize borders
        if (DwmApi.GetExtendedFrameBounds(hWnd, out var frameBounds))
        {
            Console.WriteLine($"Visible frame: {frameBounds}");
        }

        // Windows which are "there" but not visible, e.g. on another virtual desktop or a suspended store app
        bool isCloaked = DwmApi.IsWindowCloaked(hWnd);

        // The accent color of the user
        System.Drawing.Color accent = DwmApi.ColorizationColor;
        #endregion
    }

    public static void Devices()
    {
        #region Devices
        // WM_DEVICECHANGE, on the SharedMessageWindow thread
        var arrivals = DeviceNotification.OnDeviceArrival()
            .Subscribe(info => Console.WriteLine($"Connected: {info.Device.FriendlyDeviceName} (USB: {info.Device.IsUsb})"));

        var removals = DeviceNotification.OnDeviceRemoved()
            .Subscribe(info => Console.WriteLine($"Removed: {info.Device.FriendlyDeviceName}"));

        // Drives: USB sticks, network drives, CDs
        var volumes = DeviceNotification.OnVolumeAdded()
            .Subscribe(info => Console.WriteLine($"New drive(s): {info.Volume.Drives}"));
        #endregion
    }

    public static void Registry()
    {
        #region Registry
        // Produces a value (Unit) on a thread-pool thread for every change of the key, e.g. the theme setting
        var subscription = RegistryMonitor
            .ObserveChanges(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
            .Throttle(TimeSpan.FromMilliseconds(200))
            .Subscribe(_ => Console.WriteLine("The theme settings changed"));
        #endregion
    }

    public static void Kernel32()
    {
        #region Kernel32
        // Call first thing in Main: load DLLs only from System32 (and the application directory when you allow it)
        Kernel32Api.PreventDllHijacking(searchApplicationDirectory: true);

        // The path of another process, also for elevated processes where Process.MainModule fails
        using var explorer = Process.GetProcessesByName("explorer")[0];
        string path = explorer.GetProcessPath();

        // Running as a packaged (MSIX / Store) application?
        bool isPackaged = PackageInfo.HasPackageIdentity;

        // One thread per performance core of a hybrid CPU (Intel 12th generation and later), the default otherwise.
        // Cached, never throws: the counts are 0 when the topology can't be read
        int threads = ProcessorCores.IsHybrid ? ProcessorCores.PerformanceCoreCount : 0;
        #endregion
    }

    public static void Kernel32Process()
    {
        #region Kernel32Process
        // The memory of the system, e.g. for a support page
        if (Kernel32Api.TryGetMemoryStatus(out var memory))
        {
            Console.WriteLine($"Memory in use: {memory.MemoryLoad}%, available {memory.AvailablePhysical / (1024 * 1024)} MB of {memory.TotalPhysical / (1024 * 1024)} MB");
        }

        // The CPU time of a process, e.g. of a tool which was started
        using var process = Process.GetCurrentProcess();
        if (Kernel32Api.TryGetProcessTimes(process.SafeHandle, out var processTimes))
        {
            Console.WriteLine($"Kernel {processTimes.KernelTime}, user {processTimes.UserTime}");
        }
        #endregion
    }

    public static void Shell32()
    {
        #region Shell32
        if (Shell32Api.TryGetTaskbarPosition(out var appBarData))
        {
            Console.WriteLine($"The taskbar is at {appBarData.AppBarEdge}, bounds {appBarData.Bounds}, state {Shell32Api.GetTaskbarState()}");
        }
        #endregion
    }

    public static void Shell32Explorer()
    {
        #region Shell32Explorer
        // Opens the folder in Explorer with the file selected, false when the file doesn't exist
        Shell32Api.OpenFolderAndSelect(@"C:\Temp\screenshot.png");

        // The arguments of a command line, split the way Windows does it
        string[] arguments = Shell32Api.SplitCommandLine("app.exe \"a file.png\" /quiet");

        // The taskbar groups the windows of the process by this id, call it before the first window is shown
        Shell32Api.SetCurrentProcessExplicitAppUserModelID("Dapplo.Sample");
        #endregion
    }

    public static void Magnification(IntPtr overlayWindow)
    {
        #region Magnification
        // On the UI thread: a click-through magnifier over the primary monitor, right below the overlay, which it leaves out
        var monitor = DisplayInfo.AllDisplayInfos.First(display => display.IsPrimary).Bounds;
        using var magnifier = LiveMagnifier.Start(monitor, overlayWindow, overlayWindow);
        if (magnifier != null)
        {
            // Two times enlarged: the source is half the size of the monitor, here around its center
            var source = new NativeRect(monitor.X + monitor.Width / 4, monitor.Y + monitor.Height / 4, monitor.Width / 2, monitor.Height / 2);
            magnifier.Show(source, 2);
            // The magnifier doesn't repaint by itself: call Refresh for every frame, e.g. from CompositionTarget.Rendering.
            // It paints before it returns, also when the frames are posted to the UI thread (Dispatcher.BeginInvoke).
            magnifier.Refresh();
            // Show the cursor in the magnified picture, e.g. while the zoomed area is under the cursor
            magnifier.SetStyles(MagnifierStyles.ShowMagnifiedCursor);
        }
        #endregion
    }

    public static void DefaultBrowserSample()
    {
        #region DefaultBrowser
        // Opens the address, or a local page as file:/// address, with the application which handles https,
        // not with the application of the .html association (which can be an editor)
        DefaultBrowser.Open(@"C:\Temp\search.html");

        // The command of the default browser, e.g. "C:\...\msedge.exe" --single-argument %1
        string command = DefaultBrowser.GetCommand();
        #endregion
    }

    public static void Sounds()
    {
        #region Sounds
        // One of the sounds of the Windows sound scheme
        WinMm.PlaySystemSound(SystemSounds.SystemAsterisk);

        // A WAV file, asynchronous: false (and silence) when the file doesn't exist
        bool isPlaying = WinMm.PlayFile(@"C:\Windows\Media\chimes.wav");

        // WAV data, asynchronous. The data is copied, it plays until it's done or StopPlaying is called.
        WinMm.PlayWave(System.IO.File.ReadAllBytes(@"C:\Windows\Media\chimes.wav"));

        // A WAVE resource of the executable (or pass the module handle of a DLL)
        WinMm.PlayResource("NotificationSound");
        #endregion
    }

    public static void EmbeddedBrowser()
    {
        #region EmbeddedBrowser
        // Call before the first WebBrowser is created: without this the WebBrowser control renders like IE 7
        InternetExplorerVersion.ChangeEmbeddedVersion();
        Console.WriteLine($"Installed Internet Explorer version: {InternetExplorerVersion.Version}");
        #endregion
    }
}
