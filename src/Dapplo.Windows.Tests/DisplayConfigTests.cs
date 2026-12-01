// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Linq;
using System.Runtime.InteropServices;
using Dapplo.Log;
using Dapplo.Log.XUnit;
using Dapplo.Windows.User32;
using Dapplo.Windows.User32.Enums;
using Dapplo.Windows.User32.Structs;
using Xunit;

namespace Dapplo.Windows.Tests;

public class DisplayConfigTests
{
    private static readonly LogSource Log = new LogSource();

    public DisplayConfigTests(ITestOutputHelper testOutputHelper)
    {
        LogSettings.RegisterDefaultLogger<XUnitLogger>(LogLevels.Verbose, testOutputHelper);
    }

    /// <summary>
    ///     The sizes of the structs in wingdi.h (x86 and x64 are the same, there are no pointers)
    /// </summary>
    [Fact]
    public void TestStructSizes()
    {
        Assert.Equal(8, Marshal.SizeOf<Luid>());
        Assert.Equal(8, Marshal.SizeOf<DisplayConfigRational>());
        Assert.Equal(20, Marshal.SizeOf<DisplayConfigPathSourceInfo>());
        Assert.Equal(48, Marshal.SizeOf<DisplayConfigPathTargetInfo>());
        Assert.Equal(72, Marshal.SizeOf<DisplayConfigPathInfo>());
        Assert.Equal(64, Marshal.SizeOf<DisplayConfigModeInfo>());
        Assert.Equal(20, Marshal.SizeOf<DisplayConfigDeviceInfoHeader>());
        Assert.Equal(84, Marshal.SizeOf<DisplayConfigSourceDeviceName>());
        Assert.Equal(420, Marshal.SizeOf<DisplayConfigTargetDeviceName>());
        Assert.Equal(32, Marshal.SizeOf<DisplayConfigAdvancedColorInfo>());
        Assert.Equal(24, Marshal.SizeOf<DisplayConfigSdrWhiteLevel>());
    }

    /// <summary>
    ///     The structs must be blittable: then the native side writes into the struct itself.
    ///     A struct with a char buffer without CharSet.Unicode is not, the marshaller then copies the buffer as ANSI, which gave only the first character of the names.
    /// </summary>
    [Fact]
    public void TestStructsAreBlittable()
    {
        AssertBlittable(new DisplayConfigPathInfo());
        AssertBlittable(new DisplayConfigModeInfo());
        AssertBlittable(new DisplayConfigSourceDeviceName());
        AssertBlittable(new DisplayConfigTargetDeviceName());
        AssertBlittable(new DisplayConfigAdvancedColorInfo());
        AssertBlittable(new DisplayConfigSdrWhiteLevel());
    }

    private static void AssertBlittable<T>(T value) where T : struct
    {
        // Pinning throws an ArgumentException for an object with non-blittable data
        var handle = GCHandle.Alloc(value, GCHandleType.Pinned);
        handle.Free();
    }

    [Fact]
    public void TestRequestPacketHeaders()
    {
        var adapterId = new Luid(0x1234, 1);
        var advancedColorInfo = new DisplayConfigAdvancedColorInfo(adapterId, 7);
        Assert.Equal(DisplayConfigDeviceInfoType.GetAdvancedColorInfo, advancedColorInfo.Header.Type);
        Assert.Equal(32u, advancedColorInfo.Header.Size);
        Assert.Equal(adapterId, advancedColorInfo.Header.AdapterId);
        Assert.Equal(7u, advancedColorInfo.Header.Id);

        var sdrWhiteLevel = new DisplayConfigSdrWhiteLevel(adapterId, 7);
        Assert.Equal(DisplayConfigDeviceInfoType.GetSdrWhiteLevel, sdrWhiteLevel.Header.Type);
        Assert.Equal(24u, sdrWhiteLevel.Header.Size);

        var targetName = new DisplayConfigTargetDeviceName(default(DisplayConfigPathTargetInfo));
        Assert.Equal(DisplayConfigDeviceInfoType.GetTargetName, targetName.Header.Type);
        Assert.Equal(420u, targetName.Header.Size);
        Assert.Equal(string.Empty, targetName.MonitorDevicePath);
        Assert.Equal(string.Empty, targetName.MonitorFriendlyDeviceName);

        var sourceName = new DisplayConfigSourceDeviceName(default(DisplayConfigPathSourceInfo));
        Assert.Equal(DisplayConfigDeviceInfoType.GetSourceName, sourceName.Header.Type);
        Assert.Equal(84u, sourceName.Header.Size);
    }

    [Fact]
    public void TestLuid()
    {
        var luid = new Luid(0x89ABCDEF, 0x01234567);
        Assert.Equal(0x0123456789ABCDEFL, luid.ToInt64());
        Assert.Equal(new Luid(0x89ABCDEF, 0x01234567), luid);
        Assert.NotEqual(default, luid);
    }

    [Fact]
    public void TestFindByDevicePathUnknown()
    {
        Assert.Null(DisplayInfo.FindByDevicePath(null));
        Assert.Null(DisplayInfo.FindByDevicePath(string.Empty));
        Assert.Null(DisplayInfo.FindByDevicePath(@"\\?\DISPLAY#DAP0000#0&0&UID0#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}"));
    }

    /// <summary>
    ///     Every active path has a source with a GDI name, which is one of the displays
    /// </summary>
    [Fact]
    public void TestActivePaths()
    {
        var paths = DisplayConfigApi.QueryActivePaths();
        Assert.NotNull(paths);
        Assert.SkipWhen(paths.Length == 0, "The display configuration has no active paths (no display)");
        var deviceNames = DisplayInfo.AllDisplayInfos.Select(d => d.DeviceName).ToList();
        foreach (var path in paths)
        {
            Assert.True(path.IsActive);
            var gdiDeviceName = DisplayConfigApi.GetSourceGdiDeviceName(path.SourceInfo);
            DisplayConfigApi.TryGetTargetName(path.TargetInfo, out var targetName);
            Log.Info().WriteLine("{0} -> {1} ({2}, {3}, refresh {4:0.##} Hz)", gdiDeviceName, targetName.MonitorDevicePath, targetName.MonitorFriendlyDeviceName, path.TargetInfo.OutputTechnology, path.TargetInfo.RefreshRate.ToDouble());
            Assert.False(string.IsNullOrEmpty(gdiDeviceName));
            Assert.StartsWith(@"\\.\", gdiDeviceName);
            Assert.Contains(gdiDeviceName, deviceNames, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    ///     On a machine with a real display every display has a device path, and can be found by it.
    ///     A CI runner might have no monitor (only a basic display without target), there the test is skipped.
    /// </summary>
    [Fact]
    public void TestDevicePathOfAllDisplays()
    {
        var displays = DisplayInfo.AllDisplayInfos;
        foreach (var display in displays)
        {
            Log.Info().WriteLine("{0}: {1} - {2} - {3} - advanced color {4}, SDR white {5} nits", display.DeviceName, display.DevicePath, display.FriendlyName, display.ConnectorType, display.IsAdvancedColorActive, display.SdrWhiteLevelInNits);
        }
        var isCi = string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase);
        Assert.SkipWhen(isCi && (displays.Length == 0 || displays.Any(d => string.IsNullOrEmpty(d.DevicePath))), "No real display on this CI machine");
        Assert.NotEmpty(displays);

        foreach (var display in displays)
        {
            Assert.False(string.IsNullOrEmpty(display.DevicePath), $"{display.DeviceName} has no device path");
            Assert.NotNull(display.ConnectorType);
            Assert.NotNull(display.FriendlyName);
            var found = DisplayInfo.FindByDevicePath(display.DevicePath);
            Assert.NotNull(found);
            Assert.Equal(display.DeviceName, found.DeviceName);
            // Device paths are case-insensitive
            Assert.Equal(display.DeviceName, DisplayInfo.FindByDevicePath(display.DevicePath.ToUpperInvariant())?.DeviceName);
        }
        // Every monitor has its own device path
        Assert.Equal(displays.Length, displays.Select(d => d.DevicePath).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}
