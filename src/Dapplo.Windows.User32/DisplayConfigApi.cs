// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Dapplo.Log;
using Dapplo.Windows.User32.Enums;
using Dapplo.Windows.User32.Structs;

namespace Dapplo.Windows.User32;

/// <summary>
///     The display configuration API (CCD) of User32: the paths from sources (the GDI displays \\.\DISPLAYn) to targets (the monitors),
///     and per target its name, device path and advanced color (HDR) state.
///     See <a href="https://learn.microsoft.com/windows-hardware/drivers/display/ccd-apis">Connecting and configuring displays</a>
/// </summary>
public static class DisplayConfigApi
{
    private const string User32 = "user32.dll";
    private const int ErrorSuccess = 0;
    private const int ErrorInsufficientBuffer = 122;
    // The configuration can change between GetDisplayConfigBufferSizes and QueryDisplayConfig, give up after a few tries
    private const int MaxQueryAttempts = 5;
    private static readonly LogSource Log = new LogSource();

    /// <summary>
    ///     Retrieves the size of the buffers that are required to call QueryDisplayConfig.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getdisplayconfigbuffersizes">GetDisplayConfigBufferSizes function</a>
    /// </summary>
    /// <param name="flags">QueryDisplayConfigFlags</param>
    /// <param name="numPathArrayElements">out uint with the number of path elements</param>
    /// <param name="numModeInfoArrayElements">out uint with the number of mode elements</param>
    /// <returns>int with ERROR_SUCCESS (0) or a Win32 error code</returns>
    [DllImport(User32)]
    public static extern int GetDisplayConfigBufferSizes(QueryDisplayConfigFlags flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    /// <summary>
    ///     Retrieves information about all possible display paths, or the active ones, for all display devices in the current setting.
    ///     Use <see cref="TryQueryDisplayConfig"/> or <see cref="QueryActivePaths"/>, which size the arrays.
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-querydisplayconfig">QueryDisplayConfig function</a>
    /// </summary>
    /// <param name="flags">QueryDisplayConfigFlags</param>
    /// <param name="numPathArrayElements">ref uint with the size of the path array, returns the number of elements used</param>
    /// <param name="pathArray">DisplayConfigPathInfo array</param>
    /// <param name="numModeInfoArrayElements">ref uint with the size of the mode array, returns the number of elements used</param>
    /// <param name="modeInfoArray">DisplayConfigModeInfo array</param>
    /// <param name="currentTopologyId">IntPtr to a DISPLAYCONFIG_TOPOLOGY_ID, only for QDC_DATABASE_CURRENT, else IntPtr.Zero</param>
    /// <returns>int with ERROR_SUCCESS (0) or a Win32 error code, ERROR_INSUFFICIENT_BUFFER (122) when the configuration changed in between</returns>
    [DllImport(User32)]
    public static extern int QueryDisplayConfig(
        QueryDisplayConfigFlags flags,
        ref uint numPathArrayElements,
        [Out] DisplayConfigPathInfo[] pathArray,
        ref uint numModeInfoArrayElements,
        [Out] DisplayConfigModeInfo[] modeInfoArray,
        IntPtr currentTopologyId);

    /// <summary>
    ///     Retrieves the GDI device name of a source (DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME).
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-displayconfiggetdeviceinfo">DisplayConfigGetDeviceInfo function</a>
    /// </summary>
    /// <param name="requestPacket">ref DisplayConfigSourceDeviceName, created for a source</param>
    /// <returns>int with ERROR_SUCCESS (0) or a Win32 error code</returns>
    [DllImport(User32)]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigSourceDeviceName requestPacket);

    /// <summary>
    ///     Retrieves the monitor name, connector and device path of a target (DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME).
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-displayconfiggetdeviceinfo">DisplayConfigGetDeviceInfo function</a>
    /// </summary>
    /// <param name="requestPacket">ref DisplayConfigTargetDeviceName, created for a target</param>
    /// <returns>int with ERROR_SUCCESS (0) or a Win32 error code</returns>
    [DllImport(User32)]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigTargetDeviceName requestPacket);

    /// <summary>
    ///     Retrieves the advanced color (HDR) state of a target (DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO).
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-displayconfiggetdeviceinfo">DisplayConfigGetDeviceInfo function</a>
    /// </summary>
    /// <param name="requestPacket">ref DisplayConfigAdvancedColorInfo, created for a target</param>
    /// <returns>int with ERROR_SUCCESS (0) or a Win32 error code</returns>
    [DllImport(User32)]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigAdvancedColorInfo requestPacket);

    /// <summary>
    ///     Retrieves the SDR white level of a target (DISPLAYCONFIG_DEVICE_INFO_GET_SDR_WHITE_LEVEL).
    ///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-displayconfiggetdeviceinfo">DisplayConfigGetDeviceInfo function</a>
    /// </summary>
    /// <param name="requestPacket">ref DisplayConfigSdrWhiteLevel, created for a target</param>
    /// <returns>int with ERROR_SUCCESS (0) or a Win32 error code</returns>
    [DllImport(User32)]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigSdrWhiteLevel requestPacket);

    /// <summary>
    ///     Query the display configuration: sizes the arrays with GetDisplayConfigBufferSizes and calls QueryDisplayConfig,
    ///     again when the configuration changed in between.
    ///     QDC_DATABASE_CURRENT is not supported, as it needs a topology id.
    /// </summary>
    /// <param name="flags">QueryDisplayConfigFlags, e.g. QueryDisplayConfigFlags.OnlyActivePaths</param>
    /// <param name="paths">out DisplayConfigPathInfo array, empty when the call failed</param>
    /// <param name="modes">out DisplayConfigModeInfo array, empty when the call failed</param>
    /// <returns>bool true when the configuration was read</returns>
    public static bool TryQueryDisplayConfig(QueryDisplayConfigFlags flags, out DisplayConfigPathInfo[] paths, out DisplayConfigModeInfo[] modes)
    {
        for (var attempt = 0; attempt < MaxQueryAttempts; attempt++)
        {
            var result = GetDisplayConfigBufferSizes(flags, out var numPaths, out var numModes);
            if (result != ErrorSuccess)
            {
                Log.Debug().WriteLine("GetDisplayConfigBufferSizes failed with {0}", result);
                break;
            }

            paths = new DisplayConfigPathInfo[numPaths];
            modes = new DisplayConfigModeInfo[numModes];
            result = QueryDisplayConfig(flags, ref numPaths, paths, ref numModes, modes, IntPtr.Zero);
            if (result == ErrorSuccess)
            {
                if (numPaths < paths.Length)
                {
                    Array.Resize(ref paths, (int)numPaths);
                }
                if (numModes < modes.Length)
                {
                    Array.Resize(ref modes, (int)numModes);
                }
                return true;
            }

            if (result != ErrorInsufficientBuffer)
            {
                Log.Debug().WriteLine("QueryDisplayConfig failed with {0}", result);
                break;
            }
        }

        paths = Array.Empty<DisplayConfigPathInfo>();
        modes = Array.Empty<DisplayConfigModeInfo>();
        return false;
    }

    /// <summary>
    ///     The active display paths (QDC_ONLY_ACTIVE_PATHS), this is never null.
    /// </summary>
    /// <returns>DisplayConfigPathInfo array, empty when the configuration couldn't be read (e.g. no display or an old Windows)</returns>
    public static DisplayConfigPathInfo[] QueryActivePaths()
    {
        TryQueryDisplayConfig(QueryDisplayConfigFlags.OnlyActivePaths, out var paths, out _);
        return paths;
    }

    /// <summary>
    ///     The GDI device name of the source of a path, e.g. \\.\DISPLAY1, as in DisplayInfo.DeviceName
    /// </summary>
    /// <param name="sourceInfo">DisplayConfigPathSourceInfo</param>
    /// <returns>string or null when the name couldn't be retrieved</returns>
    public static string GetSourceGdiDeviceName(DisplayConfigPathSourceInfo sourceInfo)
    {
        var sourceName = new DisplayConfigSourceDeviceName(sourceInfo);
        return DisplayConfigGetDeviceInfo(ref sourceName) == ErrorSuccess ? sourceName.ViewGdiDeviceName : null;
    }

    /// <summary>
    ///     The monitor name, connector and device path of the target of a path
    /// </summary>
    /// <param name="targetInfo">DisplayConfigPathTargetInfo</param>
    /// <param name="targetName">out DisplayConfigTargetDeviceName</param>
    /// <returns>bool true when the information was retrieved</returns>
    public static bool TryGetTargetName(DisplayConfigPathTargetInfo targetInfo, out DisplayConfigTargetDeviceName targetName)
    {
        targetName = new DisplayConfigTargetDeviceName(targetInfo);
        return DisplayConfigGetDeviceInfo(ref targetName) == ErrorSuccess;
    }

    /// <summary>
    ///     The advanced color (HDR) state of a target
    /// </summary>
    /// <param name="adapterId">Luid of the adapter of the target</param>
    /// <param name="targetId">uint with the id of the target</param>
    /// <param name="advancedColorInfo">out DisplayConfigAdvancedColorInfo</param>
    /// <returns>bool true when the information was retrieved, false e.g. before Windows 10 1709</returns>
    public static bool TryGetAdvancedColorInfo(Luid adapterId, uint targetId, out DisplayConfigAdvancedColorInfo advancedColorInfo)
    {
        advancedColorInfo = new DisplayConfigAdvancedColorInfo(adapterId, targetId);
        return DisplayConfigGetDeviceInfo(ref advancedColorInfo) == ErrorSuccess;
    }

    /// <summary>
    ///     The SDR white level of a target, which is only meaningful when advanced color is enabled
    /// </summary>
    /// <param name="adapterId">Luid of the adapter of the target</param>
    /// <param name="targetId">uint with the id of the target</param>
    /// <param name="sdrWhiteLevel">out DisplayConfigSdrWhiteLevel</param>
    /// <returns>bool true when the information was retrieved, false e.g. before Windows 10 1709</returns>
    public static bool TryGetSdrWhiteLevel(Luid adapterId, uint targetId, out DisplayConfigSdrWhiteLevel sdrWhiteLevel)
    {
        sdrWhiteLevel = new DisplayConfigSdrWhiteLevel(adapterId, targetId);
        return DisplayConfigGetDeviceInfo(ref sdrWhiteLevel) == ErrorSuccess;
    }

    /// <summary>
    ///     The targets of the active paths by the GDI device name of their source.
    ///     With duplicated (cloned) displays one source has several targets, the first one is used.
    /// </summary>
    /// <returns>Dictionary with the GDI device name (case-insensitive) as key, never null</returns>
    internal static IReadOnlyDictionary<string, DisplayTarget> GetDisplayTargets()
    {
        var targets = new Dictionary<string, DisplayTarget>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var path in QueryActivePaths())
            {
                var gdiDeviceName = GetSourceGdiDeviceName(path.SourceInfo);
                if (string.IsNullOrEmpty(gdiDeviceName) || targets.ContainsKey(gdiDeviceName))
                {
                    continue;
                }

                var targetInfo = path.TargetInfo;
                if (TryGetTargetName(targetInfo, out var targetName))
                {
                    targets[gdiDeviceName] = new DisplayTarget(targetInfo.AdapterId, targetInfo.Id, targetName.MonitorDevicePath, targetName.MonitorFriendlyDeviceName, targetName.OutputTechnology);
                }
                else
                {
                    targets[gdiDeviceName] = new DisplayTarget(targetInfo.AdapterId, targetInfo.Id, string.Empty, string.Empty, targetInfo.OutputTechnology);
                }
            }
        }
        catch (Exception ex) when (ex is EntryPointNotFoundException || ex is DllNotFoundException)
        {
            // Before Windows 7 there is no display configuration API
            Log.Debug().WriteLine("The display configuration API is not available: {0}", ex.Message);
        }
        return targets;
    }
}

/// <summary>
///     The target of a display, as found by <see cref="DisplayConfigApi.GetDisplayTargets"/>
/// </summary>
internal sealed class DisplayTarget
{
    /// <summary>
    ///     Used when a display has no target
    /// </summary>
    public static DisplayTarget None { get; } = new DisplayTarget(default, 0, string.Empty, string.Empty, null);

    public DisplayTarget(Luid adapterId, uint targetId, string devicePath, string friendlyName, VideoOutputTechnology? outputTechnology)
    {
        AdapterId = adapterId;
        TargetId = targetId;
        DevicePath = devicePath ?? string.Empty;
        FriendlyName = friendlyName ?? string.Empty;
        OutputTechnology = outputTechnology;
    }

    public bool HasTarget => OutputTechnology.HasValue;

    public Luid AdapterId { get; }

    public uint TargetId { get; }

    public string DevicePath { get; }

    public string FriendlyName { get; }

    public VideoOutputTechnology? OutputTechnology { get; }
}
