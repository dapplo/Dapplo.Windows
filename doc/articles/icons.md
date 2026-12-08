# Icons and cursors

**Dapplo.Windows.Icons** extracts icons from files and the shell, writes ICO and CUR files, and captures the mouse
cursor, for example to draw it into a screenshot. The icon of a window is in the main package, see
[Window management](window-management.md#screenshots-icons-and-scrolling).

```powershell
dotnet add package Dapplo.Windows.Icons
```

Namespaces used on this page: `Dapplo.Windows.Icons`, `Dapplo.Windows.Icons.Enums`, `Dapplo.Windows.Common.Structs`,
`Dapplo.Windows.User32`.

The generic methods (`<TIcon>`) return `System.Drawing.Icon` or `Bitmap`; other types throw a
`NotSupportedException`. For WPF convert the result with `ToBitmapSource()` from Dapplo.Windows.Wpf. Returned icons own
their handle, dispose them.

## Extracting icons

<!-- sample: IconSamples.ExtractIcons -->
```csharp
// The first icon of an executable or DLL, TIcon is Icon or Bitmap
using var notepadIcon = IconHelper.ExtractAssociatedIcon<Icon>(@"C:\Windows\notepad.exe");

// How many icons a file has, and one of them in the small size
int count = IconHelper.CountAssociatedIcons(@"C:\Windows\System32\shell32.dll");
using var smallIcon = IconHelper.ExtractAssociatedIcon<Bitmap>(@"C:\Windows\System32\shell32.dll", index: 3, useLargeIcon: false);

// The icon Explorer shows for a file type, the file doesn't need to exist
using var pdfIcon = IconHelper.GetFileExtensionIcon<Bitmap>("document.pdf", IconSize.Large, linkOverlay: false);

// The folder icon
using var folderIcon = IconHelper.GetFolderIcon<Icon>(IconSize.Small, FolderIconType.Closed);
```

`IconHelper.GetAppLogo<Bitmap>(exePath)` reads the logo of a store (UWP / MSIX) app from its AppxManifest, and
`IconHelper.LoadIconWithScaleDown` / `LoadIconWithSystemMetrics` load icon resources at a size.

The sizes of the system:

<!-- sample: IconSamples.SystemIconSizes -->
```csharp
// The icon sizes of the system, they depend on the DPI of the process
Size small = new Size(IconHelper.GetSmallIconWidth(), IconHelper.GetSmallIconHeight());
Size standard = new Size(IconHelper.GetStandardIconWidth(), IconHelper.GetStandardIconHeight());
```

## Stock icons

The shell's own icons, the stock icons (error, warning, information, the UAC shield, folders, drives and about 90 more,
`Dapplo.Windows.Shell32.Enums.StockIconId`), in any size with `StockIcons.GetIcon<TIcon>(id, size)`. Windows picks the
best image of the icon for the size, the result is exactly `size` x `size` pixels and keeps its alpha channel, so a
`Bitmap` (Format32bppArgb) saved as png stays transparent. It returns `null` when Windows has no icon for the id.
`StockIconFlags.LinkOverlay` adds the shortcut arrow and `StockIconFlags.Selected` blends the icon with the highlight
color, as the shell does. All icon handles are destroyed before the method returns.

On .NET 8 and later System.Drawing has its own `StockIconId` (for `SystemIcons.GetStockIcon`), so a file with
`using System.Drawing;` needs an alias, `using StockIconId = Dapplo.Windows.Shell32.Enums.StockIconId;`.

<!-- sample: IconSamples.StockIcons -->
```csharp
// The shield for a button which needs administrator rights, in the small icon size
elevateButton.Image = StockIcons.GetIcon<Bitmap>(StockIconId.Shield, 16);
elevateButton.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;

// The error icon as the big image of a toast, with its alpha channel: saved as png it stays transparent
using var error = StockIcons.GetIcon<Bitmap>(StockIconId.Error, 96);
error?.Save("error.png", ImageFormat.Png);

// null when Windows has no icon for the id; Icon works as well, and the shortcut overlay can be added
using var folderLink = StockIcons.GetIcon<Icon>(StockIconId.Folder, 48, StockIconFlags.LinkOverlay);
```

The raw API is in Dapplo.Windows.Shell32: `Shell32Api.SHGetStockIconInfo` with a `StockIconInfo` from
`StockIconInfo.Create()` (the structure needs its size, without it the call fails with E_INVALIDARG) gives the file and
index of a stock icon, and `Shell32Api.SHDefExtractIcon` extracts an icon from a file in any size. Its size argument
holds two sizes, large | (small << 16); `Shell32Api.MakeIconSize(96, 16)` builds it.

## Writing ICO files

`IconFileWriter.WriteIconFile` writes one ICO with an image per size. Every image is stored as PNG, which Windows Vista
and later read; images larger than 256 x 256 are scaled down to fit.

<!-- sample: IconSamples.WriteIconFile -->
```csharp
// One image per size. Every image is stored as PNG (Windows Vista and later), larger than 256x256 is scaled down.
var images = new List<Image>();
foreach (var size in new[] { 16, 32, 48, 256 })
{
    var bitmap = new Bitmap(size, size);
    using (var graphics = Graphics.FromImage(bitmap))
    {
        graphics.Clear(Color.Transparent);
        graphics.FillEllipse(Brushes.SteelBlue, 0, 0, size - 1, size - 1);
    }
    images.Add(bitmap);
}

IconFileWriter.WriteIconFile("app.ico", images);

// Or into a stream
using (var stream = new MemoryStream())
{
    IconFileWriter.WriteIconFile(stream, images);
}

images.ForEach(image => image.Dispose());
```

## Writing CUR files

A cursor also needs the hot spot, the pixel which "clicks":

<!-- sample: IconSamples.WriteCursorFile -->
```csharp
using var cursorImage = new Bitmap(32, 32);
using (var graphics = Graphics.FromImage(cursorImage))
{
    graphics.DrawLine(Pens.Black, 16, 0, 16, 31);
    graphics.DrawLine(Pens.Black, 0, 16, 31, 16);
}

// The hot spot is the pixel which "clicks", here the center of the cross
IconFileWriter.WriteCursorFile("cross.cur", new[] { ((Image)cursorImage, new Point(16, 16)) });
```

## Capturing the mouse cursor

`CursorHelper.TryGetCurrentCursor` captures the current cursor with its color and mask layers, its `Size` and its
`HotSpot`, also for large pointer sizes and high DPI. `DrawCursorOnBitmap` / `DrawCursorOnGraphics` draw it; the
position is the top-left of the cursor image, so subtract the hot spot to draw it at the mouse position.

<!-- sample: IconSamples.CaptureCursor -->
```csharp
// Capture the current mouse cursor (also high DPI and animated system cursors, the current frame)
if (CursorHelper.TryGetCurrentCursor(out var cursor))
{
    using (cursor)
    {
        // Draw it into a screenshot: the position is the top-left of the cursor image, so subtract the hot spot
        var mouse = User32Api.GetCursorLocation();
        var position = new NativePoint(mouse.X - cursor.HotSpot.X - screenshotLocation.X, mouse.Y - cursor.HotSpot.Y - screenshotLocation.Y);
        CursorHelper.DrawCursorOnBitmap(screenshot, cursor, position);
    }
}
```

The layers have the size of the cursor canvas: 32x32, 48x48 at 150 % and up to 256x256 with "Make mouse pointer
bigger", while the visible arrow only fills a corner of it. `TryGetCurrentCursor(out cursor, trim: true)`, or
`cursor.Trim()` on a cursor you already have, removes the transparent border: the layers are cropped to the smallest
rectangle holding every visible pixel (alpha above 0; for a mask cursor everything except mask white with color black,
so the inverting pixels of e.g. the I-beam stay), `Size` is that rectangle and `HotSpot` moves with it. The hot spot can
then be outside of the layers, even negative, when it sits in a transparent part; drawing at "mouse position minus
HotSpot" still puts every pixel where it was. `Trim()` returns a new instance, the caller disposes both.

<!-- sample: IconSamples.TrimCursor -->
```csharp
// Without the transparent border: the layers only hold the visible cursor (the canvas is up to 256x256, the arrow fills a corner)
if (CursorHelper.TryGetCurrentCursor(out var cursor, trim: true))
{
    using (cursor)
    {
        // The bounds of the cursor on the screen, e.g. to check if it is on a capture
        var mouse = User32Api.GetCursorLocation();
        var bounds = new NativeRect(mouse.X - cursor.HotSpot.X, mouse.Y - cursor.HotSpot.Y, cursor.Size.Width, cursor.Size.Height);
    }
}

// Or trim a cursor you already have, the result is a new instance: dispose both
if (CursorHelper.TryGetCurrentCursor(out var untrimmed))
{
    using (untrimmed)
    using (var trimmed = untrimmed.Trim())
    {
        // HotSpot can be outside of the trimmed layers (even negative), drawing at "mouse position minus HotSpot" stays correct
    }
}
```

### Enlarged pointers and the pointer scheme

With "Mouse pointer size" above 1 Windows draws the standard cursors itself, with smooth (partly transparent) edges.
`TryGetCurrentCursor` keeps that alpha: `CursorHelper.BitmapFromHIcon` with `PixelFormat.Format32bppArgb` or
`Format32bppPArgb` (and `DI_NORMAL` or `DI_IMAGE`) draws into a real 32bpp DIB section. An icon without alpha channel
gets its opacity from its mask. Earlier versions drew into the HDC of a GDI+ `Graphics`, which keeps no alpha for GDI,
so an enlarged pointer had blocky edges.

When the drawn cursor is one of the shared standard cursors and still has no partly transparent pixel,
`TryGetCurrentCursor` takes the pixels and the hot spot from the file of the current pointer scheme
(`HKEY_CURRENT_USER\Control Panel\Cursors`), loaded at the size it was drawn. The helpers are public:

| Member | What it does |
|---|---|
| `SystemCursorId` (namespace `Dapplo.Windows.Icons.Enums`) | The standard cursors, the IDC_* / OCR_* values: `Arrow`, `IBeam`, `Wait`, `Cross`, `Hand`, the `Size*` cursors ... |
| `CursorHelper.TryGetSystemCursorId(hCursor, out id)` | Is the handle the shared `LoadCursor(NULL, IDC_*)` handle of a standard cursor |
| `CursorHelper.GetCursorSchemeValueName(id)` | The registry value of the scheme, e.g. `Arrow` or `Crosshair` |
| `CursorHelper.GetCursorSchemeFile(id)` | The .cur or .ani file of the scheme, null when the scheme uses the Windows default or the file doesn't exist |
| `CursorHelper.LoadCursorFromScheme(id, size)` | That file loaded at the size (LoadImage with LR_LOADFROMFILE); destroy the handle with `User32Api.DestroyCursor` |
| `CursorHelper.TryLoadSchemeCursorBitmap(id, size, out bitmap, out hotSpot)` | The pixels of that file as a Format32bppArgb `Bitmap` and its hot spot, false without a file or an alpha channel |
| `CursorHelper.TryGetRawCursorBitmap(hCursor, out bitmap, out hotSpot)` | The pixels of the color bitmap of an alpha cursor or icon as they are, not drawn and so not scaled |

<!-- sample: IconSamples.SchemeCursor -->
```csharp
// Which standard cursor is showing, and which file does the current pointer scheme use for it?
var cursorInfo = CursorInfo.Create();
if (User32Api.GetCursorInfo(ref cursorInfo) && CursorHelper.TryGetSystemCursorId(cursorInfo.CursorHandle, out SystemCursorId cursorId))
{
    // e.g. "Arrow" and "C:\Windows\Cursors\aero_arrow.cur"; null for a scheme which uses the Windows default
    string valueName = CursorHelper.GetCursorSchemeValueName(cursorId);
    string file = CursorHelper.GetCursorSchemeFile(cursorId);

    // The pixels of that file at 96x96, with its own alpha channel (not drawn, so not scaled by DrawIconEx)
    if (CursorHelper.TryLoadSchemeCursorBitmap(cursorId, 96, out Bitmap bitmap, out NativePoint hotSpot))
    {
        using (bitmap)
        {
            Console.WriteLine($"{cursorId} from {file}: {bitmap.Width}x{bitmap.Height}, hot spot {hotSpot.X},{hotSpot.Y}");
        }
    }
}
```

## The file format

For your own tools the structures of the format are available in `Dapplo.Windows.Icons.Structs`:

- `IconDir` / `IconDirEntry`: the ICONDIR header and the ICONDIRENTRY of each image in an .ico or .cur file
  (`CreateIcon` / `CreateCursor`, `CreateForIcon` / `CreateForCursor`).
- `GrpIconDir` / `GrpIconDirEntry`: the same for icon resources in executables, where an entry refers to a resource id
  instead of a file offset. `IconFileWriter.WriteGrpIconDir` / `WriteGrpIconDirEntry` write them.

An ICO file is a 6-byte ICONDIR (reserved, type 1 = icon or 2 = cursor, count), a 16-byte ICONDIRENTRY per image
(width and height where 0 means 256, color count, planes or hot spot X, bit count or hot spot Y, size, offset) and the
image data (PNG or BMP without the file header).

## See also

- [The format of icon resources (Raymond Chen)](https://devblogs.microsoft.com/oldnewthing/20101018-00/?p=12513)
- [ICO file format (Wikipedia)](https://en.wikipedia.org/wiki/ICO_(file_format))
