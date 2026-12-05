// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Dapplo.Windows.Common.Extensions;
using Dapplo.Windows.Common.Structs;
using Dapplo.Windows.DesktopWindowsManager;
using Dapplo.Windows.Gdi32;
using Dapplo.Windows.Kernel32;
using Dapplo.Windows.Kernel32.Enums;
using Dapplo.Windows.Magnification;
using Dapplo.Windows.Magnification.Enums;
using Dapplo.Windows.Magnification.Structs;
using Dapplo.Windows.Shell32;
using Dapplo.Windows.Shell32.Enums;
using Dapplo.Windows.User32;
using Dapplo.Windows.User32.Enums;
using Xunit;

namespace Dapplo.Windows.Tests;

/// <summary>
///     Tests for the native functions which were added for Greenshot (3.32, 3.33): Kernel32, Shell32, User32, DWM and the Magnification API
/// </summary>
public class NativeApiAdditionsTests
{
    [Theory]
    [InlineData("app.exe", new[] { "app.exe" })]
    [InlineData("app.exe a b", new[] { "app.exe", "a", "b" })]
    [InlineData("app.exe \"a b\" c", new[] { "app.exe", "a b", "c" })]
    [InlineData("app.exe \"a \\\"quoted\\\" b\"", new[] { "app.exe", "a \"quoted\" b" })]
    [InlineData("app.exe C:\\path\\ \"C:\\with space\\\\\"", new[] { "app.exe", "C:\\path\\", "C:\\with space\\" })]
    public void SplitCommandLine_SplitsLikeWindows(string commandLine, string[] expected)
    {
        Assert.Equal(expected, Shell32Api.SplitCommandLine(commandLine));
    }

    [Fact]
    public void SplitCommandLine_Empty_ReturnsNoArguments()
    {
        Assert.Empty(Shell32Api.SplitCommandLine(null));
        Assert.Empty(Shell32Api.SplitCommandLine(string.Empty));
    }

    [Fact]
    public void CreateShellItemArray_HasTheOneItem()
    {
        var file = Path.GetTempFileName();
        try
        {
            var items = Shell32Api.CreateShellItemArray(file);
            try
            {
                items.GetCount(out var count);
                Assert.Equal(1u, count);
                items.GetItemAt(0, out var item);
                item.GetDisplayName(ShellItemDisplayName.FileSysPath, out var path);
                // The temp path can be a short (8.3) path, compare the file names
                Assert.Equal(Path.GetFileName(file), Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);
                Marshal.ReleaseComObject(item);
            }
            finally
            {
                Marshal.ReleaseComObject(items);
            }
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void OpenFolderAndSelect_MissingFile_ReturnsFalse()
    {
        Assert.False(Shell32Api.OpenFolderAndSelect(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.txt")));
        Assert.Throws<ArgumentException>(() => Shell32Api.OpenFolderAndSelect(" "));
    }

    [Fact]
    public void ILCreateFromPath_ReturnsAPidl()
    {
        var pidl = Shell32Api.ILCreateFromPath(Path.GetTempPath());
        Assert.NotEqual(IntPtr.Zero, pidl);
        Shell32Api.ILFree(pidl);
    }

    [Fact]
    public void TryGetMemoryStatus_ReturnsTheMemory()
    {
        Assert.True(Kernel32Api.TryGetMemoryStatus(out var memoryStatus));
        Assert.True(memoryStatus.TotalPhysical > 0);
        Assert.InRange(memoryStatus.AvailablePhysical, 1ul, memoryStatus.TotalPhysical);
        Assert.InRange(memoryStatus.MemoryLoad, 0u, 100u);
        Assert.True(memoryStatus.TotalVirtual > 0);
    }

    [Fact]
    public void TryGetProcessTimes_ReturnsTheTimesOfThisProcess()
    {
        using var process = Process.GetCurrentProcess();
        Assert.True(Kernel32Api.TryGetProcessTimes(process.SafeHandle, out var processTimes));
        Assert.True(processTimes.TotalProcessorTime > TimeSpan.Zero);
        Assert.Null(processTimes.ExitTime);
        // The creation time is the start time of the process
        Assert.InRange((processTimes.CreationTime.LocalDateTime - process.StartTime).Duration(), TimeSpan.Zero, TimeSpan.FromSeconds(1));
        // The kernel and user time are what .NET reports too
        Assert.InRange((processTimes.UserTime - process.UserProcessorTime).Duration(), TimeSpan.Zero, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void ProcessIdToSessionId_ReturnsTheSessionOfThisProcess()
    {
        using var process = Process.GetCurrentProcess();
        Assert.True(Kernel32Api.ProcessIdToSessionId(process.Id, out var sessionId));
        Assert.Equal(process.SessionId, sessionId);
    }

    [Fact]
    public async Task GetNamedPipeClientProcessId_ReturnsThisProcess()
    {
        var pipeName = "Dapplo.Windows.Tests." + Guid.NewGuid().ToString("N");
        using var server = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        var connected = server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        await client.ConnectAsync(5000, TestContext.Current.CancellationToken);
        await connected;
        Assert.True(Kernel32Api.GetNamedPipeClientProcessId(server.SafePipeHandle, out var clientProcessId));
        Assert.Equal(Kernel32Api.GetCurrentProcessId(), clientProcessId);
    }

    [Fact]
    public void MapVirtualKey_MapsTheKeyAndBack()
    {
        // VK_SPACE is the space bar on every layout, scan code 0x39
        const uint vkSpace = 0x20;
        var scanCode = User32Api.MapVirtualKey(vkSpace, MapVirtualKeyType.VirtualKeyToScanCode);
        Assert.Equal(0x39u, scanCode);
        Assert.Equal(vkSpace, User32Api.MapVirtualKey(scanCode, MapVirtualKeyType.ScanCodeToVirtualKey));
        Assert.Equal(scanCode, User32Api.MapVirtualKeyEx(vkSpace, MapVirtualKeyType.VirtualKeyToScanCode, User32Api.GetKeyboardLayout(0)));

        var keyName = new StringBuilder(64);
        var length = User32Api.GetKeyNameText(unchecked((int)(scanCode << 16)), keyName, keyName.Capacity);
        Assert.True(length > 0);
        Assert.Equal(length, keyName.Length);
    }

    [Fact]
    public void ChildWindows_AreFoundAtTheirPoint()
    {
        var hInstance = Kernel32Api.GetModuleHandle(null);
        var parent = User32Api.CreateWindowEx(ExtendedWindowStyleFlags.WS_EX_TOOLWINDOW, "Static", "Dapplo parent", WindowStyleFlags.WS_POPUP,
            100, 100, 200, 200, IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
        Assert.NotEqual(IntPtr.Zero, parent);
        try
        {
            var child = User32Api.CreateWindowEx(0, "Static", "Dapplo child", WindowStyleFlags.WS_CHILD | WindowStyleFlags.WS_VISIBLE,
                10, 10, 50, 50, parent, IntPtr.Zero, hInstance, IntPtr.Zero);
            Assert.NotEqual(IntPtr.Zero, child);
            Assert.True(User32Api.IsChild(parent, child));
            Assert.False(User32Api.IsChild(child, parent));

            Assert.Equal(child, User32Api.ChildWindowFromPointEx(parent, new NativePoint(20, 20), ChildWindowFromPointFlags.All));
            Assert.Equal(parent, User32Api.ChildWindowFromPointEx(parent, new NativePoint(150, 150), ChildWindowFromPointFlags.All));
            Assert.Equal(IntPtr.Zero, User32Api.ChildWindowFromPointEx(parent, new NativePoint(500, 500), ChildWindowFromPointFlags.All));

            User32Api.ShowWindow(child, ShowWindowCommands.Hide);
            Assert.Equal(parent, User32Api.ChildWindowFromPointEx(parent, new NativePoint(20, 20), ChildWindowFromPointFlags.SkipInvisible));

            Assert.True(User32Api.InvalidateRect(parent, null, false));
            Assert.True(User32Api.InvalidateRect(parent, new NativeRect(0, 0, 10, 10), true));
        }
        finally
        {
            Assert.True(User32Api.DestroyWindow(parent));
        }
        Assert.False(User32Api.IsWindow(parent));
    }

    [Fact]
    public void GetWindowRect_UpdateWindow_RedrawWindow_OnAPopup()
    {
        var hInstance = Kernel32Api.GetModuleHandle(null);
        var window = User32Api.CreateWindowEx(ExtendedWindowStyleFlags.WS_EX_TOOLWINDOW, "Static", "Dapplo window rect", WindowStyleFlags.WS_POPUP,
            100, 120, 200, 150, IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
        Assert.NotEqual(IntPtr.Zero, window);
        try
        {
            // A popup without border: the window rectangle is what it was created with
            Assert.True(User32Api.GetWindowRect(window, out var rect));
            Assert.Equal(new NativeRect(100, 120, 200, 150), rect);

            Assert.True(WindowStyleExtensions.TryGetWindowStyle(window, out var style));
            Assert.True((style & WindowStyleFlags.WS_POPUP) != 0);

            Assert.True(User32Api.UpdateWindow(window));
            Assert.True(User32Api.RedrawWindow(window, null, IntPtr.Zero, RedrawWindowFlags.Invalidate | RedrawWindowFlags.UpdateNow));
            Assert.True(User32Api.RedrawWindow(window, new NativeRect(0, 0, 10, 10), IntPtr.Zero, RedrawWindowFlags.Invalidate | RedrawWindowFlags.Erase | RedrawWindowFlags.UpdateNow));
        }
        finally
        {
            User32Api.DestroyWindow(window);
        }

        // A destroyed window has no rectangle, and no style
        Assert.False(User32Api.GetWindowRect(window, out _));
        Assert.NotEqual(0, Marshal.GetLastWin32Error());
        Assert.False(WindowStyleExtensions.TryGetWindowStyle(window, out _));
    }

    [Fact]
    public void OpenProcessHandle_OpensThisProcess()
    {
        using var process = Process.GetCurrentProcess();
        using (var handle = Kernel32Api.OpenProcessHandle(ProcessAccessRights.QueryLimitedInformation, process.Id))
        {
            Assert.False(handle.IsInvalid);
            Assert.True(Kernel32Api.TryGetProcessTimes(handle, out var processTimes));
            Assert.True(processTimes.TotalProcessorTime > TimeSpan.Zero);
        }

        // The System Idle Process (0) can't be opened
        using var invalid = Kernel32Api.OpenProcessHandle(ProcessAccessRights.QueryLimitedInformation, 0);
        Assert.True(invalid.IsInvalid);
    }

    [Fact]
    public void WindowFromPoint_FindsAWindow()
    {
        // The desktop or a window on it, there is always one at the cursor of an interactive session
        var window = User32Api.WindowFromPoint(User32Api.GetCursorLocation());
        Assert.SkipWhen(window == IntPtr.Zero, "No window at the cursor (no interactive desktop)");
        Assert.True(User32Api.IsWindow(window));
    }

    [Fact]
    public void SetWindowRgn_SetsTheRegion()
    {
        var hInstance = Kernel32Api.GetModuleHandle(null);
        var window = User32Api.CreateWindowEx(ExtendedWindowStyleFlags.WS_EX_TOOLWINDOW, "Static", "Dapplo region", WindowStyleFlags.WS_POPUP,
            0, 0, 100, 100, IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
        Assert.NotEqual(IntPtr.Zero, window);
        try
        {
            var region = Gdi32Api.CreateRectRgn(0, 0, 50, 50);
            // The system owns the region after a successful call
            Assert.NotEqual(0, User32Api.SetWindowRgn(window, region.DangerousGetHandle(), false));
            region.SetHandleAsInvalid();
            Assert.NotEqual(0, User32Api.SetWindowRgn(window, IntPtr.Zero, false));
        }
        finally
        {
            User32Api.DestroyWindow(window);
        }
    }

    [Fact]
    public void DwmFlush_Succeeds()
    {
        Assert.True(DwmApi.DwmFlush().Succeeded());
    }

    [Fact]
    public void MagTransform_Scale_HasTheFactorOnTheDiagonal()
    {
        var transform = MagTransform.Scale(2.5f);
        Assert.Equal(2.5f, transform.M11);
        Assert.Equal(2.5f, transform.M22);
        Assert.Equal(1f, transform.M33);
        Assert.Equal(0f, transform.M12 + transform.M13 + transform.M21 + transform.M23 + transform.M31 + transform.M32);
        Assert.Equal(36, Marshal.SizeOf<MagTransform>());
    }

    [Fact]
    public void LiveMagnifier_StartShowAndDispose()
    {
        Assert.SkipUnless(MagnificationApi.EnsureInitialized(), "The Magnification API isn't available");
        // Initialized once, the second call returns the remembered result
        Assert.True(MagnificationApi.EnsureInitialized());

        var area = new NativeRect(0, 0, 200, 100);
        var magnifier = LiveMagnifier.Start(area);
        Assert.SkipWhen(magnifier == null, "The magnifier window can't be created here");
        try
        {
            Assert.True(User32Api.IsWindow(magnifier.HostHandle));
            Assert.True(User32Api.IsChild(magnifier.HostHandle, magnifier.MagnifierHandle));
            Assert.Equal(area, magnifier.Area);
            Assert.True(WindowStyleExtensions.TryGetExtendedWindowStyle(magnifier.HostHandle, out var style));
            Assert.True(style.IsClickThrough());
            magnifier.Show(new NativeRect(0, 0, 100, 50), 2);
            magnifier.Refresh();

            // The magnified cursor can be switched while the magnifier runs
            Assert.Equal(MagnifierStyles.None, magnifier.Styles);
            Assert.True(magnifier.SetStyles(MagnifierStyles.ShowMagnifiedCursor));
            Assert.Equal(MagnifierStyles.ShowMagnifiedCursor, magnifier.Styles);
            Assert.True(WindowStyleExtensions.TryGetWindowStyle(magnifier.MagnifierHandle, out var magnifierStyle));
            Assert.Equal(1, (int)magnifierStyle & 0x7);
            Assert.True((magnifierStyle & WindowStyleFlags.WS_CHILD) != 0);
            Assert.True(magnifier.SetStyles(MagnifierStyles.None));
            Assert.True(WindowStyleExtensions.TryGetWindowStyle(magnifier.MagnifierHandle, out magnifierStyle));
            Assert.Equal(0, (int)magnifierStyle & 0x7);
        }
        finally
        {
            magnifier.Dispose();
        }
        Assert.True(magnifier.IsDisposed);
        Assert.False(User32Api.IsWindow(magnifier.HostHandle));
        Assert.False(magnifier.SetStyles(MagnifierStyles.InvertColors));
        // Disposing twice does nothing
        magnifier.Dispose();
    }
}
