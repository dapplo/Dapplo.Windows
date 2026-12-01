// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Linq;
using Dapplo.Windows.Common.Extensions;
using Dapplo.Windows.Common.Structs;
using System.Reactive.Linq;
using System.Threading;
using Dapplo.Windows.Messages;
using Dapplo.Windows.Messages.Enums;
using Dapplo.Windows.User32.Enums;
using Dapplo.Windows.User32.Structs;

namespace Dapplo.Windows.User32;

/// <summary>
///     The DisplayInfo class is like the Screen class, only not cached.
/// </summary>
public class DisplayInfo
{
    /// <summary>
    /// The cached displays and the bounds calculated from them, replaced as a whole so readers always see a consistent snapshot
    /// </summary>
    private sealed class DisplayCache
    {
        private IReadOnlyDictionary<string, DisplayTarget> _targets;

        public DisplayCache(DisplayInfo[] displayInfos)
        {
            DisplayInfos = displayInfos;
            int left = 0, top = 0, bottom = 0, right = 0;
            foreach (var display in displayInfos)
            {
                display._owner = this;
                var currentBounds = display.Bounds;
                left = Math.Min(left, currentBounds.X);
                top = Math.Min(top, currentBounds.Y);
                var screenAbsRight = currentBounds.X + currentBounds.Width;
                var screenAbsBottom = currentBounds.Y + currentBounds.Height;
                right = Math.Max(right, screenAbsRight);
                bottom = Math.Max(bottom, screenAbsBottom);
            }
            ScreenBounds = new NativeRect(left, top, right + Math.Abs(left), bottom + Math.Abs(top));
        }

        public DisplayInfo[] DisplayInfos { get; }

        public NativeRect ScreenBounds { get; }

        /// <summary>
        /// The targets of the displays, queried once when the first display needs its target
        /// </summary>
        public IReadOnlyDictionary<string, DisplayTarget> Targets => LazyInitializer.EnsureInitialized(ref _targets, DisplayConfigApi.GetDisplayTargets);
    }

    private static DisplayCache _cache;
    private static int _cacheVersion;
    private static int _isListening;

    // The cache this display belongs to, its targets are queried once for all displays
    private DisplayCache _owner;
    // The target (monitor) of this display, null until it is needed
    private DisplayTarget _target;
    private string _deviceName;

    /// <summary>
    ///     Desktop working area
    /// </summary>
    public IntPtr MonitorHandle { get; set; }


    /// <summary>
    /// Index of the Display, as specified in the "control panel".
    /// </summary>
    public int Index { get; set; }

    /// <summary>
    ///     Screen bounds
    /// </summary>
    public NativeRect Bounds { get; set; }

    /// <summary>
    ///     The GDI device name, e.g. \\.\DISPLAY1. Windows hands these names out, they can change when the display configuration changes,
    ///     use <see cref="DevicePath"/> to recognise a display again.
    /// </summary>
    public string DeviceName
    {
        get => _deviceName;
        set
        {
            _deviceName = value;
            Volatile.Write(ref _target, null);
        }
    }

    /// <summary>
    ///     The device path of the monitor, e.g. \\?\DISPLAY#DELA0B6#5&amp;...&amp;UID4352#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}
    ///     (monitorDevicePath of DISPLAYCONFIG_TARGET_DEVICE_NAME).
    ///     It identifies the monitor and the connector it is attached to, and stays the same after a restart and when the display configuration changes,
    ///     so this is the value to persist, find the display again with <see cref="FindByDevicePath"/>.
    ///     Empty when the display has no target in the display configuration (e.g. some remote or virtual displays).
    /// </summary>
    /// <remarks>
    ///     This and <see cref="FriendlyName"/> and <see cref="ConnectorType"/> are retrieved with the display configuration API on the first use,
    ///     for all displays of <see cref="AllDisplayInfos"/> together, so <see cref="AllDisplayInfos"/> doesn't get slower for callers which don't need them.
    ///     With duplicated (cloned) displays this is the first monitor which shows the display.
    /// </remarks>
    public string DevicePath => GetTarget().DevicePath;

    /// <summary>
    ///     The name of the monitor, e.g. "DELL S2721DGF" (monitorFriendlyDeviceName of DISPLAYCONFIG_TARGET_DEVICE_NAME),
    ///     empty when Windows has none, which is often the case for the built-in panel of a laptop.
    /// </summary>
    public string FriendlyName => GetTarget().FriendlyName;

    /// <summary>
    ///     The connector of the monitor (outputTechnology of DISPLAYCONFIG_TARGET_DEVICE_NAME), e.g. HDMI, DisplayPort or internal,
    ///     null when the display has no target in the display configuration.
    /// </summary>
    public VideoOutputTechnology? ConnectorType => GetTarget().OutputTechnology;

    /// <summary>
    ///     True when advanced color is enabled on the monitor: HDR, or on Windows 11 an SDR display with automatic color management
    ///     (see <see cref="GetAdvancedColorInfo"/> and <see cref="DisplayConfigAdvancedColorInfo.IsWideColorEnforced"/>).
    ///     This is read on every access, as it changes without a change of the display configuration.
    /// </summary>
    public bool IsAdvancedColorActive => GetAdvancedColorInfo()?.IsAdvancedColorEnabled ?? false;

    /// <summary>
    ///     The brightness of SDR white in nits when advanced color is active, 80 nits is the sRGB reference white.
    ///     Null when it can't be retrieved (no target or Windows before 10 1709).
    ///     This is read on every access, the user can change it at any time.
    /// </summary>
    public float? SdrWhiteLevelInNits
    {
        get
        {
            var target = GetTarget();
            if (!target.HasTarget || !DisplayConfigApi.TryGetSdrWhiteLevel(target.AdapterId, target.TargetId, out var sdrWhiteLevel) || sdrWhiteLevel.SdrWhiteLevel == 0)
            {
                return null;
            }
            return sdrWhiteLevel.SdrWhiteLevelInNits;
        }
    }

    /// <summary>
    ///     The advanced color (HDR) state of the monitor, read on every call
    /// </summary>
    /// <returns>DisplayConfigAdvancedColorInfo or null when it can't be retrieved (no target or Windows before 10 1709)</returns>
    public DisplayConfigAdvancedColorInfo? GetAdvancedColorInfo()
    {
        var target = GetTarget();
        if (!target.HasTarget || !DisplayConfigApi.TryGetAdvancedColorInfo(target.AdapterId, target.TargetId, out var advancedColorInfo))
        {
            return null;
        }
        return advancedColorInfo;
    }

    /// <summary>
    ///     Get the target (monitor) of this display, from the display configuration of the cache this display belongs to
    /// </summary>
    private DisplayTarget GetTarget()
    {
        var target = Volatile.Read(ref _target);
        if (target != null)
        {
            return target;
        }

        var deviceName = _deviceName;
        var targets = _owner?.Targets ?? DisplayConfigApi.GetDisplayTargets();
        if (string.IsNullOrEmpty(deviceName) || !targets.TryGetValue(deviceName, out target))
        {
            target = DisplayTarget.None;
        }
        Interlocked.CompareExchange(ref _target, target, null);
        return target;
    }

    /// <summary>
    ///     Is this the primary monitor
    /// </summary>
    public bool IsPrimary { get; set; }

    /// <summary>
    ///     Height of  the screen
    /// </summary>
    public int ScreenHeight { get; set; }

    /// <summary>
    ///     Width of the screen
    /// </summary>
    public int ScreenWidth { get; set; }

    /// <summary>
    ///     Desktop working area
    /// </summary>
    public NativeRect WorkingArea { get; set; }

    /// <summary>
    /// Get the bounds of the complete screen
    /// </summary>
    public static NativeRect ScreenBounds => GetCache().ScreenBounds;

    /// <summary>
    ///     Return all DisplayInfo, this is never null.
    /// </summary>
    /// <remarks>
    ///     The information is cached, the cache is invalidated when the display configuration, the work area (e.g. taskbar moved or auto-hidden)
    ///     or the DPI changes. For this, the first call starts listening to the messages of the <see cref="SharedMessageWindow"/>.
    /// </remarks>
    /// <returns>array of DisplayInfo</returns>
    public static DisplayInfo[] AllDisplayInfos => GetCache().DisplayInfos;

    /// <summary>
    ///     Find the current display of a monitor by its <see cref="DevicePath"/>, e.g. one which was stored earlier.
    /// </summary>
    /// <param name="devicePath">string with the device path (compared case-insensitive)</param>
    /// <returns>DisplayInfo or null when no current display shows that monitor (it is disconnected or disabled)</returns>
    public static DisplayInfo FindByDevicePath(string devicePath)
    {
        if (string.IsNullOrEmpty(devicePath))
        {
            return null;
        }
        foreach (var display in AllDisplayInfos)
        {
            if (string.Equals(display.DevicePath, devicePath, StringComparison.OrdinalIgnoreCase))
            {
                return display;
            }
        }
        return null;
    }

    /// <summary>
    ///     Get the current cache, create it if there is none
    /// </summary>
    private static DisplayCache GetCache()
    {
        // Listen before enumerating the displays, so a change during the enumeration invalidates the result
        if (Interlocked.CompareExchange(ref _isListening, 1, 0) == 0)
        {
            try
            {
                SharedMessageWindow.Messages
                    .Where(m => m.Msg == WindowsMessages.WM_DISPLAYCHANGE || m.Msg == WindowsMessages.WM_SETTINGCHANGE || m.Msg == WindowsMessages.WM_DPICHANGED)
                    .Subscribe(_ =>
                    {
                        Interlocked.Increment(ref _cacheVersion);
                        Volatile.Write(ref _cache, null);
                    });
            }
            catch (Exception)
            {
                // Without the SharedMessageWindow the displays are not cached
                Volatile.Write(ref _isListening, 2);
            }
        }

        var cache = Volatile.Read(ref _cache);
        if (cache != null)
        {
            return cache;
        }
        var version = Volatile.Read(ref _cacheVersion);
        cache = new DisplayCache(User32Api.EnumDisplays()?.ToArray() ?? Array.Empty<DisplayInfo>());
        if (Volatile.Read(ref _isListening) == 1 && version == Volatile.Read(ref _cacheVersion))
        {
            Interlocked.CompareExchange(ref _cache, cache, null);
            if (version != Volatile.Read(ref _cacheVersion))
            {
                // Invalidated while storing, don't keep the possibly outdated information
                Interlocked.CompareExchange(ref _cache, null, cache);
            }
        }
        return cache;
    }

    /// <summary>
    ///     Implementation like <a href="https://msdn.microsoft.com/en-us/library/6d7ws9s4(v=vs.110).aspx">Screen.GetBounds</a>
    /// </summary>
    /// <param name="point">NativePoint</param>
    /// <returns>NativeRect</returns>
    public static NativeRect GetBounds(NativePoint point)
    {
        DisplayInfo returnValue = null;
        foreach (var display in AllDisplayInfos)
        {
            if (display.IsPrimary && returnValue == null)
            {
                returnValue = display;
            }
            if (display.Bounds.Contains(point))
            {
                returnValue = display;
            }
        }
        return returnValue?.Bounds ?? NativeRect.Empty;
    }
}