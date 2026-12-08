# Changelog

All notable changes to Dapplo.Windows are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and the packages use [Semantic Versioning](https://semver.org/). Finding IDs such as `A-02` refer to
[the September 2026 review](doc/review/REVIEW-2026-09.md).

Version 3.0 fixes a large number of interop bugs and deliberately breaks APIs whose concept was wrong.
Read the [migration guide](doc/articles/migration-3.0.md) before upgrading.

## [Unreleased]

A patch release of 3.33.

### Added
- Dapplo.Windows.Icons: `SystemCursorId` (the IDC_* / OCR_* values of the standard cursors), `CursorHelper.TryGetSystemCursorId(hCursor, out id)` (is the handle the shared `LoadCursor(NULL, IDC_*)` handle), `CursorHelper.GetCursorSchemeValueName(id)` and `GetCursorSchemeFile(id)` (the file of the current pointer scheme under `HKCU\Control Panel\Cursors`), `CursorHelper.LoadCursorFromScheme(id, size)`, `CursorHelper.TryLoadSchemeCursorBitmap(id, size, out bitmap, out hotSpot)` and `CursorHelper.TryGetRawCursorBitmap(hCursor, out bitmap, out hotSpot)` (the pixels of the color bitmap of an alpha cursor, not drawn).

### Fixed
- `CursorHelper.BitmapFromHIcon` with Format32bppArgb or Format32bppPArgb (DI_NORMAL or DI_IMAGE) draws into a real 32bpp DIB section, so the alpha which Windows renders is kept. Before, it drew into the HDC of a GDI+ Graphics, which is no 32bpp alpha surface for GDI: an enlarged mouse pointer ("Mouse pointer size") came out with only fully opaque and fully transparent pixels, so `CursorHelper.TryGetCurrentCursor` captured it with blocky edges. An icon without alpha channel gets its opacity from the mask.
- `CursorHelper.TryGetCurrentCursor`: when the drawn shared system cursor (no module) still has no partly transparent pixels, it takes the pixels and hot spot of the file of the current pointer scheme, loaded at the render size.

## [3.33.0]

### Added
- User32Api in Dapplo.Windows.User32: `UpdateWindow`, `RedrawWindow(hWnd, NativeRect? updateRect, updateRegion, RedrawWindowFlags)` with `RedrawWindowFlags` and `GetWindowRect(hWnd, out NativeRect)`. `WindowStyleExtensions.TryGetWindowStyle` reads GWL_STYLE like `TryGetExtendedWindowStyle` reads GWL_EXSTYLE.
- `Kernel32Api.OpenProcessHandle(ProcessAccessRights, processId)` in Dapplo.Windows.Kernel32 returns a `SafeProcessHandle` (invalid when the process can't be opened) for the functions which take a SafeHandle, such as `TryGetProcessTimes`.
- `LiveMagnifier.Styles` and `LiveMagnifier.SetStyles(MagnifierStyles)` in Dapplo.Windows.Magnification: the magnifier control styles, such as the magnified cursor, can be changed while the magnifier runs.

### Fixed
- `LiveMagnifier.Refresh` (and so `Show`) paints the magnifier before it returns (`UpdateWindow` after `InvalidateRect`). Before, it only invalidated: the control paints on WM_PAINT, which Windows only takes from the message queue when it holds no posted messages, so a caller which posts every frame to its own thread (`SynchronizationContext.Post`, `Dispatcher.BeginInvoke`) never saw a new picture.

## [3.32.0]

### Added
- The new package **Dapplo.Windows.Magnification** with the Magnification API (magnification.dll): `MagnificationApi` with `MagInitialize`, `MagUninitialize`, `MagShowSystemCursor`, `MagSetWindowSource`, `MagSetWindowTransform`, `MagSetWindowFilterList`, `MagSetFullscreenTransform`, `MagGetFullscreenTransform` and `MagSetInputTransform`, the class name of the magnifier control (`MagnifierClass`, WC_MAGNIFIER), `MagnifierStyles` (MS_SHOWMAGNIFIEDCURSOR, MS_CLIPAROUNDCURSOR, MS_INVERTCOLORS), `MagnifierFilterMode` and `MagTransform` (with `Scale(factor)`). `MagnificationApi.EnsureInitialized()` calls `MagInitialize` once for the process and returns false when Windows has no magnification. `LiveMagnifier` is a live zoom like the LiveZoom of ZoomIt: a layered, click-through, top-most tool window with the magnifier control as its child, which leaves the given windows out of what it shows. `Start(area, insertAfter, excluded)`, `Show(source, zoom)`, `Refresh()` (the control doesn't repaint by itself), `SetExcluded(...)`; `Dispose()` destroys the windows and waits with `DwmFlush` until they are gone from the screen, on another thread it closes the host with WM_CLOSE.
- User32Api in Dapplo.Windows.User32: `WindowFromPoint` and `IsChild` (were internal in Dapplo.Windows.Automation), `ChildWindowFromPointEx` with `ChildWindowFromPointFlags`, `CreateWindowEx` (W, with `ExtendedWindowStyleFlags` and `WindowStyleFlags`), `DestroyWindow`, `RegisterClassEx`, `UnregisterClass`, `DefWindowProc` (matches the `WndProc` delegate), `GetMessage`, `PeekMessage` with `PeekMessageFlags`, `TranslateMessage`, `DispatchMessage`, `SetWindowRgn`, `InvalidateRect(hWnd, NativeRect? rect, erase)` (null is the whole client area), `MapVirtualKey`, `MapVirtualKeyEx` with `MapVirtualKeyType`, `GetKeyboardLayout` and `GetKeyNameText`. `InternalGetWindowText` and `DestroyCursor` are public now. `WndClassEx` got `HIcon`, `HIconSm`, `HCursor`, `HbrBackground` and `WindowExtraBytes`. The name of a key in the keyboard layout is `KeyHelper.VirtualCodeToLocaleDisplayText` in Dapplo.Windows.Input, it now uses these.
- `ClipboardApi` in Dapplo.Windows.Clipboard with `OpenClipboard`, `CloseClipboard`, `GetOpenClipboardWindow` and `SetClipboardData`, e.g. for tests which block the clipboard. `ClipboardNative.Access` / `UseAsync` stay the way to use the clipboard.
- `DwmApi.DwmFlush()` in Dapplo.Windows.DesktopWindowsManager.
- Kernel32Api in Dapplo.Windows.Kernel32: `GlobalMemoryStatusEx` with `MemoryStatusEx` and `TryGetMemoryStatus`, `GetProcessTimes` and `TryGetProcessTimes` (`ProcessTimes` with the creation and exit time and the kernel and user time as `TimeSpan`), `GetNamedPipeClientProcessId`, `ProcessIdToSessionId` and `GlobalFree`. `SetLastError` now also sets the value which `Marshal.GetLastWin32Error` returns. `SetThreadExecutionState` was already in Dapplo.Windows.SystemState (`SystemStateApi`).
- Shell32Api in Dapplo.Windows.Shell32: `SHOpenFolderAndSelectItems`, `ILCreateFromPath`, `ILFree` and `OpenFolderAndSelect(path)`, `SetCurrentProcessExplicitAppUserModelID`, `SHCreateItemFromParsingName` and `SHCreateShellItemArrayFromShellItem` with `CreateShellItem(path)` and `CreateShellItemArray(path)`, `CommandLineToArgvW` and `SplitCommandLine(commandLine)`. `IShellItem`, `IShellItemArray` (namespace `Dapplo.Windows.Shell32.Interop`) and `ShellItemDisplayName` moved from Dapplo.Windows.Dialogs (where they were internal) to Dapplo.Windows.Shell32 and are public.

### Changed
- Every native function has one declaration in the solution: the internal and private copies in the packages and the tests were removed and the public declaration in the `*Api` class is used. For this Dapplo.Windows.Messages, Dapplo.Windows.User32, Dapplo.Windows.Input, Dapplo.Windows.Advapi32 and Dapplo.Windows.Multimedia now reference Dapplo.Windows.Kernel32, Dapplo.Windows.Clipboard and Dapplo.Windows.SystemState reference Dapplo.Windows.User32 (SystemState also Kernel32), and Dapplo.Windows.Dialogs references Dapplo.Windows.Shell32. The exception is the message plumbing of Dapplo.Windows.Messages (the shared message window, the message loop): User32 references Messages, so Messages has its own internal declarations of these user32 functions, once, in `MessageNativeMethods`.

### Deprecated
- `PowerManagementApi.LockWorkStation` (use `User32Api.LockWorkStation`) and `NativeCursorMethods.GetCursorInfo` (use `User32Api.GetCursorInfo`), they now call these.

## [3.31.0]

### Added
- `UiAutomationArea.RuntimeId` in Dapplo.Windows.Automation: the UI Automation runtime id of the element of an area (a copy, null when the provider gives none), cached in the same `FindAllBuildCache` requests of `UiAutomationAreas.FindAreasAsync`. The cost is within the noise of the measurement (CI runner, median of 7 alternating reads): Edge with a long page 128.7 ms with and 127.8 ms without runtime ids (`maxDepth: 5`), Explorer with 2000 files 175.3 / 174.0 ms. It is the way back from the snapshot to the live element. A new constructor takes it, the old one stays.
- `UiAutomationTracker` in Dapplo.Windows.Automation: follows UI Automation elements while the content of the window scrolls, the window is moved or resized, or a list re-flows. `Track(window, area)` (by runtime id, else by the point in the middle of the area: the element there or the first one above it in the control view with the area's bounds) and `Track(window, screenPoint, expectedBounds)` return an `IObservable<UiAutomationTrackedBounds>` (`Bounds`, `VisibleBounds` clipped to the viewport of the nearest scrollable ancestor and the window, `IsOffscreen`) which starts with the current state and sends a value only when something changed. `TrackText(window, word | line | bounds)` follows a text range the same way (`UiAutomationTrackedText` with the rectangles of `GetBoundingRectangles`). All UI Automation calls run on one background MTA thread per tracker, the values arrive there. Changes are found by a property changed event handler (bounding rectangle, offscreen) where the provider raises it, by polling (one `BuildUpdatedCache` per element and tick, 33 ms by default, 250 ms after 3 seconds without a change) and by WinEvent hooks for the window's process (`EVENT_OBJECT_LOCATIONCHANGE`, move/size, minimize) which trigger an immediate read. A gone element is searched once by runtime id below the window, then by point; then the observable completes, also when the window is minimized or closed or the tracker is disposed. Disposing a subscription or the tracker removes the event handlers and hooks.

## [3.30.0]

### Added
- `User32Api.SetLayeredWindowAttributes` and `User32Api.GetLayeredWindowAttributes` in Dapplo.Windows.User32, with the `LayeredWindowAttributeFlags` (`ColorKey` = LWA_COLORKEY, `Alpha` = LWA_ALPHA).
- `WindowStyleExtensions` in Dapplo.Windows.User32 to make a window click-through (the mouse input goes to the windows below it): `SetClickThrough(hWnd, clickThrough)` adds or removes `WS_EX_LAYERED | WS_EX_TRANSPARENT` and leaves the other extended styles as they were. When it makes the window layered it calls `SetLayeredWindowAttributes(hWnd, 0, 255, Alpha)`, because a layered window shows nothing until its attributes were set; a window which was already layered keeps its attributes. It returns false and keeps the old style when a call fails (also when SetLayeredWindowAttributes fails, the style is then restored). The style arithmetic is the pure `ExtendedWindowStyleFlags.WithClickThrough(bool)`, with `IsClickThrough()`, `ClickThroughStyles` and `TryGetExtendedWindowStyle(hWnd, out style)` (tells a style of 0 apart from a failure).

## [3.29.0]

### Added
- `Kernel32Api.GetLogicalProcessorInformationEx` in Dapplo.Windows.Kernel32, with the `LogicalProcessorRelationship` values and the `ProcessorRelationshipFlags` (`Smt` = LTP_PC_SMT).
- `ProcessorCores` in Dapplo.Windows.Kernel32: the physical cores of this computer, read once with `GetLogicalProcessorInformationEx(RelationProcessorCore)` and cached. `GetCores()` returns one `ProcessorCore` per physical core (`EfficiencyClass`, `LogicalProcessorCount` counted from the group affinity masks, `Group`, `AffinityMask`, `IsSmt`), `PhysicalCoreCount`, `IsHybrid` (more than one distinct efficiency class) and `PerformanceCoreCount` (the cores with the highest efficiency class, all cores of a non-hybrid CPU). It never throws: when the information can't be retrieved the list is empty and the counts are 0. `ProcessorTopology.FromBuffer` walks the variable-size SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX records by their Size, skips other relationships and stops at a malformed record. Use case: a CPU inference runtime (ONNX Runtime, oneMKL) is faster with one thread per performance core than with one per physical core on a hybrid CPU (an i5-13600K: 1.76 s with 6 threads, 2.21 s with the default of 14).

## [3.28.0]

### Added
- The display configuration API (CCD) in Dapplo.Windows.User32: `DisplayConfigApi` with `GetDisplayConfigBufferSizes`, `QueryDisplayConfig` and `DisplayConfigGetDeviceInfo` for the source name (`DisplayConfigSourceDeviceName`), the target name (`DisplayConfigTargetDeviceName`), the advanced color info (`DisplayConfigAdvancedColorInfo`) and the SDR white level (`DisplayConfigSdrWhiteLevel`), with the path and mode structs, `Luid` and the enums (`VideoOutputTechnology`, `QueryDisplayConfigFlags`, ...). The safe wrappers `TryQueryDisplayConfig` (sizes the arrays, retries when the configuration changed in between), `QueryActivePaths`, `GetSourceGdiDeviceName`, `TryGetTargetName`, `TryGetAdvancedColorInfo` and `TryGetSdrWhiteLevel` return no error codes.
- A stable identity for `DisplayInfo`: `DevicePath` is the device path of the monitor (monitorDevicePath of DISPLAYCONFIG_TARGET_DEVICE_NAME of the path whose source is `DeviceName`), it stays the same after a restart and when the display configuration changes, unlike `DeviceName`, `Index` and `MonitorHandle`. `DisplayInfo.FindByDevicePath(devicePath)` returns the current display of a stored device path, or null. `FriendlyName` (e.g. "DELL S2721DGF", empty when Windows has none) and `ConnectorType` (HDMI, DisplayPort, internal, ..., null without a target) come from the same query. The display configuration is only read on the first use of one of these, once for all displays of `AllDisplayInfos`, so `AllDisplayInfos` is as fast as before. Don't persist the adapter LUID or the target id, a LUID is only unique until the next restart.
- `DisplayInfo.IsAdvancedColorActive`, `DisplayInfo.SdrWhiteLevelInNits` and `DisplayInfo.GetAdvancedColorInfo()`: the advanced color (HDR) state of the monitor, read on every access as it changes without a change of the display configuration. Advanced color is also enabled for an SDR display with automatic color management (`DisplayConfigAdvancedColorInfo.IsWideColorEnforced`).

## [3.27.0]

### Fixed
- `WicImage.Decode` with `applyOrientation: true` and an orientation from 2 to 8 took minutes for a phone photo (142 s for a 3.5 MB JPEG with orientation 6): the `IWICBitmapFlipRotator` was put directly on the decoded frame, it requests the pixels per pixel or column while decoders deliver scanlines, so the JPEG decoder decoded the image again for every column (see the remarks of IWICBitmapFlipRotator). The frame is now decoded once into an `IWICBitmap` (`IWICImagingFactory.CreateBitmapFromSource` with `WICBitmapCacheOnLoad`) and rotated from there. This costs one copy of the image in the decoder's pixel format while it is rotated. Orientation 1 (or none) and `GetFrameInfo` don't buffer.

## [3.26.0]

### Fixed
- `UiAutomationText.ReadVisibleTextAsync` on Chromium / Electron windows: for a short line ("1791", "?", a single letter) Chromium expands the empty range at the end of the line to that same line again, its start lies before the end which was just read. The reader then read that line again until its guard of 5000 lines per visible range, so the snapshot had thousands of copies of one label, was incomplete and took seconds (also for visible ranges outside the clip, which add no text but ran to the guard as well). Lines and words (of a line with a link) are now checked after `ExpandToEnclosingUnit`: when the new unit starts before the end of the previous one, the range moves on by one unit (`Move(unit, 1)`) and is expanded again; when it can't move past the previous unit the visible range is done (not counted as incomplete). This costs two requests per line (a clone of the end and a compare). The verbose log of a read has the line and word steps, the backward expansions and the ranges which stalled.

## [3.25.0]

### Added
- `ShlwapiApi.AssocQueryString` in Dapplo.Windows.Shell32, with the `AssocF` flags and `AssocStr` values, and the safe wrapper `ShlwapiApi.GetAssociationString(AssocStr str, string assoc, string extra = "open", AssocF flags = AssocF.None)`: it asks for the size first and retries with a larger buffer on E_POINTER (it always passes `AssocF.NoTruncate`), and returns null when there is no association.
- `DefaultBrowser` in Dapplo.Windows.Shell32: `Open(target)` and `CreateStartInfo(target)` start the application which handles the https protocol for an address or a local page, instead of ShellExecute of a `.html` file, which starts the application of the `.html` association (which can be an editor). The "open" command of the https protocol is split into program (quoted, or up to the first space) and arguments; a rooted local path becomes a `file:///` address; `"%1"`, `%1` (and `%L`) become the quoted target, but after `--single-argument` (Edge and Chrome register `--single-argument %1`) the target is passed without quotes, because everything after that switch is taken literally and a quoted target is an invalid address; without a placeholder the quoted target is appended. Without a usable command the target is opened with ShellExecute. `CreateStartInfo(command, target)` does the splitting for a given command, `ToAddress(target)` the path conversion, `GetCommand()` returns the command of the https protocol.

## [3.24.0]

### Added
- `FileSaveDialogBuilder.WithSelectedFilter(int index)` and `FileOpenDialogBuilder.WithSelectedFilter(int index)` in Dapplo.Windows.Dialogs: preselect a file type, the 0-based index of the filters in the order they were added (`IFileDialog::SetFileTypeIndex(index + 1)`). An index out of range keeps the first filter, it doesn't throw. Before, the first filter was always selected.
- `FileDialogResult.SelectedFilterIndex`: the 0-based index of the file type the user chose (`IFileDialog::GetFileTypeIndex` after `Show`, read before the dialog is released), -1 after a cancel, when no filters were added and for the folder picker. For the format of a file when the name has no or an unknown extension, the user's choice wins over a guess from the path.
- `FileSaveDialogBuilder.AddFilters(string)` and `FileOpenDialogBuilder.AddFilters(string)`: add the filters of a Windows Forms / WPF style filter text ("Images|*.png;*.jpg|All files|*.*"); a text with an odd number of parts throws an `ArgumentException`, like there.

### Changed
- `ShowDialog()` of the dialog builders (and the `FileDialog` methods) without an owner handle use the active window of the calling thread (`GetActiveWindow`) as owner, like the Windows Forms and WPF dialogs, so the dialog stays in front of the window it was opened from. Only when the thread has no active window (e.g. a console application) the dialog is top-level, as before. `SetDefaultExtension` is still only called when `WithDefaultExtension` was used.

## [3.23.0]

### Changed
- Less garbage and copying on hot paths, the public API is unchanged:
  - Raw input (`RawInputMonitor`, `RawInputApi.TryGetRawInputData`): the WM_INPUT data, which arrives for every mouse move, is read into a buffer on the stack (a pooled one for a large HID report) and parsed without `Marshal.PtrToStructure` and the padding copy. Only the HID reports are still copied into their array.
  - `MouseHook` and `KeyboardHook` read the hook structure directly, `Marshal.PtrToStructure` boxed it on .NET Framework for every event.
  - `SharedMessageWindow` doesn't create a `WindowMessage` for messages nobody listens to.
  - Clipboard: `TryGetAsBytes`, `TryGetAsUnicodeString`, `TryGetAsUtf8String` and `TryGetAsDib` of the clipboard data source read directly from the clipboard memory. Before, the content was copied into a byte array and then copied again (`MemoryStream.ToArray`), for an image of a 4K screen that was twice 33 MB on the large object heap. `GetAsUnicodeString` decodes from the clipboard memory, `SetAsUnicodeString` encodes into it (no copy of the string with the terminator, no byte array). `SetAsStream` reads directly into the clipboard memory on .NET and uses a pooled buffer on .NET Framework, from a `MemoryStream` it copies from its buffer.
  - DIBs: 32 bpp BGRA rows (the usual clipboard format) are decoded with a row copy instead of extracting every channel with its mask, encoding copies rows and only un-premultiplies pixels which aren't opaque.
  - Imaging: the COM stream for WIC passes the native buffers of Read and Write. `System.Runtime.InteropServices.ComTypes.IStream` allocated a new byte array for every call of a decoder or encoder (and a large one on the large object heap). The band buffer to collect the colors for a palette is pooled, the bands are copied without boxing the rectangle and pinning with GCHandles.
  - `User32Api` reads long window texts with pooled buffers, `Kernel32Api.QueryFullProcessImageName` reads into a buffer on the stack first.

### Added
- `RawInputApi.TryParseRawInput(ReadOnlySpan<byte>, ...)`, to parse raw input data without an array.
- Benchmarks for encoding and decoding a DIB.

## [3.22.0]

### Changed
- `UiAutomationText.ReadVisibleTextAsync` is fast on browser pages: Edge with a normal page (about 90 lines) gave nothing within 15 seconds, because the document of a Chromium page was read through its TextPattern word by word, about 8 to 10 requests per word, and Chromium's text ranges take 5 to 30 ms per request. Now an element with a TextPattern is read with one request for its whole subtree (BuildUpdatedCache with TreeScope_Subtree, only the visible elements of the control view, with name, bounds, control type, value, password and offscreen state); when the subtree has Text elements (Chromium, Firefox, Electron and WebView2 expose every run of text as one) the text comes from these elements, the Text elements inside a Hyperlink get its value as link target. Only an element without Text elements inside (an edit field, a WPF RichTextBox, Word) is read through the TextPattern, and that line by line (the text and the rectangles of each line) instead of word by word; lines with a link are still read word by word, so the link's words get the target exactly. When the request for the subtree fails (e.g. it timed out on a huge page) the elements are read level by level as before.
- The words of a run of text (an element, or a line of a TextPattern) get their share of its bounds by characters: an estimate, good for selections and labels. Before, a Text element was one word with the whole name. A run which is higher than one and a half lines wraps: inside a document its line rectangles come from TextPattern.RangeFromChild, else it is cut into bands of a line.

### Added
- `maxDuration` for `UiAutomationText.ReadVisibleTextAsync(windowHandle or IInteropWindow, area, connectionTimeout, transactionTimeout, maxDuration, cancellationToken)`: when it has passed the reading stops and returns the lines read until then, with `IsComplete` false and the new `UiAutomationTextSnapshot.TimedOut` true (also true when a request to the application timed out), instead of losing everything to a cancellation. The content wait for Chromium is limited to it too. The overloads without `maxDuration` remain for binary compatibility.
- Verbose log per read: the time to the first word, the number of UI Automation requests, elements, runs, the documents read from their subtree or through the TextPattern with their times, and the lines (and how many of them word by word). Still no text or link targets.

## [3.21.0]

### Added
- `RemoteDisplayWindow.GetKind(windowHandle or IInteropWindow)` / `IsRemoteDisplay` in Dapplo.Windows: is a window on the local desktop the picture of a session on another machine, and which client draws it (`RemoteDisplayKinds`: `Citrix` for the Citrix Workspace app (wfica32 / CDViewer, seamless windows of the class "Transparent Windows Client"), `RemoteDesktop` for mstsc session and RemoteApp windows and msrdc (Azure Virtual Desktop, Windows App), `Horizon` for vmware-remotemks, `HyperV` for vmconnect, `Vnc` for VNC viewers). Such a window is a bitmap for UI Automation, so its text has to come from OCR. Uses only the executable of the process and the class names of the window and its top-level window; `RemoteDisplayWindow.Classify(processName, className)` has the rules without a window.
- `UiAutomationTextSnapshot.RemoteDisplay` in Dapplo.Windows.Automation: `UiAutomationText.ReadVisibleTextAsync` reads a remote display window once without waiting for the tree, `IsComplete` is then false and `RemoteDisplay` says which client it is.
- Dapplo.Windows.Citrix: `WinFrame.IsIcaSession` (WTSClientProtocolType, falling back to WFGetActiveProtocol because a desktop OS VDA reports ICA sessions to Windows as console), `WinFrame.GetActiveProtocol()` with `SessionProtocols`, `WinFrame.TryQuerySessionInformation<T>`, `WinFrame.DllName`, and `ClientAddress.Address` (`IPAddress`, IPv4 and IPv6).

### Fixed
- Dapplo.Windows.Citrix in a 64-bit process: the WFAPI functions were imported from WFAPI.DLL, but Citrix ships WFAPI64.DLL for 64-bit processes, so `IsAvailable` was false on Citrix for every 64-bit process. The DLL is now chosen by the bitness of the process.
- `WinFrame.GetClientIpAddress()` returned "0.0.0.0" when the query failed, and IPv6 addresses as garbage; it now returns null when the address isn't available or is neither IPv4 nor IPv6, and formats IPv6. `ClientAddress.IpAddress` likewise. `QuerySessionInformation<T>` no longer reads a struct from a buffer which is too small.

## [3.20.0]

### Added
- `UiAutomationText.ReadVisibleTextAsync(windowHandle or IInteropWindow, area, connectionTimeout, transactionTimeout, cancellationToken)` in Dapplo.Windows.Automation: the text a window shows inside `area` (screen pixels, `NativeRect.Empty` for the whole window) as an immutable `UiAutomationTextSnapshot` with `Lines` from top to bottom, each with its `Bounds` and `Words` (`Bounds`, `Text`, `LinkTarget`), for windows whose text should not go through OCR (browsers, Electron, WPF, UWP, Office). Generic, nothing is specific to an application. Elements with a TextPattern are read through it: the visible ranges split into lines and words, each with the bounds UI Automation reports; a word whose middle lies in the text of a hyperlink inside the element (`RangeFromChild`) gets the hyperlink's value (ValuePattern, the URL in a browser) as `LinkTarget`. Elements without TextPattern: Text elements are one word with their name and bounds, Hyperlink elements one word with the name and the value as target, single-line Edit elements one word with their value; these words are grouped into lines by vertical overlap. Password elements are left out with their children (and words of a TextPattern which lie in one), offscreen elements too, everything is clipped to its element, the window and the area. The calls run on an MTA thread, with the connection and transaction timeouts of CUIAutomation8 where available; while nothing is found and the tree looks incomplete (Chromium builds it on the first request) it is read again like `UiAutomationAreas.FindAreasAsync`. `IsComplete` is false when it gave up, a request timed out, a limit was reached (20000 words or elements), the window is gone or UI Automation isn't available. Text and link targets are never logged, `ToString()` of the snapshot types leaves them out.

## [3.19.0]

### Added
- `WicFrameInfo.HasResolution` in Dapplo.Windows.Imaging: true when the file itself stores a resolution, false when `DpiX` / `DpiY` are only the default of the decoder. WIC can't say "unknown", every decoder fills in its own default (96 for a PNG without pHYs, 72 for a WebP without EXIF), so "the file says 72" (macOS screenshots, camera JPEGs) couldn't be told apart from "the file says nothing". Per container: PNG pHYs with the unit meter, JPEG JFIF density in inch or cm or EXIF XResolution, TIFF/DNG XResolution, JPEG XR WIDTH_RESOLUTION, BMP pixels per meter other than 0, GIF/ICO/DDS never, other containers an EXIF IFD with XResolution; a ResolutionUnit of 1 (none) or a pHYs/JFIF unit 0 (aspect ratio only) is no resolution. When the resolution is only in EXIF, `DpiX` / `DpiY` are now the EXIF values: the WIC JPEG decoder reported 96 for a JPEG with only EXIF XResolution 72. It is filled by `GetFrameInfo` and every `Decode` overload from the frame which is open anyway; only PNG (when WIC doesn't expose pHYs), JPEG XR and BMP read a few bytes of the file, the stream position is restored.
- `WicEncodeOptions.Palette` (up to 256 colors as 0xAARRGGBB) and the indexed pixel formats `WicPixelFormats.Format1bppIndexed` .. `Format8bppIndexed`: indexed pixels are encoded with that palette (GIF, PNG, BMP, TIFF), other pixels get the nearest color of the palette and the encoder is asked for an 8 bit indexed format.
- `WicEncodeOptions.Dither`: error diffusion when the pixels are reduced to fewer colors than they have.

### Changed
- GIF without a palette in the options: pixels with at most 256 colors and no partly transparent pixel get exactly these colors as palette, so decoding gives the same pixels; the pixels are mapped to the palette by Dapplo.Windows.Imaging, the WIC format converter picked a neighbor of an exact color. Before, WIC always chose the palette (`IWICPalette::InitializeFromBitmap`), which could change colors; it still does for more colors.

## [3.18.0]

### Added
- New package Dapplo.Windows.Imaging: the Windows Imaging Component (WIC) without WPF, System.Drawing or other pixel libraries, see [Images through WIC](doc/articles/imaging.md).
- `WicCodecs.GetDecoders(refresh)` / `GetEncoders(refresh)`: every codec WIC reports (`IWICImagingFactory::CreateComponentEnumerator`), also the built-in codecs and the packaged (Store) codecs like HEIF/AVIF, WebP, Raw and JPEG XL, which the registry key of the WIC decoder category doesn't list on newer Windows versions. `WicCodecInfo` has the CLSID, container format, vendor, friendly name, author, version, file extensions (lower case with the dot) and MIME types (lower case, without duplicates) and the signing status. A codec which can't be read is skipped and logged.
- `WicImage.Encode`: from memory (pointer and stride, e.g. GDI+ `BitmapData.Scan0`, read without a copy through an own `IWICBitmapSource`) or from a `WicRowProvider` callback (the encoder pulls the rows, e.g. for ImageSharp images which aren't contiguous), into a .NET `Stream`. `WicEncodeOptions` with the container format, `ImageQuality`, `Lossless`, any other encoder option by name (`WicImage.GetEncoderOptions` lists them, unknown options are skipped) and the resolution. WIC converts the pixels when the encoder wants another pixel format, indexed formats (GIF) get a palette from the pixels.
- `WicImage.GetFrameInfo` and `WicImage.Decode` (into memory, into memory supplied once the size is known, or to a `WicRowConsumer` in bands): the first frame, converted to the requested pixel format, optionally with the EXIF orientation applied (`IWICBitmapFlipRotator`).
- `WicCodecNotFoundException` when there is no codec for the container format or the stream (WINCODEC_ERR_COMPONENTNOTFOUND), or the codec can't be initialized (WINCODEC_ERR_COMPONENTINITIALIZEFAILURE), so callers can fall back.
- Metadata through the WIC metadata query language: `WicFrameInfo.Metadata` (`WicMetadata`: every item with its path, `TryGet`, `TryGetRational`, `Orientation`, the ICC `ColorProfile` and the EXIF/XMP/IPTC blocks as `RawBlocks`), and `WicEncodeOptions.Metadata` with a `WicMetadataWriter` (`Set`, `Remove`, `SetColorProfile`, `AddRawBlock`); what an encoder doesn't accept is reported in `WicEncodeResult.MetadataIssues`, never a failure. `WicMetadataPaths` has the paths per container, `WicPixelFormats`, `WicContainerFormats`, `WicMetadataFormats` and `WicVendors` the GUIDs.

## [3.17.0]

### Added
- `User32Api.SystemParametersInfo(SystemParametersInfoActions, uint, out uint, SystemParametersInfoBehaviors)` is public: the overload for reading a UINT (e.g. SPI_GETWHEELSCROLLLINES) or BOOL parameter existed but was private, only its XML documentation was published.
- `User32Api.IsScreenReaderRunning()`: SPI_GETSCREENREADER, true when a screen reader (screen review utility) is running.
- `EnvironmentMonitor.ScreenReaderChanges`: `IObservable<bool>` with the current screen reader flag, then every change reported with WM_SETTINGCHANGE (wParam SPI_SETSCREENREADER). Windows only broadcasts it when the screen reader passes SPIF_UPDATEINIFILE and SPIF_SENDCHANGE: NVDA does when it starts and quits (verified on the CI runner), for Narrator and other screen readers it isn't verified. `EnvironmentMonitor.EnvironmentUpdateEvents` already was the generic stream of all WM_SETTINGCHANGE messages.

## [3.16.0]

### Added
- `CapturedCursor.Trim()` in Dapplo.Windows.Icons: a new CapturedCursor without the transparent border (the cursor canvas is 32x32, 48x48 at 150 % and up to 256x256 with a bigger mouse pointer, the visible arrow only fills a corner). The layers are cropped to the smallest rectangle holding every visible pixel and keep their pixel format: in an alpha cursor a pixel is visible when its alpha is above 0, in a mask cursor everything except mask white (AND = 1) with color black (XOR = 0) is visible, also the pixels which invert the screen (e.g. of the I-beam). `Size` is that rectangle, `HotSpot` moves by its top-left and can end up outside of the layers, even negative, when it sits in a transparent part: drawing at "mouse position minus HotSpot" still puts every pixel where it was. Nothing transparent at the border, or nothing visible, gives a plain `Clone()`. The pixels are read with LockBits, one pass per layer.
- `CursorHelper.TryGetCurrentCursor(out CapturedCursor result, bool trim = false)`: with `trim` the captured cursor is trimmed. The overload without `trim` remains for binary compatibility.

## [3.15.0]

### Added
- Windows stock icons (the shell's own icons for error, warning, information, the UAC shield, folders, drives and more) in any size: `StockIcons.GetIcon<TIcon>(StockIconId id, int size, StockIconFlags extraFlags = 0)` in Dapplo.Windows.Icons returns a `Bitmap` or `Icon` of exactly `size` x `size` pixels with its alpha channel (a `Bitmap` is Format32bppArgb, saved as png it stays transparent), or null when Windows has no icon for the id. It gets the file and index of the icon with SHGetStockIconInfo and extracts it with SHDefExtractIcon in the requested size; every icon handle and bitmap is destroyed before it returns. `StockIconFlags.LinkOverlay` and `Selected` are applied to the extracted icon (Windows only applies them to its own sizes).
- Dapplo.Windows.Shell32: `Shell32Api.SHGetStockIconInfo`, `StockIconInfo` (with `Create()`, which sets the size the call needs), `StockIconId` (all SHSTOCKICONID values of the Windows SDK), `StockIconFlags`, `Shell32Api.SHDefExtractIcon` and `Shell32Api.MakeIconSize(large, small)` for its size argument (large | (small << 16)).
- Note: on .NET 8 and later System.Drawing has its own `StockIconId`; a file with `using System.Drawing;` needs an alias such as `using StockIconId = Dapplo.Windows.Shell32.Enums.StockIconId;`.

## [3.14.x]

### Fixed
- `UiAutomationScroller.FindScrollableAreas` with a content wait gave up too early for a freshly started Edge (Greenshot: no area for the page right after the capture started, found a moment later). Measured with a cold Edge on the CI runner: for Chromium's render widget window (`Chrome_RenderWidgetHostHWND`) the page document has the window's bounds and is merged into the window's own element, which has no children before the tree is built, and that element was never checked; for the top-level window the search itself made Chromium build the tree, so the check right after a search which found nothing already saw a complete tree. Now the window's own element without content counts as incomplete for Chromium's render widget window (other windows without children, like a button or a custom drawn control, are complete and don't wait), and a tree which looks complete after a search which found nothing is searched once more. The check reads 8 levels instead of 4 (pages in browsers with more panes are deeper; elements smaller than a quarter of the window are left out with their children, so the read stays cheap).

## [3.14.0]

### Added
- `UiAutomationScroller.FindScrollableAreas(windowHandle or IInteropWindow, horizontal, timeout, includeScrollBarAreas, contentWait, cancellationToken)`: Chromium based browsers and Electron apps build their accessibility tree only when a UI Automation client first asks, so the first search after the browser started or a page loaded found no area for the page (in Greenshot the scroll indication was missing on the first capture). When the search finds nothing and a shallow read of the control view shows an element without content covering at least a quarter of the window (the check of `UiAutomationAreas.FindAreasAsync`), it searches again with a pause of a quarter of a second, until an area is found, the tree is complete or `contentWait` has passed (null uses `UiAutomationAreas.DefaultContentWait`, 3 seconds; `TimeSpan.Zero` searches once); the last result is returned. All attempts use one UI Automation object, the token is checked during every pause and before every search. A window with nothing to scroll and a complete tree never waits. The existing overloads search once, as before.

## [3.13.x]

### Fixed
- `UiAutomationAreas.FindAreasAsync` with a tree which stays incomplete: at the end of `contentWait` a rest below a millisecond didn't pause (`WaitHandle.WaitOne(TimeSpan)` truncates to whole milliseconds), so the tree was read several times in a row until the wait was over. The last pause is now rounded up to a whole millisecond. The `ReadUntilComplete_StaysEmpty_StopsAfterTheWaitWithTheLastResult` test found it on the net48 CI run (11 reads instead of at most 8).

## [3.13.0]

All packages at their latest versions, a build without warnings, and a fix for Start/End/Reset with the mouse wheel in WPF.

### Changed
- Dependencies: System.Reactive 7.0.0 (from 6.1.0; Dapplo.Windows uses no UI framework specific Rx APIs), System.Drawing.Common and System.Resources.Extensions 10.0.12, Nerdbank.GitVersioning 3.10.94.
- Tests: xunit.v3 4.0.2 as `xunit.v3.mtp-off` (xunit.v3 4 includes Microsoft.Testing.Platform v2, which no longer runs through the VSTest mode of `dotnet test` on the .NET 10 SDK; the mtp-off variant keeps `dotnet test` with filters, trx and coverlet, and the Visual Studio Test Explorer via xunit.runner.visualstudio 4.0.0), xunit.analyzers 2.2.0, Xunit.StaFact 4.0.24, Microsoft.NET.Test.Sdk 18.10.1, coverlet.msbuild 10.0.1. `[assembly: Parallelization(Mode = ParallelMode.None, MaxThreads = 1)]` (namespace `Xunit.v3`) replaces the `CollectionBehavior` parallelization settings which xunit.v3 4 made obsolete, xunit.runner.json uses `"parallelMode": "none"`.
- The build has no warnings anymore (xUnit analyzer findings in the tests, the obsolete `Form.OnClosing` in the samples, coverlet couldn't resolve System.Drawing.Common while instrumenting).

### Fixed
- `UiAutomationScroller` in `UiAutomationScrollModes.MouseWheel`: `Start()`, `End()` and `Reset()` stopped far before the target in WPF (e.g. at 14 % for `End()`). A WPF ScrollViewer scrolls one notch per wheel message whatever the delta is, so a wheel input with several notches moved only one; several notches are now sent as that many wheel messages in one input, applications which use the delta end up at the same position.

## [3.12.0]

Small efficiency and API fixes, found while reviewing 3.11.2 for Greenshot.

### Added
- `ToForegroundAsync(cancellationToken)`: the token is checked at the start and while waiting for a minimized window to restore (`OperationCanceledException`). It still returns a `ValueTask`, most calls complete without waiting or allocating. The wait is measured with a `Stopwatch` instead of `DateTime.UtcNow`. After a wait the foreground switch runs on a thread-pool thread (as before), `AttachThreadInput` works from there.

### Changed
- `IsVisibleApplicationWindow` and `IsVisiblePopup` check cheapest first: `IsWindowVisible`, then the class name of the ignored classes (`GetClassName`), then the cloak check (`DwmGetWindowAttribute`). Most top-level windows are invisible, so an enumeration no longer asks the class name of every top-level window, only of the visible ones. The cloak check was already only made for windows with `WS_VISIBLE`, it is now also skipped for visible windows with an ignored class (e.g. `Progman`). The cached `IsVisible` keeps its meaning (visible and not cloaked).
- `GetParent` uses the style of a cached `WindowInfo` instead of reading `GWL_STYLE` again (unless `forceUpdate`); `IsVisibleApplicationWindow` and `IsVisiblePopup` read the info right before.
- `User32Api.GetText` and `GetInternalText` read captions up to 255 characters into a buffer on the stack, only longer captions allocate a buffer. The full length is still supported.

## [3.11.0]

### Added
- `UiAutomationAreas.FindAreasAsync(…, contentWait, cancellationToken)`: while the tree still has a large area without content, it is read again with a pause of a quarter of a second between the attempts, until the tree is complete or `contentWait` has passed (null uses the new `UiAutomationAreas.DefaultContentWait`, 3 seconds; `TimeSpan.Zero` reads only once); the last result is returned. Before, the tree was read a second time only once, after half a second, which wasn't enough for Edge with Gmail right after Edge started. The condition is unchanged since 3.10.5, a complete tree never waits. The cancellation token is checked during every pause and before every request; each attempt is logged at verbose level. The overloads without `contentWait` remain for binary compatibility.

## [3.10.x]

### Fixed
- `UiAutomationAreas.FindAreasAsync` read the tree a second time (after half a second) on every call for windows with a large area whose children were all left out (smaller than `minimumSize`, or clipped away), e.g. Gmail in Edge. Only an element without content now counts as content which isn't there yet: no children which aren't offscreen, only children with an empty rectangle, or children with its own rectangle (merged) which have no content themselves. Children which were left out because they are too small or clipped away are content.

## [3.10.0]

### Added
- New in Dapplo.Windows.Automation: `UiAutomationAreas.FindAreasAsync(windowHandle or IInteropWindow, maxDepth = 3, minimumSize = 0, timeout, cancellationToken)` reads the UI Automation element tree (control view) of a window as immutable `UiAutomationArea`s (`Bounds`, `ControlType`, `Name`, `Children`) on a background (MTA) thread. It reads level by level (`FindAllBuildCache` with `TreeScope_Children`, only the children which aren't offscreen), so `maxDepth` limits the work; `maxDepth` counts the levels of the result after merging, and the token is checked before every request. For snapping a region selection to the parts of windows without child windows (web pages, Electron, WPF and UWP apps, ribbons): offscreen and empty elements are left out, elements below `minimumSize` with their children, rectangles are clipped to their parent, and an element with its parent's rectangle is replaced by its children. When an area whose children were read has nothing visible inside and covers a quarter of the window (Chromium builds its accessibility tree on the first request, the first answer has only the frame), the tree is read once more after half a second. The UI Automation timeouts are set to `timeout` (default 2 seconds). Measured with Edge: the content of a page starts at `maxDepth: 4`.
- `UiAutomationArea.GetAreasAt(point)`: the areas containing a point, deepest first, the top-most sibling wins on overlap; pure geometry on the snapshot.

### Fixed
- `ToForegroundAsync` returned early when the window was already the foreground window, before restoring it: a minimized window which is the foreground window stayed minimized. A minimized window is now restored first.

## [3.9.0]

Read large bitmaps from the clipboard with fewer full-size copies.

### Added
- `DibImage.TryReadInfo(ReadOnlySpan<byte> dib, long maxPixelCount, out int width, out int height, out bool hasAlpha)`: validates the header exactly like `TryDecode` and tells the size and whether the decoded image would have alpha (for 32 bpp from the alpha values of the pixels), without decoding or allocating the pixels.
- `DibImage.TryDecode(ReadOnlySpan<byte> dib, long maxPixelCount, Span<byte> destination, int destinationStride)`: decodes into memory of the caller (e.g. a locked bitmap), the same top-down BGRA32 pixels with straight alpha as `DibImage.Pixels`; false for invalid data or a destination which is too small. The padding of a larger stride is not written.

### Changed
- The read-only `MemoryStream`s of `ClipboardSnapshot.TryGetStream` and of `DataObjectReader` are publicly visible, so `MemoryStream.TryGetBuffer` returns their array without a copy (still not writable; don't change the buffer, it is the snapshot's data).
- The DIB decoder is split into header parsing and decoding into a span; `DibImage.TryDecode(byte[] ...)` uses it, its results are unchanged. The palette and the check for repeated masks no longer allocate.

## [3.8.0]

Found while replacing Greenshot's `WindowDetails` with `IInteropWindow`, `InteropWindowQuery` and `WindowsEnumerator`.

### Changed
- **`GetVisibleApplicationWindows`, `IsVisibleApplicationWindow` and `IsVisiblePopup` now include Chromium based browsers** (Chrome, Edge, Brave and other windows which render with DirectComposition): windows with `WS_EX_NOREDIRECTIONBITMAP` were rejected, so they were also missing from `GetLinkedWindows`.
- **`GetVisibleApplicationWindows`, `IsVisibleApplicationWindow` and `IsVisiblePopup` now exclude cloaked windows** (on another virtual desktop, suspended UWP apps): they use `IsVisible()` (`IsWindowVisible` and not cloaked) instead of only the `WS_VISIBLE` style.
- `IsVisibleApplicationWindow` and `IsVisiblePopup` check `IsVisible()` right after the ignored classes, before `GetInfo()`: most top-level windows are invisible and are rejected without the DWM, `IsZoomed` and `FindWindowEx` calls.
- `GetInfo()` skips the DWM extended frame bounds and the `IsApp()` / `IsMaximized()` checks for child windows (`WS_CHILD`), DWM only answers for top-level windows; child windows are still clipped to their parents.
- `IconExtensions.GetIconForWindowHandle` (and so `GetIcon`) reads the class icon when `WM_GETICON` returns no icon, not only when the message fails: windows which never got `WM_SETICON` got the icon of the executable instead of their class icon. The order is unchanged, the preferred size first.

### Added
- `includeMinimized` for `IsVisibleApplicationWindow` and `GetVisibleApplicationWindows`, e.g. for a "capture this window" menu which restores the window first. The overloads without it are kept for binary compatibility.
- `GetChildren(forceUpdate, allLevels)`: with `allLevels` the whole tree below the window is filled from one `EnumChildWindows`, with `Children` (empty for leaf windows), `Parent` and `ParentWindow` of every window, instead of one enumeration per level.
- `FindChildAt(point)`: the deepest visible child window at a screen point, on the cached tree and `GetInfo()` values (works on a snapshot, e.g. under a full-screen overlay).

## [3.7.0]

### Added
- `ClipboardContents.AddDib(ReadOnlyMemory<byte> bgra32, width, height, stride, premultipliedAlpha, formats)`: CF_DIBV5 / CF_DIB are encoded directly into the clipboard memory when the contents are placed, without the two intermediate arrays (about 33 MB each for a 4K screenshot). Keep the memory valid and unchanged until the contents are placed, as with `AddStream`; the arguments are checked when it is called. An `AddDib(byte[] ...)` overload keeps existing calls with a byte array unambiguous and eager.

### Changed
- `IClipboardAccessToken.SetAsDib` encodes directly into the clipboard memory instead of building the DIBs as byte arrays first. The output is unchanged.

## [3.6.x]

### Fixed
- `UiAutomationScroller.Start()` / `End()` of a scroll bar fallback didn't scroll the Visual Studio editor at all and returned true: setting the scroll bar's RangeValue moves only the scroll bar there (the editor follows the scroll bar's Scroll events, not its value), and the value read back is the scroll bar's own. After setting the value, one wheel notch towards the target now confirms it: at the start / end nothing moves, else the control puts its real position on the scroll bar and the rest is done with the wheel. `Reset()` of a scroll bar fallback uses the wheel only.

## [3.6.0]

Fixes for the scroll bar fallback of `UiAutomationScroller`, found with Greenshot's scrolling capture of the Visual Studio Output pane.

### Changed
- The area of a control without a `ScrollPattern` leaves out its scroll bar: `ViewportBounds` of a `IsScrollBarFallback` scroller and the scroll bar areas of `FindScrollableAreas` are the parent's bounds minus the scroll bar when it lies at an edge (right / left for a vertical one, bottom / top for a horizontal one), and minus a scroll bar of the other orientation at an edge (in `FindScrollableAreas` from the same search, for the scroller one more search when it is created). A scroll bar elsewhere leaves the bounds as they are; `ScrollPattern` elements are unchanged.

### Fixed
- `Start()` / `End()` in `MouseWheel` mode stopped after 100 pages and could return true far from the start or end. With a known position they now wheel several pages per input (independent of `StepFraction`; more notches when one input didn't move a thumb) until the start / end is reached or the position stops moving, limited by the remaining percentage, and return false when it wasn't reached. `Reset()` does the same for the initial position. A writable scroll bar RangeValue is still set first, and only trusted when the position read back got there. The large increments of a `ScrollPattern` without `SetScrollPercent` have a limit from the remaining percentage as well. Without a known position the behaviour is unchanged (true only when `IsAtStart` / `IsAtEnd` already is). A thumb tells the position to a pixel, on long content that is a lot of content: when the thumb says the start / end is reached, `Start()` / `End()` wheel about two thumb pixels further.

## [3.5.0]

Scroll controls which have no UI Automation `ScrollPattern` but expose their scroll bar, like the Visual Studio editor.

### Added
- `UiAutomationScroller.FromPoint` / `FromWindow` fall back to the first element with a visible child scroll bar element in the direction when no element has a `ScrollPattern`. Such a scroller has `IsScrollBarFallback` true and scrolls with the mouse wheel (`ScrollMode` is `MouseWheel`, setting `ScrollPattern` throws `InvalidOperationException`); its `ViewportBounds` is the control including the scroll bar. The position comes from the scroll bar's RangeValue (`Value` / `Minimum` / `Maximum`, `LargeChange` for the visible part; `Start()`, `End()` and `Reset()` set the value when writable), else from its thumb between the line buttons. Without either, `IsPositionKnown` is false: `IsAtStart` / `IsAtEnd` come only from a disabled line button while the other one is enabled, a step is one wheel notch, `Start()` / `End()` / `Reset()` return false, and the caller detects the end itself.
- `UiAutomationScroller.FindScrollableAreas` also returns the parent of every visible scroll bar element in the direction (in the same search, one extra call per scroll bar); duplicates are returned once and an outer area comes before the areas inside it. `FindScrollableAreas(handle, horizontal, timeout, includeScrollBarAreas: false)` returns the `ScrollPattern` elements only.
- `UiAutomationScroller.IsScrollBarFallback` and `IsPositionKnown`.

### Changed
- `UiAutomationScroller.FromPoint` and `FindScrollableAreas` can now return areas they didn't find before (controls with a scroll bar but no `ScrollPattern`); an element with a `ScrollPattern` still wins in `FromPoint` and `FromWindow`.

## [3.4.0]

Find the scrollable areas inside a window, for a scrolling capture which lets the user pick one.

### Added
- `UiAutomationScroller.FindScrollableAreas(windowHandle or IInteropWindow, horizontal, timeout)`: the screen bounds of the window element and every descendant which can scroll in that direction, in tree order, without hit testing on the screen (works while another window covers it). One `FindAll` with a cache request for `BoundingRectangle` and `IsOffscreen`; empty, offscreen and duplicate rectangles are left out; an empty list, never `null`. The call blocks, run it on a background thread; the UI Automation connection and transaction timeouts are set to `timeout` (default `UiAutomationScroller.DefaultFindTimeout`, 2 seconds, Windows 8 and later).
- Interop: `IUIAutomation.CreateCacheRequest`, `IUIAutomationCacheRequest`, `IUIAutomationElement.FindAllBuildCache` and the cached `BoundingRectangle` / `IsOffscreen`, `IUIAutomationElementArray`, `IUIAutomation2` timeouts.

## [3.3.0]

Everything Greenshot needs for a scrolling capture: scroll part of a page, wheel at the right spot, and scroll windows which draw their own scroll bars.

### Added
- `WindowScroller.StepFraction` (greater than 0, at most 1, default 1.0 = a page as before): `Next()` / `Previous()` scroll part of a page, so the frames of a scrolling capture overlap. `AbsoluteWindowMessage` moves by `max(1, PageSize * fraction)` (clamped), `WindowsMessage` sends `SB_LINEDOWN` / `SB_LINEUP` until the position moved by that many scroll units, checked after every message so windows which scroll in pixels work too (1.0 still sends `SB_PAGEDOWN`), `MouseWheel` scales `WheelDelta` by the fraction rounded to whole notches (`UseFractionalWheelDelta` for exact deltas), `KeyboardPageUpDown` ignores it. Helpers: `ScaleWheelDelta`, `CalculateLineSteps`, `CalculateStepPosition`. `End()` / `Start()` in `MouseWheel` mode still use full pages.
- `WindowScroller.WheelLocation` (default: the middle of `ScrollingWindow` as before) and `RestoreCursorAfterWheel` (default off): the cursor, which the system needs at the wheel location, is moved back in the same `SendInput` call.
- `WindowScroller.ViewportBounds`: the client area of the scrolling window in screen coordinates.
- `IScroller` (`IsAtStart`, `IsAtEnd`, `StepFraction`, `ViewportBounds`, `Start`, `End`, `Next`, `Previous`, `Reset`), implemented by `WindowScroller` and `UiAutomationScroller`, so a caller tries `GetWindowScroller()` first and falls back to UI Automation with one code path.
- New package **Dapplo.Windows.Automation** with `UiAutomationScroller`: scrolls Chromium / Electron, Firefox, WPF, WinUI, Office and the Explorer file list via the UI Automation `ScrollPattern`, using the native UI Automation COM API (no WPF dependency on `net10.0-windows`). `FromPoint(point, horizontal)` walks up from the element under the point to the first scrollable one, `FromWindow(window, horizontal)`; `ViewportBounds`, `ScrollPercent`, `VisibleFraction`, `IsAtStart` / `IsAtEnd` with `PercentTolerance`; `SetScrollPercent` with a fallback to `Scroll` increments; a `MouseWheel` mode for controls which report the pattern but ignore it; `IsAvailable` / `Refresh()` when the element is gone. Use it from a background thread, not from the UI thread which owns the target window.
- `MouseInputGenerator.MoveMouseHorizontalWheel`, `MouseInput.MoveMouseHorizontalWheel` and `MouseInputGenerator.MoveMouseWheelAt(delta, location, restoreCursor, horizontal)`.
- CI reports failed tests as annotations, so they are visible in the pull request.

### Fixed
- `WindowScroller` in `MouseWheel` mode sends horizontal wheel input (`MOUSEEVENTF_HWHEEL`) for a horizontal scroll bar; it sent vertical wheel input.

## [3.2.0]

What Greenshot still had to do itself around the clipboard moves into Dapplo.Windows.Clipboard, so every application gets it right.

### Added
- The name of the application which keeps the clipboard open: `ClipboardAccessDeniedException.BlockingProcessName` and, for a token from `Access()` / `AccessAsync()` which couldn't open the clipboard, `token.GetBlockingProcessName()` (new `ClipboardAccessTokenExtensions`). It's the file name of the executable (e.g. `notepad.exe`, via QueryFullProcessImageName, so also for elevated processes), else the process name, else the window title; `null` when unknown. It's determined once when opening fails, together with the exception message. For your own `IClipboardAccessToken` implementations the extension determines it from `BlockingProcessId` / `BlockingWindow`, the interface is unchanged.
- A size limit for DIB decoding: `DibImage.TryDecode(dib, maxPixelCount, out image)` and `TryGetAsDib(maxPixelCount, out image)`. The pixel count (width * |height|) is checked from the header before anything is allocated, overflow-safe for every header value; the default is `DibImage.DefaultMaxPixelCount`, 64 megapixels (256 MiB of BGRA32 pixels).
- `DibImage.TryDecode` also reads DIBs with a BITMAPCOREHEADER (16-bit width and height, RGBTRIPLE palette, 1, 4, 8 and 24 bpp).
- Text from sources without synthesized formats: for CF_UNICODETEXT, `GetAsUnicodeString()` / `TryGetAsUnicodeString()` fall back to CF_TEXT, decoded with the code page of CF_LOCALE (else the ANSI code page), and then to CF_OEMTEXT with the OEM code page, up to the first NUL, e.g. for a `DataObjectReader` of a drop which only has CF_TEXT. The open clipboard, `ClipboardSnapshot` and `ClipboardNative.GetOleDataObject()` behave as before.
- Virtual files from the clipboard in one call: `ClipboardSnapshot.TryUseVirtualFiles(use, out result, maxDataSize)` takes the OLE data object only when the snapshot has a file group descriptor, the thread is STA and the clipboard didn't change since the snapshot, lets `use` read the files and releases the data object again (the files can't be read after `use` returned). `HasVirtualFiles()` for every `IClipboardDataSource`, `ClipboardNative.HasVirtualFiles()` without opening the clipboard, and `DataObjectReader.DefaultMaxDataSize`.
- `ClipboardNative.AvailableFormats(preferred, max)`: the first `max` formats of `preferred` which are available, in that order, without opening the clipboard, so a snapshot only reads (and makes the source render) what is needed.

### Fixed
- `SharedMessageWindow` crashed the process when its non-default AppDomain was unloaded (.NET Framework, e.g. vstest / xunit test hosts, 0xE0434352 or 0xC000041D): only `ProcessExit` was handled, so the CLR aborted the window thread in `GetMessage` and the `ThreadAbortException` escaped through the window procedure, a user32 callback. The window is now also shut down on `AppDomain.DomainUnload` (only subscribed in a non-default AppDomain), with `ProcessExitShutdownTimeout`; `IsProcessExiting` is `true` from then on and the window is not created again. Nothing changes on .NET (Core).
- On .NET Framework the window procedure runs in a finally block, so a thread abort which still arrives (the shutdown timed out) is raised in the message loop, not inside the user32 callback, and the loop ends; after a timed out shutdown on DomainUnload `WM_CLOSE` is posted.

### Changed
- **Behaviour change:** `DibImage.TryDecode(dib, out image)` and `TryGetAsDib(out image)` return `false` for bitmaps with more than 64 megapixels; the internal limit was 256 megapixels. Pass a larger `maxPixelCount` to decode them.
- The message of `ClipboardAccessDeniedException` names the executable of the blocking application (e.g. `notepad.exe` instead of `notepad`), also when it's thrown by `ThrowWhenNoAccess()` of a token, which only named the window and process ID before.

## [3.1.0]

The clipboard package becomes a complete, async-friendly replacement for WinForms/OLE clipboard code, without System.Drawing, WinForms or WPF in its API.

### Added
- `ClipboardNative.UseAsync(work)` and `UseAsync<T>(work)` with `ClipboardAccessOptions` (owner, retries, retry interval, lock timeout): wait asynchronously until the clipboard can be opened, then open it, run the work and close it again synchronously on one thread, so an opened clipboard can never end up on another thread. The work runs on the context of the caller; an async lambda is a compile error and work returning a `Task` throws.
- `ClipboardNative.ReadSnapshotAsync(formats, [maxBytesPerFormat])` and `clipboard.ReadSnapshot(...)`: copy clipboard formats into a `ClipboardSnapshot` in one short session, so decoding or uploading never happens while the clipboard is open. `null` reads every global-memory format (handle formats like `CF_BITMAP`, `CF_ENHMETAFILE`, `CF_PALETTE` are skipped); `SkippedFormats`, `SequenceNumber`, `OwnerHandle`, `GetSize` and `ToContents()` (restore the clipboard).
- `IClipboardDataSource` (`Formats`, `HasFormat`, `TryGetStream`), implemented by `ClipboardSnapshot` and by `clipboard.AsDataSource()` for the open clipboard, with the extensions `GetAsUnicodeString`, `TryGetAsUtf8String`, `GetAsBytes` / `TryGetAsBytes` and `GetFileNames` (Unicode and ANSI `DROPFILES`), so one piece of code reads every source.
- Who blocks the clipboard: `ClipboardNative.OpenClipboardWindow` (`GetOpenClipboardWindow`), and `BlockingWindow` / `BlockingProcessId` on the access token and on `ClipboardAccessDeniedException` when opening failed. The exception also has `IsOpenTimeout` / `IsLockTimeout`, and its message names the blocking process.
- CF_HTML: `ClipboardHtml.Create` / `TryParse`, `AddHtml` / `SetAsHtml` and `TryGetAsHtml` (any `IClipboardDataSource`) with correct UTF-8 byte offsets, `SourceURL`, `Fragment` and `FullHtml`. Offsets which don't match the `StartFragment` / `EndFragment` comments (producers which count characters) fall back to the comments; version 1.0 without context (`StartHTML:-1`) is supported.
- CF_DIB / CF_DIBV5 without System.Drawing: `DibImage` (top-down BGRA32, straight alpha, `HasAlpha`), `DibImage.TryDecode` / `CreateDibV5` / `CreateDib`, `AddDib` / `SetAsDib` (`DibFormats`) and `TryGetAsDib`. Reads BITMAPINFOHEADER / V4 / V5, BI_RGB 1-32 bpp and BI_BITFIELDS 16/32 bpp, bottom-up and top-down, and masks repeated after a V5 header (Greenshot's byte-reversed ones included).
- `TryGetEnhancedMetafileBits`: CF_ENHMETAFILE as EMF bytes.
- `SetDelayedRenderedContent(format, Func<Stream>)`: delayed rendering for the current content without a registration, dropped on `WM_DESTROYCLIPBOARD`, rendered at exit with `WM_RENDERALLFORMATS`.
- `DataObjectReader` for OLE data objects (`System.Runtime.InteropServices.ComTypes.IDataObject`, e.g. from drag and drop): `TryGetStream(format, index, out stream)` with `lindex` support for `TYMED_HGLOBAL` and `TYMED_ISTREAM`, and `GetVirtualFiles()` which parses `FileGroupDescriptorW` (and the ANSI `FileGroupDescriptor`) into `VirtualFile` (name, size, attributes, times, lazy `OpenContent()` from `FileContents`). It's an `IClipboardDataSource`, so all read helpers work on it. Hardened against hostile sources: `MaxDataSize` (default 512 MiB) for HGLOBAL and IStream data, streams which fail or report impossible read counts return `false`, format enumeration is bounded, and `VirtualFile.SafeFileName` strips paths, invalid characters and device names.
- `ClipboardNative.GetOleDataObject()` (OleGetClipboard): needs an STA thread with OLE initialized, retries while another application has the clipboard open and then throws a `ClipboardAccessDeniedException` naming the blocking window.

### Changed
- **Behaviour change:** using a clipboard access token on another thread than the one which opened the clipboard throws an `InvalidOperationException` (was `ClipboardAccessDeniedException`), and disposing it there throws an `InvalidOperationException` instead of failing to close the clipboard silently, which left the clipboard open for every application. The token stays valid and can still be disposed on the owner thread.
- The clipboard documentation states the threading rules: any thread, no STA; never await while the clipboard is open; prefer `UseAsync`.
- New tests cover `AccessAsync` when it has to retry, with and without a `SynchronizationContext`: the token is usable after the await and disposing it closes the clipboard. `AccessAsync` stays supported.
- **Breaking** for your own implementations of `IClipboardAccessToken` (the library's tokens are internal): the interface has the new `BlockingWindow` and `BlockingProcessId` properties.

## [3.0.3]

### Fixed
- Enlarged colour cursors with an alpha channel ("Make mouse pointer bigger") are rendered by `DrawIconEx` at the requested size instead of scaling up the 32x32 pixels, which looked blurry.

### Changed
- Every merge to `master` is released after approval of the `NuGet` environment; no tags need to be created by hand.

## [3.0.0] - 2026-09-30

### Changed
- **Breaking:** the Windows message types are unambiguous: `WindowMessage` lives in `Dapplo.Windows.Messages` and is also what the Forms/WPF `WinProcMessages()` and `DpiHandler` use (`WindowMessageInfo` is gone); `WindowsMessage` is now `RegisteredWindowMessages` (`Register`, `GetName`); `Dapplo.Windows.Messages.Enumerations` is now `.Enums`; `Msg.wParam` / `lParam` are `WParam` / `LParam`.
- **Breaking:** the Forms `WinProcFormsMessages()` is renamed to `WinProcMessages()`, the same name as in WPF.
- **Breaking:** `IsTopLevel` / `GetTopLevelWindows` / `IsPopup` are renamed to `IsVisibleApplicationWindow` / `GetVisibleApplicationWindows` / `IsVisiblePopup`, after what they check (no parent, visible, has a title, not a tool window, not minimized, …); owned windows are accepted.
- **Breaking:** consistent WinMm names: `PlayResource`, `PlayFile`, `PlayWave(byte[])`, `PlayWave(IntPtr, SoundSettings)` and `PlaySystemSound` all return `bool`; `PlayResource` no longer plays the default sound for a missing resource.
- **Breaking:** `RmShutdownType` is a `[Flags]` enum with `Graceful`, `Force` and `OnlyRegistered`.
- **Breaking:** `DrawIconExFlags` moved to `Dapplo.Windows.Icons.Enums`; misspellings fixed: `GdiExtensions.AreRectangleCornersVisible`, `CieXyzTriple`; `SystemStateApi.CloseHandle` is removed.
- **Breaking:** `KeyCombinationHandler.TriggerOnKeyUp` is replaced by `TriggerMode` (`KeyDown`, `FirstKeyUp`, `AllKeysUp`).
- **Breaking:** `InteropWindowQuery.GetTopWindows()` / `GetTopWindows(parent)` take a snapshot with `EnumWindows` / `EnumChildWindows` and return `IReadOnlyList<IInteropWindow>`, so they can no longer skip, repeat or loop over windows when the Z-order changes during the walk. `GetVisibleApplicationWindows()` takes its snapshot when called.
- **Breaking:** `GetChildren()` returns the direct children in Z-order; `GetZOrderedChildren()`, `HasZOrderedChildren`, `InteropWindowRetrieveSettings.ZOrderedChildren` and `CacheAllChildZorder` are removed.
- **Breaking:** the clipboard `Set*` methods throw `InvalidOperationException` when the content belongs to another window (you forgot `ClearContents`), instead of mixing your formats into another application's content.
- **Breaking:** once the process is exiting and the shared window is gone, using `SharedMessageWindow` throws `ObjectDisposedException`.
- **Breaking:** the file and folder dialogs throw `InvalidOperationException` on a non-STA thread instead of failing inside COM.
- `KeyCombinationHandler` and `KeySequenceHandler` ignore VK_PACKET events, so typed text never interrupts a combination or sequence.
- **Breaking:** targets are `net480` and `net10.0-windows` only; `netstandard2.0` and `net8.0-windows` are dropped (F-11).
- **Breaking:** the core packages no longer depend on WinForms or WPF. WinForms helpers moved to the new **Dapplo.Windows.Forms** package, WPF helpers to the new **Dapplo.Windows.Wpf** package, under the `Dapplo.Windows.Forms.*` / `Dapplo.Windows.Wpf.*` namespaces (F-05, F-12).
- **Breaking:** conversions between the native structs and WPF types are extension methods (`ToRect()`, `ToNativeRect()`, `ToSize()`, `ToInt32Rect()`, …) in Dapplo.Windows.Wpf.
- **Breaking:** `WinProcListener` (now in Dapplo.Windows.Forms) takes a `WinProcHook` delegate instead of the WPF `HwndSourceHook`.
- **Breaking:** `InteropWindowExtensions.PrintWindow()` returns a `Bitmap`; `PrintWindowAsBitmapSource()` is in Dapplo.Windows.Wpf.
- **Breaking:** icon helpers support `Icon` and `Bitmap` only and throw `NotSupportedException` for other types instead of returning null; use `ToBitmapSource()` from Dapplo.Windows.Wpf.
- **Breaking:** `DwmApi.ColorizationColor` returns a `System.Drawing.Color` (the WPF `Color` version and the duplicate `ColorizationDrawingColor` / `ColorizationSystemDrawingColor` are gone); convert with `ToMediaColor()` from Dapplo.Windows.Wpf. It returns white instead of throwing when the registry value isn't a DWORD.
- **Breaking:** `BitmapScaleHandler.AddTarget(Button / ToolStripItem)` moved to Dapplo.Windows.Forms extension methods; the core has `AddTargetAction`.
- **Breaking:** `Parent` / `HasParent` / `GetParent()` mean the real parent (child windows only, `GetAncestor(GA_PARENT)`), never the owner; new `Owner` / `HasOwner` / `GetOwner()` and `InteropWindowRetrieveSettings.Owner`. `GetInfo(autoCorrect)` no longer crops owned dialogs to their owner (A-06).
- **Breaking:** `GetChildren()` returns direct children only; new `GetDescendants()` returns all descendants (A-14).
- **Breaking:** `SafeCurrentInputDesktopHandle` is replaced by `SafeDesktopHandle.OpenInputDesktop()` and `ThreadDesktopScope.SwitchToInputDesktop()` (A-18).
- **Breaking:** `TrySendMessage(hWnd, msg, wParam, lParam, out result, timeout)`; `AttachThreadInput` takes and returns `bool`; `MapWindowPoints` has `ref NativePoint`, `ref NativeRect` and `NativePoint[]` overloads; `FillRect` returns `bool`; `DisplayInfo.Index` is `int` (A-22, A-36, A-41, A-48).
- **Breaking:** `DesktopAccessRight.GENERIC_ALL` is the real 0x10000000 (the old value is `DESKTOP_ALL_SPECIFIC`); `ObjectStates.STATE_SYSTEM_VALID` is 0x7FFFFFFF (A-30, A-38).
- **Breaking:** `InteropWindow` conversions to and from `IntPtr` are explicit and `Equals` is symmetric; `InteropWindowQuery.IgnoreClasses` is read-only (use `AddIgnoreClass` / `RemoveIgnoreClass`); `WinEventInfo` is a readonly struct with 32-bit fields; `WndClassEx.LpfnWndProc` is a function pointer; the sync window enumerators return `IReadOnlyList` (A-39, A-42, A-43, A-46, A-47).
- **Breaking:** the `IInteropWindow` icon extensions (`GetIcon`, `GetIconFromWindow`, `GetAppLogo`) moved from Dapplo.Windows.Icons to the Dapplo.Windows package (same namespace); `IconHelper.GetAppLogo<T>` takes the executable path (F-28).
- **Breaking:** `Win32.GetHResult` returns `HResult` and maps success to `S_OK`; `ColorSpace` profile values are corrected and the rendering intent is the new `ColorSpaceIntent` enum; `BitfieldColorMask` has the correct layout (`Rgb888`, `Rgb565`, `Rgb555` presets) (C-29, C-30, C-31).
- **Breaking:** `IsEmpty` of the rectangle and size structs is true for zero or negative width or height, like Win32 `IsRectEmpty` (C-35).
- **Breaking:** `Bgra32.AlphaBlend` uses Porter-Duff "over" for non-opaque targets; new `AlphaBlendPremultiplied`, `ToPremultiplied`, `ToStraight` (C-12).
- **Breaking:** `DpiAwareForm` no longer swallows WM_DPICHANGED: WinForms' own Per Monitor v2 scaling and `Form.DpiChanged` run; without it only the window bounds follow the suggested rectangle (D-21). The WPF `AttachDpiHandler` no longer double-scales (D-22).
- **Breaking:** DPI scaling rounds instead of truncating; `DpiHandler.Dpi` is 96 until known, see `IsDpiKnown` (D-32).
- **Breaking:** `Kernel32Api.GlobalSize` returns `UIntPtr`; `PackageInfo.IsRunningOnUwp` is renamed to `HasPackageIdentity`; `Ole32Api.ClassIdFromProgId` returns `Guid?`; `IOleCommandTarget` takes `IntPtr pguidCmdGroup`; `ComWrapper` no longer force-releases the RCW (D-28, D-30, D-36, D-37, D-38).
- **Breaking:** `MonitorDpiType` and `WindowsProductTypes` are no longer `[Flags]` (D-39).
- **Breaking:** clipboard `GetAsStream` / `TryGetAsStream` return a copy of the data that stays valid after the token is disposed (D-34).
- **Breaking:** the Restart Manager types moved from Kernel32 to Dapplo.Windows.InstallerManager (`RestartManagerApi`, `Enums`, `Structs`), with readable field names (`AppName`, `ProcessId`, `IsRestartable`, …); the duplicate Kernel32 `RestartManager` is removed (F-38).
- **Breaking:** `InstallerRestartManager.Shutdown()` defaults to the new `RmShutdownType.Graceful`; forcing is opt-in (E-16).
- **Breaking:** `Shell32Api.ExtractIconEx` takes `IntPtr[]` arrays (new `CountIcons`); `AppBarData.lParam` is pointer-sized; `Shell32Api.TaskbarPosition` is replaced by `TryGetTaskbarPosition` (new `GetTaskbarState`) (E-19, E-26).
- **Breaking:** Citrix `EventMask` is a 32-bit enum, `SessionTime` exposes UTC `DateTime?` (E-15, E-23); `Advapi32Api.CurrentSessionId` is renamed to `CurrentLogonSid` (E-27); `WaitableTimer` APIs use `SafeWaitHandle` (E-28).
- **Breaking:** fixed typos in public names: `WinFrame.IsAvailabe` → `IsAvailable`, `ClientLatency.Avarage` → `Average`, `Derivation` → `Deviation`, `UserInfo.Domainname` / `Username` → `DomainName` / `UserName`, `AppBarStates.AllwaysOnTop` → `AlwaysOnTop`, `AppBarMessages.SetAutohideAppBar` → `SetAutoHideAppBar`, `DwmWindowAttributes.NcrenderingPolicy` → `NcRenderingPolicy`, `TransitionsForcedisabled` → `TransitionsForceDisabled` (E-33, F-35).
- **Breaking:** Input and Messages enums lost their duplicate-value aliases and misspellings: `VirtualKeyCode.Snapshot` → `PrintScreen`, `Hangul` → `Kana`, `Kanji` → `Hanja`; `MouseButtonStates.Button*` aliases removed, `Buttonx1Up` → `ButtonX1Up`; `LowerIntegretyInjected` → `LowerIntegrityInjected`; `WM_KEYFIRST` / `WM_KEYLAST` / `WM_MOUSEFIRST` removed (B-32).
- **Breaking:** `KeyboardHookExtensions.Where(handler)` rejects a handler already used by another active subscription; use the new `Where(() => handler)` factory overload for observables subscribed more than once (B-33).
- **Breaking:** all assemblies are strong-named for every target framework and configuration (F-26).
- **Breaking:** removed `ApplicationRestartManager.MaxCommandLineLength` (use `RestartMaxCmdLine`), `PowerBroadcastEvent` values that can't arrive, and undocumented DWM ordinals (`DwmpStartOrStopFlip3D`, `GetSharedSurface`, `UpdateWindowShared`) (E-31, E-35, E-36).
- Debug builds no longer enable checked arithmetic, so Debug and Release behave the same (F-25, F-37).
- The documentation, README and wiki use the real API, list every package with its dependencies, and every code sample is compiled in `Dapplo.Windows.Example.DocSamples`; the package project URL points to the documentation site (F-03, F-17, B-29, D-42, F-33).
- Every package contains a README; builds are deterministic and use `ContinuousIntegrationBuild` on CI; unnecessary dependencies (Dapplo.Log in Advapi32, Microsoft.SourceLink.GitHub) are gone and no empty `.dll.config` is shipped (F-27, F-29, F-30).
- `DpiHandler.HandleWindowMessages`, `HandleContextMenuMessages` and `MessageHandler` are public, so other UI frameworks can feed messages to a `DpiHandler`.
- `User32Api.GetCursorLocation()` falls back to `GetCursorPos` instead of WinForms `Cursor.Position`.
- Packages are published to NuGet only from version tags (`v*`), each with a GitHub Release built from this changelog; other builds are prereleases. The API reference is generated again with docfx as a dotnet tool, and the wiki mirror removes deleted pages (F-02, F-07, F-16, F-19).
- The tests also run on .NET Framework 4.8, and CI runs only the non-interactive tests (F-10). `global.json` is in the repository root.
- **Breaking:** `InteropWindowExtensions.Fill()` now respects `ForceUpdate`, `AutoCorrectValues` and `Maximized`. Before, it always re-read every value, always auto-corrected and always queried the maximized state, so caching never worked (A-02).
- **Breaking:** `WindowScroller.ScrollWheelLinesFromRegistry` is replaced by `WindowScroller.ScrollWheelLines`, read with `SystemParametersInfo(SPI_GETWHEELSCROLLLINES)`; the wheel delta is calculated by the new `WindowScroller.CalculateWheelDelta` (A-17).
- **Breaking:** removed `NativeRectExtensions.Intersect2`, which returned wrong results; use `Intersect` (C-05).
- **Breaking:** corrected `ProcessAccessRights.QueryLimitedInformation` (0x1000) and `All` (0x1FFFFF), and added `CreateProcess`, `SetQuota` and `SuspendResume` (D-12).
- **Breaking:** `WinMm.PlayWave(byte[])` (was `Play(byte[])`) copies the wave data to unmanaged memory that stays alive until the next `PlayWave` or `StopPlaying()`, and returns `bool` (E-04).
- **Breaking:** `HResult` is a signed `int` enum. `Failed()`, `Succeeded()` and `ThrowOnFailure()` now detect failures; before, every HRESULT counted as success, so failure branches that never ran now run (C-01).
- **Breaking:** `IconInfo` / `IconInfoEx` expose the bitmaps as non-owning `IntPtr` properties (`ColorBitmap`, `BitmaskBitmap`); take ownership once with `TakeBitmaps()` or free them with `DeleteBitmaps()`. Every property read used to create a new owning SafeHandle, so the same HBITMAPs were deleted several times (C-02).
- **Breaking:** `NativeSizeTypeConverter` writes and reads `Width,Height`; it used to swap them (C-06).
- **Breaking:** `IsDockedToLeftOf` / `IsDockedToRightOf` treat flush rectangles (`Right == Left`, exclusive Right) as docked instead of requiring a 1-pixel gap (C-13).
- **Breaking:** `HasOverlap` returns false for rectangles that only touch and true when one contains the other, the same as `IntersectsWith` (C-14).
- **Breaking:** `WindowsVersion` uses `RtlGetVersion`, so it reports the real OS version without an application manifest. `IsWindowsVista` and `IsWindows10` now mean exactly that version; use the `…OrLater` properties (C-17).
- **Breaking:** `NativeSize` / `NativeSizeFloat.CompareTo` order by ascending area; it was reversed (C-23).
- **Breaking:** lossy float-to-int conversions of the `Native*` structs are explicit. Points floor, sizes round up, and rectangles become the containing integer rectangle (C-24).
- **Breaking:** `MonitorFrom` values match winuser.h (`DefaultToNull = 0`, `DefaultToPrimary = 1`, `DefaultToNearest = 2`) and the enum is no longer `[Flags]`; "nearest" lookups used to return NULL (A-01).
- **Breaking:** `SysColorIndexes.Color3Dface` is 15 (A-09).
- **Breaking:** `ScrollBarInfo.ThumbTop` / `ThumbBottom` were swapped; `ThumbSize` (really the arrow-button size) is renamed to `LineButtonSize` (A-10).
- **Breaking:** WPARAM, LPARAM and LRESULT are pointer-sized in every `User32Api.SendMessage` overload; the `int` overload is removed (A-20).
- **Breaking:** `DpiAwarenessContext` is a pointer-sized struct instead of an `int` enum, so the DPI-context APIs work on x64. Compare contexts with `NativeDpiMethods.AreDpiAwarenessContextsEqual` (D-07).
- **Breaking:** `IDispatch` has a correct vtable on every target and `GetTypeInfo` returns `ComTypes.ITypeInfo`; the unusable `IUnknown` interface is removed (D-11).
- **Breaking:** `NativeDpiMethods.GetWindowDpiHostingBehavior` takes the window handle it requires (D-13).
- **Breaking:** `DialogDpiChangeBehaviors.DisableControlRelayout` is 4 (D-14).
- **Breaking:** `NativeDpiMethods.EnableNonClientDpiScaling` returns `bool` instead of `HResult` (D-15).
- **Breaking:** `WindowMessage` is a sealed class, so `Handled` and `Result` set by a subscriber reach Windows. `Result` is `nint` (signed LRESULT) and `WndProc` returns `nint` (B-01).
- **Breaking:** `SharedMessageWindow` is created on first use and lives for the whole process. `Handle` blocks until the window exists and never returns 0; new `Invoke`, `IsWindowThread` and `SubscriberErrors`. `Listen(onSetup, onTeardown)` runs both callbacks on the window thread (B-02, B-16, B-17, D-02).
- **Breaking:** `EndSessionMessage` is a class in `Dapplo.Windows.AppRestartManager` that answers WM_QUERYENDSESSION through `CanEndSession` / `Veto(reason)`. `ListenForEndSession()` takes no callbacks and works for every subscriber (E-01, E-02, E-03).
- **Breaking:** `ApplicationRestartManager.WasRestartRequested(string restartArgument)` checks the argument you registered (E-17).
- **Breaking:** `KeyboardHook` and `MouseHook` are static classes whose hooks run on their own message-loop thread; subscribers are called on that thread. New `SubscriberErrors`, `KeyboardEventsNonBlocking` and `MouseEventsNonBlocking` (B-06, B-09).
- **Breaking:** new pseudo key `VirtualKeyCode.Win` matches either Windows key in key combinations; `"win"` parses to it; `KeyboardHookEventArgs.IsModifier` is computed from `Key` (B-22).
- **Breaking:** `RawHID` is the 8-byte header only; HID reports are in `RawInputEventArgs.HidData`, read with `RawInputApi.TryGetRawInputData` (B-08).
- **Breaking:** clipboard delayed rendering uses `ClipboardNative.RegisterDelayedRenderer(format, renderer)`; `OnRenderFormat` is removed. WM_RENDERFORMAT is answered on the window thread without opening the clipboard, WM_RENDERALLFORMATS checks ownership first (D-06).
- **Breaking:** `ClipboardNative.OnUpdate` no longer opens the clipboard; `ClipboardUpdateInformation.Create()` has no hWnd parameter and every subscriber gets the current state first (D-04).
- **Breaking:** `AccessAsync()` opens the clipboard on the thread that continues after the `await`; a token used on another thread reports no access. Cancelling throws `OperationCanceledException` (D-03).
- **Breaking:** `SetCloudClipboardOptions(bool? canIncludeInHistory, bool? canUploadToCloud, bool excludeFromMonitoring)` places only the options you pass; `SetExcludeClipboardContentFromMonitorProcessing` is replaced by `ExcludeFromMonitorProcessing()` (D-05).
- **Breaking:** `SystemStateApi.PreventSleep()` / `PreventSystemSleep()` return a disposable `SleepBlocker` (a power request that works across threads); `AllowSleep()` is removed (E-13).
- `WinEventHook`, raw input and session-notification registrations happen on the SharedMessageWindow thread, so events arrive there (A-12, B-02, B-11).
- `RawInputMonitor` and `RawInputDeviceMonitor` are available for netstandard2.0 too (B-31).
- In the key-up trigger modes (`TriggerMode.FirstKeyUp` / `AllKeysUp`), key events are never marked as handled, so `IsPassThrough` has no effect there (B-05).
- Tests that send input, replace the clipboard or write to the registry are tagged `Category=Interactive` and are excluded from default runs (F-06).

### Added
- `WinMm.PlayFile(string path)` plays a WAV file asynchronously and returns false when the file doesn't exist.
- `KeyboardInputGenerator.TypeText(string)` types text as Unicode characters (KEYEVENTF_UNICODE), whatever the keyboard layout; line breaks become Enter, `\t` becomes Tab, other control characters are skipped. `KeyboardInput.ForText`, `ForUnicodeKeyDown` and `ForUnicodeKeyUp` build the input.
- `KeyboardState` with `IsDown`, `IsAnyDown`, `IsDownForCurrentThread` and `IsToggled`.
- `TriggerMode.AllKeysUp`: a `KeyCombinationHandler` can fire once all keys of the combination are released; another key pressed in between cancels it.
- `KeyboardHookEventArgs.IsPacket`, `PacketCharacter` and `Packet(char, bool)` for VK_PACKET (Unicode) events.
- `ClipboardContents` builder with `ClipboardNative.ReplaceContents` / `ReplaceContentsAsync`, `IClipboardAccessToken.ReplaceContents` (always clears first, all or nothing) and `AddToCurrentContents` (only while we own the content).
- `SharedMessageWindow.Shutdown(timeout)`, `IsProcessExiting` and `ProcessExitShutdownTimeout`; the window is destroyed automatically on process exit.
- `WindowHandles` with `HWND_TOP`, `HWND_BOTTOM`, `HWND_TOPMOST`, `HWND_NOTOPMOST`, `HWND_MESSAGE` and `HWND_BROADCAST`.
- `User32Api.PostMessage` / `PostThreadMessage` and `IInteropWindow.PostMessage(...)`.
- `tools/build-runner`: a local build and test runner driven by request files.
- `User32Api.GetWheelScrollLines()`, `User32Api.MaxWindowTextLength`, `WindowScroller.MaxMouseWheelSteps`, `WindowScroller.WheelDeltaPerNotch`.
- `MouseInput.NormalizeCoordinate()` and `KeyboardInput.IsExtendedKey()`.
- `DwmApi.DwmSetWindowAttribute` overload taking `ref uint`.
- `NativePointFloatTypeConverter`, `NativeRectFloat.GetContainingIntegerBounds`, `IconInfoEx.IsMonochrome`, `Gdi32Api.GetObject(IntPtr, …)`.
- `NativeDpiMethods.AreDpiAwarenessContextsEqual`, `GetWindowDpiAwarenessContext`, `SetDialogDpiChangeBehavior`, `GetDialogDpiChangeBehavior`, `DpiAwarenessContext.UnawareGdiScaled`.
- `DpiCalculator.ScaleWithDpi` / `UnscaleWithDpi` overloads for `NativePointFloat`.
- `WindowScroller.CreateScrollWParam`.
- `ClipboardNative.RegisterDelayedRenderer`, `HasFormat(StandardClipboardFormats)`.
- `RawInputApi.TryGetRawInputData`, `TryParseRawInput`, `GetRegisteredDevices`; `KeyCombinationHandler.KeyStateVerifier`.
- Keyboard hook args: `ScanCode`, `IsExtended`, `IsFromKeyboardHook`; mouse hook args: `MouseData`, `WheelDelta`, `XButton`, `Flags`, `IsInjectedByProcess`, `IsInjectedByLowerIntegrityLevelProcess`, `TimeStamp`.
- `WindowsSessionListener.IsRegistered` and `RegistrationFailed`; `DevBroadcastDeviceInterface.TryGetDevBroadcastPort` / `TryGetDevBroadcastHandle`; `PowerManagementApi.EnableShutdownPrivilege()`.

### Fixed
- CI collects code coverage only on .NET 10 and runs the .NET Framework 4.8 tests without coverlet, whose version 8 injects a `System.Runtime 8.0` reference that breaks every instrumented call on .NET Framework.
- `KeyHelper.VirtualKeyCodeFromString` still parses the removed alias names `Snapshot`, `Hangul`, `Hangeul` and `Kanji`, so hotkeys stored by 2.x keep working.
- Delayed-rendered clipboard formats survive process exit: the shared window is destroyed on exit, so Windows sends WM_RENDERALLFORMATS.
- The children of the desktop window no longer get the desktop as parent, so `IsVisibleApplicationWindow()` is correct for them.
- Window information: `GetCaption` works for the calling thread's own windows without deadlocks (A-11); `GetTopWindows` no longer yields handle 0 (A-13); `GetInfo` no longer overwrites `Children` as a side effect (A-15); `GetText` no longer truncates at 259 characters (A-21); `GetAppLauncher`, `AppVisible` and `IsLauncherVisible` give correct answers (A-23..A-25); `MonitorInfoEx.DeviceName` stays in its buffer (A-26); `GetVisibleLocation` returns the working-area origin (A-32); `InstalledSoftware()` reads both registry views and HKCU (A-33); `GetInfo` doesn't cache failures (A-34); `ToForegroundAsync` really waits for the restore (A-22); WPF `GetHandle()` works before the window is shown (A-45).
- `PrintWindow` crops to the visible bounds instead of shifting the capture and uses `PW_RENDERFULLCONTENT` on Windows 8.1+, so DirectComposition, Chromium and UWP content is no longer black (A-16, A-27).
- `ToBitmapSource` keeps the alpha channel (A-28, C-25).
- Cursor capture: `TryGetCurrentCursor` returns a `Size` / `HotSpot` that match the captured layers at every DPI and pointer size; drawing respects the Graphics transform, handles non-square and premultiplied cursors, and no longer leaks handles on errors (C-10, C-11, C-12, C-34).
- `SafeWindowDcHandle.FromWindowClientArea` returns a client-area DC (C-15); GDI SafeHandles no longer touch finalized objects (C-26).
- DIB header factories compute correct image sizes, pixel offsets and file sizes (C-19); the ICO/CUR writer scales images above 256 pixels instead of truncating them (C-20); `ExtractVistaIcon` returns a Bitmap that outlives the stream (C-21); the app logo lookup finds scaled logos (C-33); `GetIcon` no longer leaks `Process` objects (C-36).
- The GDI+ blur works again on .NET 10 (C-22).
- `NativeRect.Union(NativeRect.Empty)` no longer includes (0,0) (C-27); `Transform(Matrix)` uses all four corners, so rotation and mirroring work (C-28); float struct equality is consistent with `GetHashCode` and reflexive for NaN (C-32).
- `DpiHandler` keeps working after a WinForms handle recreate (D-20); `BitmapScaleHandler` no longer leaks bitmaps or touches UI from its finalizer (D-23).
- `GetProcessPath` returns correct paths for more processes and long paths (D-25); `PreventDllHijacking` handles non-ANSI paths and reports failures (D-29); `PackageInfo.CurrentPackageFullName` is correct (D-30); Restart Manager callbacks no longer unbalance the stack on x86 (D-31).
- The EmbeddedBrowser registers the real executable name and keeps page scripts running after a script error (E-30).
- File open, save and folder dialogs keep the default options and no longer change the current directory (E-08).
- `DwmApi.IsDwmEnabled` is true on every Windows 8+; `IsWindowCloaked` reads a DWORD; added `DwmWindowAttributes.SystemBackdropType` (E-20, E-21).
- Citrix `ClientDisplay.ColorDepth` maps high values correctly (E-22).
- `InstallerRestartManager` retries when the process list grows, ends leaked sessions and keeps callbacks alive (E-29).
- `WinMm.PlayResource` plays WAVE resources from the given module (E-34); `SetLastError` usage matches the native APIs (A-40, E-32).
- The InstallerExample finds the FormsExample for any build configuration; the WpfExample only swallows PrintScreen while active (F-34).
- `dotnet pack` of a single project no longer fails on the missing icon; package release notes point to this changelog (F-09).
- Benchmarks target the runtimes the project builds for (F-04); FormsExample embeds its app.manifest, so the DPI demos run Per Monitor v2 (F-18).
- Reading a window's text (`GetTextFromWindow`, `GetText()`, `Fill()`) no longer crashes the process with a StackOverflowException when a control holds a very large text; texts over 1M characters are truncated (A-03).
- Getting a window's text or title-bar info no longer blocks forever on a hung application; it times out after 500 ms (A-04).
- `WindowScroller.End()` and `Start()` in MouseWheel mode can no longer loop forever; they stop when the position stops changing or after `MaxMouseWheelSteps`, and only return true when the end or start was reached (A-05).
- A wheel-lines setting of 0 or "one page" no longer causes a DivideByZeroException, a negative or a zero wheel delta (A-17).
- Mouse moves and clicks at a given location land on the right pixel, including on monitors left of or above the primary one (B-03).
- `LastInputTimeSpan`, `LastInputDateTime`, `KeyboardHookEventArgs.EventTime` and `Msg.Time` are correct after 24.9 days of uptime and when the tick count wraps (B-04).
- A `KeyCombinationHandler` that triggers on key-up fires, and no longer swallows the key-up, which left a stuck key (B-05, F-01).
- Injected arrow, navigation, right Ctrl/Alt, Windows and media keys are sent as extended keys, so they are no longer seen as numpad keys or the left modifier (B-15).
- `KeyboardInputGenerator.KeyCombinationPress` releases keys in reverse order.
- Input generation no longer throws an OverflowException in Debug builds after 24.9 days of uptime (B-28).
- `IconHelper` methods that return an `Icon` return an icon that owns its own copy of the handle, instead of one wrapping a destroyed HICON (C-03).
- `NativePoint.Offset`, `NativePointFloat.Offset` and `NativeRectFloat.Offset` no longer reset X or Y to 0 when that offset is omitted (C-04).
- `HResult.E_ACCESSDENIED` has the correct value `0x80070005` (C-07).
- `NativeIconMethods.GetIconInfoEx(SafeIconHandle, ...)` calls the Unicode export that matches the `IconInfoEx` layout (C-08).
- Loading a cursor from a path with non-ANSI characters works (C-09).
- Setting `BitmapV4Header.GammaGreen` / `BitmapV5Header.GammaGreen` no longer overwrites `GammaRed` (C-18).
- The clipboard no longer stays locked for the rest of the process after an open timeout, a cancellation or an exception in `ClipboardNative.Access()` / `AccessAsync()` (D-01).
- Disposing a clipboard access token more than once no longer closes the clipboard again or breaks the lock (D-26).
- `Kernel32Api.LoadLibrary` works; it passed an ANSI string to `LoadLibraryW` (D-10).
- `DpiApi.GetSystemParametersInfo` / `GetSystemParametersInfoForWindow` work for NONCLIENTMETRICS and ICONMETRICS (D-24).
- `DwmApi.GetWindowCornerPreference` / `SetWindowCornerPreference` no longer throw on Windows 11 (E-05).
- Citrix detection reads the connect state correctly on x64 (E-06).
- `WinMm.PlaySystemSound` plays the requested system sound (E-09).
- `PowerManagementApi.SetSuspendState` reports failure correctly (E-18).
- `ApplicationRestartManager.ListenForEndSession` answers WM_QUERYENDSESSION with TRUE/FALSE; it answered S_OK (0), which blocks shutdown (E-01, part of it: the reply reaches Windows only after the message pipeline fix in pass 3).
- Type converters write with the invariant culture, so negative values round-trip under cultures such as sv-SE; float converters accept exponent notation (C-16).
- Converting a non-normalised rectangle to a WPF `Rect` no longer throws (C-24).
- User32 imports that handle text always call the Unicode (W) entry points; `SendMessage`, `Get/SetWindowLong(Ptr)` and `GetClassLongPtr` used to resolve to the ANSI versions (A-07).
- `SetWindowStyle` / `SetExtendedWindowStyle` no longer throw an OverflowException in 32-bit processes or Debug builds for styles such as `WS_POPUP` (A-08).
- `WindowScroller` scrolls scroll-bar controls (`ScrollBarTypes.Control`) and no longer overflows for positions above 32767 on 32-bit (A-20).
- Creating a `DpiAwareForm` or `DpiHandler`, or calling `AttachDpiHandler`, no longer leaves the UI thread in Per Monitor v2 awareness (D-08).
- `NativeDpiMethods.EnableDpiAware` falls back to Per Monitor v1 and `SetProcessDpiAwareness`, and returns whether the process is actually DPI aware (D-09).
- `DpiHandler.TryEnableNonClientDpiScaling` reports failures and no longer throws on Windows 10 before 1607 (D-15).
- An exception in a SharedMessageWindow, keyboard-hook or mouse-hook subscriber no longer crashes the process; it is published on `SubscriberErrors` (B-06).
- Disposing a `Window.WinProcMessages()` subscription no longer destroys the WPF window (B-07).
- `WinProcListener` returns the handling hook's result to Windows; the Forms `WinProcMessages()` survives handle recreation and completes when the control is disposed (B-10, B-18).
- `WinProcHandler` no longer recreates its window during disposal (B-25); `MessageLoop.ProcessMessages` throws on a `GetMessage` error (B-26).
- Raw-input monitors register when you subscribe and unregister when you dispose, and no longer overwrite each other's registrations (B-02, B-13); `RawInputDeviceMonitor` no longer throws for unknown devices (B-12).
- F10 and the Alt key-up no longer report a phantom Alt (B-14); lock-key state is not flipped by auto-repeat (B-23).
- `KeyHelper` display names are correct for extended keys and no longer throw for numpad * and / (B-19).
- A `KeySequenceHandler` resets after a wrong combination regardless of the order in which its keys are released; before, releasing the modifier last left the sequence stuck on the failed stage.
- Key combinations no longer stay blocked after a missed key-up (B-20); after a `KeySequenceHandler` timeout the first press restarts the sequence (B-21).
- The clipboard is no longer left with partial data or leaked memory after a failed write (D-16); format-name caches are thread-safe and case-insensitive (D-17); `GetAsUnicodeString` has no trailing garbage (D-18); `GetFileNames` supports long paths (D-19); read errors are reported correctly (D-27); `SetAsStream` honours `size` (D-35).
- `WindowsSessionListener` no longer crashes when `WTSRegisterSessionNotification` fails early at logon; it retries (B-11).
- Device notification events can be used after `ObserveOn` and have full-length names (E-07, E-25); `DisplayName` is fixed (E-10); `DeviceInterfaceClass.Keyboard` / `BluetoothLeDevice` GUIDs are correct (E-11); `DevBroadcastHandle` has the native layout (E-24).
- `PowerManagementApi.Shutdown()` / `Restart()` work for normal desktop apps, `Shutdown` powers off, and the event log records a planned shutdown (E-14).
- `RegistryMonitor` no longer fires phantom notifications and reports the real error (E-12).
- `WinEventHook` works when subscribed from any thread, unhooks reliably and traces subscriber exceptions (A-12).
- `DisplayInfo.AllDisplayInfos` never returns null and follows display, work-area and DPI changes (A-19).
- `DpiHandler.ScaleWithCurrentDpi(NativePointFloat)` / `UnscaleWithCurrentDpi(NativePointFloat)` no longer round to integers, and unscaling no longer scales.
