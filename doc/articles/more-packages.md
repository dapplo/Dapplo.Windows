# More packages

Smaller packages, each for one area of Windows.

## Windows version (Dapplo.Windows.Common)

`WindowsVersion` reads the real version with `RtlGetVersion`, also when the application has no manifest which declares
the newer Windows versions. `IsWindows10` means exactly Windows 10; use the `...OrLater` properties for "this or newer".

<!-- sample: MorePackagesSamples.WindowsVersionCheck -->
```csharp
// The real version, also without an application manifest
Console.WriteLine($"Windows {WindowsVersion.WinVersion}");
if (WindowsVersion.IsWindows11OrLater)
{
    Console.WriteLine("Rounded corners are available");
}
```

Dapplo.Windows.Common also has the geometry structs (`NativeRect`, `NativePoint`, `NativeSize`, the `Float` variants)
with extension methods such as `Contains`, `Intersect`, `Union`, `Offset`, `Inflate`, `IsDockedToLeftOf`. Right and
Bottom are exclusive, as in a Win32 `RECT`. `HResult` has `Succeeded()`, `Failed()` and `ThrowOnFailure()`, and
`Win32.GetLastErrorCode()` / `Win32.GetMessage()` help with Win32 errors.

## Citrix (Dapplo.Windows.Citrix)

Answers questions about the Citrix session your own process runs in, through the WinFrame API: `WFAPI.DLL` in a 32-bit
process, `WFAPI64.DLL` in a 64-bit process (`WinFrame.DllName`). On a machine without Citrix `IsAvailable` is simply
`false`. `IsIcaSession` asks Windows first (WTSClientProtocolType, no Citrix needed) and falls back to
`GetActiveProtocol()` (WFGetActiveProtocol), because a Citrix VDA for desktop operating systems reports its ICA sessions to
Windows as console. `TryQuerySessionInformation<T>` tells a failed query apart from an empty struct; `GetClientName()` and
`GetClientIpAddress()` (IPv4 and IPv6) return null when the information isn't available.

To find out if a window on the local desktop *shows* a Citrix (or Remote Desktop, Horizon ...) session, for example to
use OCR instead of UI Automation, use `RemoteDisplayWindow` in Dapplo.Windows, see
[remote display windows](window-management.md#remote-display-windows-citrix-remote-desktop-horizon).

<!-- sample: MorePackagesSamples.Citrix -->
```csharp
if (WinFrame.IsIcaSession)
{
    Console.WriteLine($"Citrix session, client {WinFrame.GetClientName()} ({WinFrame.GetClientIpAddress()})");
}
```

## Desktop Window Manager (Dapplo.Windows.DesktopWindowsManager)

<!-- sample: MorePackagesSamples.Dwm -->
```csharp
// The window bounds as the user sees them, without the invisible resize borders
if (DwmApi.GetExtendedFrameBounds(hWnd, out var frameBounds))
{
    Console.WriteLine($"Visible frame: {frameBounds}");
}

// Windows which are "there" but not visible, e.g. on another virtual desktop or a suspended store app
bool isCloaked = DwmApi.IsWindowCloaked(hWnd);

// The accent color of the user
System.Drawing.Color accent = DwmApi.ColorizationColor;
```

`DwmApi` also sets the window corner preference on Windows 11 (`SetWindowCornerPreference`), and
`DwmSetWindowAttribute` gives access to the other attributes (dark title bar, backdrop type, ...).

## Devices

**Dapplo.Windows.Devices** reports `WM_DEVICECHANGE` of the SharedMessageWindow: devices and volumes which arrive or
are removed. The events arrive on the SharedMessageWindow thread and are copies, so they can be used after `ObserveOn`.

<!-- sample: MorePackagesSamples.Devices -->
```csharp
// WM_DEVICECHANGE, on the SharedMessageWindow thread
var arrivals = DeviceNotification.OnDeviceArrival()
    .Subscribe(info => Console.WriteLine($"Connected: {info.Device.FriendlyDeviceName} (USB: {info.Device.IsUsb})"));

var removals = DeviceNotification.OnDeviceRemoved()
    .Subscribe(info => Console.WriteLine($"Removed: {info.Device.FriendlyDeviceName}"));

// Drives: USB sticks, network drives, CDs
var volumes = DeviceNotification.OnVolumeAdded()
    .Subscribe(info => Console.WriteLine($"New drive(s): {info.Volume.Drives}"));
```

`DeviceNotification.CreateDeviceNotificationObservable(DeviceInterfaceClass)` limits the notifications to one device
interface class.

## Registry changes (Dapplo.Windows.Advapi32)

<!-- sample: MorePackagesSamples.Registry -->
```csharp
// Produces a value (Unit) on a thread-pool thread for every change of the key, e.g. the theme setting
var subscription = RegistryMonitor
    .ObserveChanges(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
    .Throttle(TimeSpan.FromMilliseconds(200))
    .Subscribe(_ => Console.WriteLine("The theme settings changed"));
```

`Advapi32Api.CurrentLogonSid` returns the logon SID of the current session.

## Kernel32 (Dapplo.Windows.Kernel32)

<!-- sample: MorePackagesSamples.Kernel32 -->
```csharp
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
```

The memory of the system and the processor time of a process:

<!-- sample: MorePackagesSamples.Kernel32Process -->
```csharp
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
```

`Kernel32Api` also has `GetNamedPipeClientProcessId` (which process is at the other end of a named pipe) and `ProcessIdToSessionId`.

## Shell32 (Dapplo.Windows.Shell32)

<!-- sample: MorePackagesSamples.Shell32 -->
```csharp
if (Shell32Api.TryGetTaskbarPosition(out var appBarData))
{
    Console.WriteLine($"The taskbar is at {appBarData.AppBarEdge}, bounds {appBarData.Bounds}, state {Shell32Api.GetTaskbarState()}");
}
```

Explorer, command lines and the taskbar identity:

<!-- sample: MorePackagesSamples.Shell32Explorer -->
```csharp
// Opens the folder in Explorer with the file selected, false when the file doesn't exist
Shell32Api.OpenFolderAndSelect(@"C:\Temp\screenshot.png");

// The arguments of a command line, split the way Windows does it
string[] arguments = Shell32Api.SplitCommandLine("app.exe \"a file.png\" /quiet");

// The taskbar groups the windows of the process by this id, call it before the first window is shown
Shell32Api.SetCurrentProcessExplicitAppUserModelID("Dapplo.Sample");
```

`Shell32Api.CreateShellItem` and `CreateShellItemArray` return the `IShellItem` and `IShellItemArray` of a path (`Dapplo.Windows.Shell32.Interop`),
e.g. for `IApplicationActivationManager.ActivateForFile`.

### Default browser

`DefaultBrowser` starts the application which handles the https protocol for an address or a local page. Opening a `.html` file
with ShellExecute starts the application of the `.html` association, which can be an editor. `DefaultBrowser` reads the "open" command
of the https protocol (`ShlwapiApi.GetAssociationString(AssocStr.Command, "https", "open", AssocF.IsProtocol)`) and starts it itself:
a rooted local path becomes a `file:///` address, `"%1"` and `%1` are replaced with the quoted target, but after `--single-argument`
(registered by Edge and Chrome) the target is passed without quotes, because everything after that switch is taken literally.
Without a command the target is opened with ShellExecute.

<!-- sample: MorePackagesSamples.DefaultBrowser -->
```csharp
// Opens the address, or a local page as file:/// address, with the application which handles https,
// not with the application of the .html association (which can be an editor)
DefaultBrowser.Open(@"C:\Temp\search.html");

// The command of the default browser, e.g. "C:\...\msedge.exe" --single-argument %1
string command = DefaultBrowser.GetCommand();
```

## Magnification (Dapplo.Windows.Magnification)

**Dapplo.Windows.Magnification** wraps the [Magnification API](https://learn.microsoft.com/windows/win32/api/magnification/):
`MagnificationApi` with the magnifier control (`MagnifierClass`), its source, transformation and filter list, full screen magnification
and `MagShowSystemCursor`. `MagnificationApi.EnsureInitialized()` calls `MagInitialize` once for the process.

`LiveMagnifier` is a live zoom like the LiveZoom of ZoomIt: a click-through, layered host window with the magnifier control as its child.
The applications below it keep running and the magnified content updates with every `Refresh`. Windows passed as excluded, e.g. an overlay
which draws over the magnified screen, are not magnified. Create it on a thread with a message loop.

<!-- sample: MorePackagesSamples.Magnification -->
```csharp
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
```

## Sounds (Dapplo.Windows.Multimedia)

<!-- sample: MorePackagesSamples.Sounds -->
```csharp
// One of the sounds of the Windows sound scheme
WinMm.PlaySystemSound(SystemSounds.SystemAsterisk);

// A WAV file, asynchronous: false (and silence) when the file doesn't exist
bool isPlaying = WinMm.PlayFile(@"C:\Windows\Media\chimes.wav");

// WAV data, asynchronous. The data is copied, it plays until it's done or StopPlaying is called.
WinMm.PlayWave(System.IO.File.ReadAllBytes(@"C:\Windows\Media\chimes.wav"));

// A WAVE resource of the executable (or pass the module handle of a DLL)
WinMm.PlayResource("NotificationSound");
```

## Embedded browser (Dapplo.Windows.EmbeddedBrowser)

The Windows Forms `WebBrowser` control renders pages like Internet Explorer 7 unless the process is registered for a
newer mode (`FEATURE_BROWSER_EMULATION`). `ExtendedWebBrowser` is a `WebBrowser` which doesn't show the script error dialog and keeps
the scripts of the page running after an error. This package references Windows Forms.

<!-- sample: MorePackagesSamples.EmbeddedBrowser -->
```csharp
// Call before the first WebBrowser is created: without this the WebBrowser control renders like IE 7
InternetExplorerVersion.ChangeEmbeddedVersion();
Console.WriteLine($"Installed Internet Explorer version: {InternetExplorerVersion.Version}");
```

## Low-level API packages

**Dapplo.Windows.User32**, **Dapplo.Windows.Gdi32**, **Dapplo.Windows.Kernel32**, **Dapplo.Windows.Shell32** and
**Dapplo.Windows.Com** contain the P/Invoke declarations, structs, enums and safe handles which the other packages use.
They are documented in the [API reference](../api/index.md). A few notes:

- User32 imports that handle text use the Unicode (W) entry points; WPARAM, LPARAM and LRESULT are pointer-sized.
- GDI handles are wrapped in `SafeHandle` types (`SafeHBitmapHandle`, `SafeWindowDcHandle`, ...), dispose them.
- `User32Api.TrySendMessage` sends with a timeout, so a hung window doesn't block you.
