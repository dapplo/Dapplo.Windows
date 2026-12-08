# Images through WIC

**Dapplo.Windows.Imaging** uses the Windows Imaging Component (WIC) directly: it lists the image codecs of the PC, encodes
and decodes images, and reads and writes their metadata. It needs no WPF, no System.Drawing and no other pixel library:
pixels are passed as memory (a pointer and a stride) or row by row through a callback, and the input and output are .NET
streams.

```powershell
dotnet add package Dapplo.Windows.Imaging
```

Namespace used on this page: `Dapplo.Windows.Imaging`.

Every COM object is created per call and released before the call returns, and every method works from STA and MTA
threads. The package targets `net480` and `net10.0-windows`.

| Class | What it's for |
|---|---|
| `WicCodecs`, `WicCodecInfo` | The decoders and encoders of the PC |
| `WicImage` | `Encode`, `GetFrameInfo`, `Decode` and `GetEncoderOptions` |
| `WicEncodeOptions`, `WicEncodeResult`, `WicEncoderOption` | What to write and what was written |
| `WicFrameInfo` | Size, resolution, pixel format, frame count and metadata of a decoded image |
| `WicMetadata`, `WicMetadataWriter`, `WicMetadataValue`, `WicRational` | Reading and writing metadata |
| `WicContainerFormats`, `WicPixelFormats`, `WicMetadataFormats`, `WicMetadataPaths`, `WicVendors` | The GUIDs and paths of WIC |
| `WicCodecNotFoundException` | No codec, so you can fall back |

## Which formats the PC can read and write

WIC lists every codec it has, including the packaged (Store) codecs like HEIF (also AVIF), WebP, Raw and JPEG XL. The
registry key of the WIC decoder category (`HKCR\CLSID\{7ED96837-96F0-4812-B211-F13C24117ED3}\Instance`) doesn't list
the built-in codecs on newer Windows versions and never lists the packaged ones, `WicCodecs` asks WIC itself.

<!-- sample: ImagingSamples.DiscoverCodecs -->
```csharp
// Every decoder WIC has, also the packaged (Store) codecs like HEIF, AVIF, WebP and JPEG XL
foreach (var decoder in WicCodecs.GetDecoders())
{
    Console.WriteLine($"{decoder.FriendlyName}: {string.Join(" ", decoder.FileExtensions)} ({string.Join(" ", decoder.MimeTypes)})");
}

// Can this PC write JPEG XL?
bool canWriteJpegXl = WicCodecs.GetEncoders().Any(encoder => encoder.ContainerFormat == WicContainerFormats.JpegXl);
```

Each `WicCodecInfo` has its `Kind` (`WicCodecKind.Decoder` or `Encoder`), the `Clsid`, the `ContainerFormat`, the
`VendorGuid`, the `FriendlyName`, `Author` and `Version`, the `FileExtensions` (lower case with the dot, e.g. `.heic`) and
`MimeTypes` (lower case, without duplicates), and the `SigningStatus` (`WicSigningStatus`, the WICComponentSigning flags:
`Signed`, `Unsigned`, `Safe`, `Disabled`). `IsFromMicrosoft` is true when `VendorGuid` is `WicVendors.Microsoft`: the
codecs of Windows and the Store codecs of Microsoft. `WicVendors.MicrosoftBuiltIn` is not reported by a codec, it is the
GUID to ask WIC for its built-in implementation. A codec which can't be read is left out (and
logged), it doesn't break the list. `GetDecoders(refresh: true)` lets WIC refresh its list, e.g. after a codec was
installed.

## Encoding

`WicImage.Encode` takes the pixels as memory, for example the `Scan0` of a locked GDI+ bitmap or a contiguous ImageSharp
buffer, and reads them without a copy of the image.

<!-- sample: ImagingSamples.EncodeBitmap -->
```csharp
// Save a GDI+ bitmap as lossless JPEG XL, the pixels are read straight from the locked bitmap
var bitmapData = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
try
{
    var options = new WicEncodeOptions
    {
        ContainerFormat = WicContainerFormats.JpegXl,
        Lossless = true,
        DpiX = bitmap.HorizontalResolution,
        DpiY = bitmap.VerticalResolution,
        Metadata = metadata => metadata.Set("System.ApplicationName", "Greenshot")
    };
    // Format32bppArgb has the byte order B, G, R, A: WicPixelFormats.Format32bppBgra
    WicEncodeResult result = WicImage.Encode(destination, options, bitmapData.Scan0, bitmapData.Width, bitmapData.Height, bitmapData.Stride, WicPixelFormats.Format32bppBgra);
}
catch (WicCodecNotFoundException)
{
    // The JPEG XL extension isn't installed (or can't be used), fall back to PNG
}
finally
{
    bitmap.UnlockBits(bitmapData);
}
```

The pixel formats are WIC GUIDs, `WicPixelFormats` has the common ones:

| `WicPixelFormats` | Bytes per pixel | Matches |
|---|---|---|
| `Format32bppBgra` | 4, B G R A | GDI+ `Format32bppArgb`, ImageSharp `Bgra32` |
| `Format32bppPbgra` | 4, premultiplied | GDI+ `Format32bppPArgb` |
| `Format32bppBgr` | 4, the fourth byte is unused | GDI+ `Format32bppRgb` |
| `Format24bppBgr` | 3, B G R | GDI+ `Format24bppRgb`, ImageSharp `Bgr24` |
| `Format24bppRgb` | 3, R G B | ImageSharp `Rgb24` |
| `Format32bppRgba` | 4, R G B A | ImageSharp `Rgba32` |
| `Format64bppRgba` | 8, 16 bit per channel | ImageSharp `Rgba64` |
| `Format64bppRgbaHalf`, `Format128bppRgbaFloat` | 8 / 16, half / float per channel | HDR |
| `Format1bppIndexed`, `Format2bppIndexed`, `Format4bppIndexed`, `Format8bppIndexed` | indexes into `WicEncodeOptions.Palette` | GDI+ `Format8bppIndexed`, for encoding |

Any other WIC pixel format GUID works too. When the encoder
wants another pixel format (e.g. JPEG has no alpha), WIC converts the pixels while it reads them;
`WicEncodeResult.PixelFormat` is the format which was written.

For an indexed format (GIF) a palette is made from the pixels: with at most 256 colors (and no partly transparent
pixel) exactly these colors, so the GIF has the same pixels; otherwise WIC chooses the colors, with
`WicEncodeOptions.Dither` using error diffusion. `WicEncodeOptions.Palette` (up to 256 colors as `0xAARRGGBB`, alpha 0
is the transparent color) sets the palette yourself: pixels in `WicPixelFormats.Format8bppIndexed` (or 1, 2, 4 bpp)
are indexes into it, other pixels get the nearest color and the encoder is asked for an indexed format, so a PNG gets a
palette too. Indexed pixels without a `Palette`, or a palette with more colors than the indexed pixel format has, throw
an `ArgumentException`.

<!-- sample: ImagingSamples.EncodeGifWithPalette -->
```csharp
// 8 bit indexes into your own palette: the GIF gets exactly these colors, alpha 0 is the transparent color
var options = new WicEncodeOptions
{
    ContainerFormat = WicContainerFormats.Gif,
    Palette = new uint[] { 0x00000000, 0xFF000000, 0xFFFFFFFF, 0xFFFF0000 }
};
var handle = GCHandle.Alloc(indexes, GCHandleType.Pinned);
try
{
    // One byte per pixel, so the stride is the width
    WicImage.Encode(destination, options, handle.AddrOfPinnedObject(), width, height, width, WicPixelFormats.Format8bppIndexed);
}
finally
{
    handle.Free();
}
```

When the pixels aren't in one buffer (ImageSharp can split a large image), the other overload takes a callback. The
encoder pulls the rows it needs, no copy of the image is made.

<!-- sample: ImagingSamples.EncodeRows -->
```csharp
// Pixels which aren't in one buffer (e.g. ImageSharp ProcessPixelRows): the encoder pulls the rows it needs
WicImage.Encode(destination, new WicEncodeOptions { ContainerFormat = WicContainerFormats.Png }, width, height, WicPixelFormats.Format32bppBgra,
    (top, count, rows, stride) =>
    {
        for (int row = 0; row < count; row++)
        {
            getRow(top + row).AsSpan().CopyTo(rows.Slice(row * stride));
        }
    });
```

`ImageQuality` (0..1) and `Lossless` are set when the encoder has them, `EncoderOptions` takes any other option by
name (case insensitive). The value is converted to the type which the encoder reports for the option. An option the
encoder doesn't have, or a value which can't be converted, is skipped and logged; `WicEncodeResult.AppliedOptions` lists
what was set. `WicImage.GetEncoderOptions(containerFormat)` lists what an encoder has, each `WicEncoderOption` with its
`Name` and `VarType` (the VARTYPE, e.g. 4 for a float, 11 for a bool, 17 for a byte), and throws a
`WicCodecNotFoundException` when there is no encoder:

<!-- sample: ImagingSamples.EncoderOptions -->
```csharp
// Which options does the TIFF encoder have?
foreach (WicEncoderOption option in WicImage.GetEncoderOptions(WicContainerFormats.Tiff))
{
    Console.WriteLine(option); // e.g. "TiffCompressionMethod (VARTYPE 17)"
}

var options = new WicEncodeOptions { ContainerFormat = WicContainerFormats.Tiff };
// The value is converted to the type of the option: 4 is WICTiffCompressionLZW
options.EncoderOptions["TiffCompressionMethod"] = 4;
options.EncoderOptions["NoSuchOption"] = true;
WicEncodeResult result = WicImage.Encode(destination, options, pixels, width, height, stride, WicPixelFormats.Format32bppBgra);
// "TiffCompressionMethod", the unknown option was skipped
Console.WriteLine(string.Join(", ", result.AppliedOptions));
```

The options of the encoders of Windows:

| Encoder | Options |
|---|---|
| JPEG | ImageQuality, BitmapTransform, SuppressApp0, JpegYCrCbSubsampling, Luminance, Chrominance and the Huffman tables |
| TIFF | TiffCompressionMethod, CompressionQuality |
| PNG | InterlaceOption, FilterOption |
| JPEG XR | ImageQuality, Lossless, BitmapTransform, UseCodecOptions, Quality, Overlap, Subsampling, tile slices, FrequencyOrder, InterleavedAlpha, AlphaQuality ... |
| BMP | EnableV5Header32bppBGRA |
| GIF | none |

A stream which can't seek is written through a `MemoryStream`. A seekable stream is written from its current position
and ends up after the image. `WicEncodeOptions.DpiX` / `DpiY` (default 96) are the resolution which is written. The
width and height must be positive, the stride at least a row (negative strides, bottom-up bitmaps, are not supported),
the stream writable; otherwise an `ArgumentException` is thrown before anything is written. Only one frame is written.

## Decoding

Decoding reads the first frame and converts it to the pixel format you ask for. `GetFrameInfo` reads only the size,
resolution, pixel format and metadata. `Decode` writes the pixels into your memory, either memory you allocated with
the size from `GetFrameInfo`, or memory you supply once the size is known, so the stream is read once:

<!-- sample: ImagingSamples.DecodeIntoBitmap -->
```csharp
// Load any image WIC can read into a new GDI+ bitmap, upright, without WPF and without an extra copy
Bitmap bitmap = null;
BitmapData bitmapData = null;
try
{
    WicFrameInfo info = WicImage.Decode(source, WicPixelFormats.Format32bppBgra, (WicFrameInfo frame, out int stride) =>
    {
        bitmap = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppArgb);
        // The resolution of the file; when it stores none, WIC reports the default of the decoder (96 or 72), use your own
        bitmap.SetResolution(frame.HasResolution ? (float)frame.DpiX : 96, frame.HasResolution ? (float)frame.DpiY : 96);
        bitmapData = bitmap.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        stride = bitmapData.Stride;
        return bitmapData.Scan0;
    }, applyOrientation: true);
}
finally
{
    if (bitmapData != null)
    {
        bitmap.UnlockBits(bitmapData);
    }
}
```

The stream is read from its current position; a stream which can't seek is first copied into a `MemoryStream`. The
memory must hold `stride * height` bytes and the stride must be at least a row of the requested pixel format. A buffer
over 4 GB can't be filled with one WIC call, the `WicRowConsumer` overload has no such limit.

`GetFrameInfo` doesn't decode the pixels and puts a seekable stream back where it was, so a `Decode` into memory of the
reported size can follow:

<!-- sample: ImagingSamples.DecodeIntoMemory -->
```csharp
// Read the size first (the pixels aren't decoded), then decode into memory of that size.
// GetFrameInfo puts a seekable stream back where it was; a stream which can't seek is read completely, use the buffer provider overload for it.
WicFrameInfo info = WicImage.GetFrameInfo(source, applyOrientation: true);
Console.WriteLine($"{info.Width}x{info.Height}, {info.FrameCount} frame(s), orientation applied: {info.OrientationApplied}");

int stride = info.Width * 4;
byte[] pixels = new byte[stride * info.Height];
var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
try
{
    WicImage.Decode(source, WicPixelFormats.Format32bppBgra, handle.AddrOfPinnedObject(), stride, applyOrientation: true);
}
finally
{
    handle.Free();
}
```

The `WicRowConsumer` overload hands the rows to you in bands of about 4 MB from a pooled buffer, e.g. for an image
library which keeps its own rows. The span is only valid during the call:

<!-- sample: ImagingSamples.DecodeRows -->
```csharp
// Hand the rows to your own image (e.g. ImageSharp ProcessPixelRows), in bands of about 4 MB from a pooled buffer
WicFrameInfo info = WicImage.Decode(source, WicPixelFormats.Format32bppRgba, (top, count, rows, stride) =>
{
    for (int row = 0; row < count; row++)
    {
        // The span is only valid inside the callback, copy what you need
        setRow(top + row, rows.Slice(row * stride, stride).ToArray());
    }
}, applyOrientation: true);
```

### Orientation

With `applyOrientation: true` the EXIF orientation is applied (rotated and flipped before the pixel format conversion),
`WicFrameInfo.Width`, `Height`, `DpiX` and `DpiY` are then those of the upright image and `OrientationApplied` is true.
`WicFrameInfo.Metadata.Orientation` keeps the value of the file, so don't apply it a second time. `GetFrameInfo` takes the
same parameter to report the upright size.

For an orientation from 2 to 8 the frame is first decoded once into memory (an `IWICBitmap`) and rotated from there. This
costs one copy of the image in the pixel format of the decoder while it is decoded, and keeps it fast: before 3.27 the
rotation was put directly on the decoder, which reads the pixels by column while a JPEG decoder delivers rows, so a 3.5
MB phone photo with orientation 6 took 142 seconds. Orientation 1 (or none) and `GetFrameInfo` don't make this copy.

### Frames

Only the first frame is decoded: an animated GIF, a multi-page TIFF or an ICO gives its first image.
`WicFrameInfo.FrameCount` tells how many frames the file has, `PixelFormat` is the pixel format of the first frame as
stored and `ContainerFormat` the container which was recognized (compare it with `WicContainerFormats`).

### Resolution

WIC always reports a resolution: when the file stores none, each decoder fills in its own default (e.g. 96 for
PNG, 72 for WebP). `WicFrameInfo.HasResolution` tells the two apart, it is true only when the file itself stores a
resolution:

| Container | Stored resolution |
|---|---|
| PNG | a pHYs chunk with the unit meter (unit 0 is only an aspect ratio) |
| JPEG | JFIF density with the unit inch or cm, or EXIF XResolution with a ResolutionUnit other than none |
| TIFF, DNG | XResolution with a ResolutionUnit other than none (no ResolutionUnit means inch) |
| JPEG XR | WIDTH_RESOLUTION of the container |
| BMP | pixels per meter other than 0 |
| GIF, ICO, DDS | never, GIF only has an aspect ratio |
| others (WebP, HEIF, AVIF, JPEG XL, RAW, ...) | an EXIF IFD with XResolution and a ResolutionUnit other than none |

The metadata of the frame is used, the bytes of the file are read only for a PNG whose pHYs WIC doesn't expose, JPEG XR
and BMP. When the resolution is only in EXIF, `DpiX` / `DpiY` are the EXIF values: the JPEG decoder of WIC reports its
default (96) for a JPEG with only EXIF XResolution.

## When there is no codec

When WIC has no codec for the container format or doesn't recognize the stream, a `WicCodecNotFoundException` (a
`COMException`) is thrown, so you can fall back. Its `ErrorCode` is `WINCODEC_ERR_COMPONENTNOTFOUND` (0x88982F50), or
`WINCODEC_ERR_COMPONENTINITIALIZEFAILURE` (0x88982F8B) when a codec is registered but can't be initialized:
on the CI runner (Windows Server) the HEIF and JPEG XL encoders are listed but fail with it;
HEIF encoding needs the HEVC video extension. Other WIC
failures are a `COMException` with the HRESULT, and an exception of your stream or row callback reaches you unchanged.

## Metadata

The metadata uses the [WIC metadata query language](https://learn.microsoft.com/en-us/windows/win32/wic/-wic-codec-metadataquerylanguage),
so it is not a fixed set of properties. The same EXIF tag has a different path in each container, `WicMetadataPaths` has
them, e.g. `Software(WicContainerFormats.Jpeg)` is `/app1/ifd/{ushort=305}` and `Software(WicContainerFormats.Tiff)` is
`/ifd/{ushort=305}`.

### Writing

`WicEncodeOptions.Metadata` is called after the frame is initialized and before the pixels are written. Everything the
encoder doesn't accept is skipped and listed in `WicEncodeResult.MetadataIssues` (and logged), it never fails the
encoding.

<!-- sample: ImagingSamples.WriteMetadata -->
```csharp
var container = WicContainerFormats.Jpeg;
var options = new WicEncodeOptions
{
    ContainerFormat = container,
    ImageQuality = 0.9f,
    Metadata = metadata =>
    {
        // The EXIF ASCII tags are VT_LPSTR
        metadata.Set(WicMetadataPaths.Software(container), WicMetadataValue.AnsiString("Greenshot"));
        metadata.Set(WicMetadataPaths.DateTimeOriginal(container), WicMetadataValue.AnsiString(DateTime.Now.ToString("yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture)));
        // dc:title becomes a language alternative with x-default
        metadata.Set(WicMetadataPaths.XmpProperty(container, "dc:title"), "Capture of the Explorer window");
        metadata.Set(WicMetadataPaths.XmpProperty(container, "xmp:CreatorTool"), "Greenshot");
        metadata.SetColorProfile(iccProfile);
    }
};
var result = WicImage.Encode(destination, options, pixels, width, height, stride, WicPixelFormats.Format32bppBgra);
foreach (var issue in result.MetadataIssues)
{
    Console.WriteLine($"Not written: {issue}");
}
```

Values: `string` is written as VT_LPWSTR, `WicMetadataValue.AnsiString` as VT_LPSTR (the EXIF ASCII tags like Software,
DateTime and DateTimeOriginal), `bool`, the integer types, `float`, `double`, `WicRational` and `WicSignedRational` (EXIF
RATIONAL and SRATIONAL), `DateTime` and `DateTimeOffset` (FILETIME), `Guid`, `byte[]` (VT_BLOB, or
`WicMetadataValue.ByteVector` for VT_VECTOR | VT_UI1), `ushort[]`, `uint[]`, `int[]` and `string[]`. Another type throws an
`ArgumentException`, so does an empty path (the `WicMetadataPaths` methods return null for a container without that
location, e.g. `Description(WicContainerFormats.Png)`).

The other members of `WicMetadataWriter`:

| Member | What it does |
|---|---|
| `Set(query, value)` | Writes a value, false when the encoder didn't accept it |
| `Remove(query)` | Removes a value which the encoder would write, e.g. one it adds itself |
| `SetColorProfile(icc)` | Writes the ICC profile as color context of the frame |
| `AddRawBlock(block)` | Writes a block from its bytes, see [Raw blocks](#raw-blocks) |
| `ContainerFormat` | The container which is written, to pick the paths |
| `SupportsQueries` | False when the encoder has no metadata writer, then every `Set` and `Remove` fails |
| `Issues` | What was skipped so far, the same list ends up in `WicEncodeResult.MetadataIssues` |

Every `WicMetadataIssue` has the `Query`, the `ErrorCode` (the HRESULT) and a `Message`. The writer can only be used inside
the `Metadata` callback, afterwards it throws an `InvalidOperationException`.

The photo metadata policies of Windows, e.g. `System.ApplicationName`, `System.Title`, `System.Comment` and
`System.Photo.Orientation`, write every location the container has: `System.ApplicationName` writes the EXIF Software
and the XMP xmp:CreatorTool, `System.Title` the EXIF ImageDescription and the XMP dc:title as language alternative. A
plain string at `/xmp/dc:title` makes a simple XMP property.

### Reading

`WicFrameInfo.Metadata` is a snapshot of every readable item of the first frame, walked through the nested blocks.

<!-- sample: ImagingSamples.ReadMetadata -->
```csharp
WicFrameInfo info = WicImage.GetFrameInfo(source);
WicMetadata metadata = info.Metadata;
if (metadata.TryGet(WicMetadataPaths.Software(info.ContainerFormat), out var software))
{
    Console.WriteLine($"Written by {software}");
}
int? orientation = metadata.Orientation; // 1..8
byte[] icc = metadata.ColorProfile;      // null without a profile
foreach (var item in metadata.Items)
{
    // e.g. "/app1/ifd/exif/{ushort=36867}" = "2026:11:02 12:34:56"
    Console.WriteLine($"{item.Key} = {item.Value}");
}
```

The paths use the names of the blocks (`/app1/ifd/exif`), the paths with the tags as WIC enumerates them
(`/app1/{ushort=0}/{ushort=34665}`) work for `TryGet` too. EXIF rationals are stored by WIC as `ulong` / `long`
(numerator in the low 32 bits), `TryGetRational` converts them. A nested block is listed as a `WicMetadataBlock` with its
metadata format. `Orientation` is read with the path of the container or `System.Photo.Orientation`, `ColorProfile` is
the ICC profile of the first color context. `WicRational.FromPacked(ulong)` / `ToPacked()` (and the same on
`WicSignedRational` with `long`) convert between the two forms, `ToDouble()` gives the value (NaN for a denominator of 0).

### Paths

`WicMetadataPaths` builds the paths for a container and returns null when the container has no such location:

| Method / constant | JPEG | TIFF, JPEG XR | PNG | HEIF |
|---|---|---|---|---|
| `Ifd(container)` | `/app1/ifd` | `/ifd` | null | `/ifd` |
| `ExifTag(container, tag)` | `/app1/ifd/{ushort=tag}` | `/ifd/{ushort=tag}` | null | `/ifd/{ushort=tag}` |
| `ExifSubTag(container, tag)` | `/app1/ifd/exif/{ushort=tag}` | `/ifd/exif/{ushort=tag}` | null | `/ifd/exif/{ushort=tag}` |
| `Software(container)` | EXIF tag 305 | EXIF tag 305 | `/tEXt/{str=Software}` | EXIF tag 305 |
| `Description(container)`, `Orientation(container)` | EXIF tag 270, 274 | EXIF tag 270, 274 | null | EXIF tag 270, 274 |
| `DateTimeOriginal(container)` | EXIF sub tag 36867 | EXIF sub tag 36867 | null | EXIF sub tag 36867 |
| `Xmp(container)` | `/xmp` | `/ifd/xmp` | `/xmp` | null |
| `XmpProperty(container, "dc:title")` | `/xmp/dc:title` | `/ifd/xmp/dc:title` | `/xmp/dc:title` | null |
| `PngText(keyword, index)` | | | `/tEXt/{str=keyword}`, `/[index]tEXt/...` | |

The tag numbers are constants: `TagImageDescription` (270), `TagOrientation` (274), `TagSoftware` (305), `TagDateTime`
(306), `TagArtist` (315) and `TagDateTimeOriginal` (36867); `PolicyOrientation` is `System.Photo.Orientation`.
`WicMetadataFormats` has the GUIDs of the metadata blocks (`App1`, `Ifd`, `Exif`, `Gps`, `Xmp`, `Iptc`, `App13`,
`PngText`, `PngInternationalText`, `PngTime`, `Heif`, `Unknown`), to compare with `WicMetadataBlock.Format` and
`WicMetadataRawBlock.Format`.

### Raw blocks

To carry metadata over unchanged, `RawBlocks` has the EXIF, XMP and IPTC blocks as bytes, and `AddRawBlock` writes one:

<!-- sample: ImagingSamples.CarryOverXmp -->
```csharp
// Copy the XMP block of the original unchanged into the new file
var original = WicImage.GetFrameInfo(source).Metadata;
WicImage.Encode(destination, new WicEncodeOptions
{
    ContainerFormat = WicContainerFormats.Jpeg,
    Metadata = metadata =>
    {
        foreach (var block in original.RawBlocks.Where(block => block.Format == WicMetadataFormats.Xmp))
        {
            metadata.AddRawBlock(new WicMetadataRawBlock(WicMetadataPaths.Xmp(WicContainerFormats.Jpeg), block.Format, block.Data));
        }
    }
}, pixels, width, height, stride, WicPixelFormats.Format32bppBgra);
```

### What the codecs of Windows accept

Tested with the codecs of Windows on the CI runner (Windows Server 2025, `windows-latest`), see `WicMetadataTests`:

| | JPEG | TIFF | PNG | JPEG XR | GIF | BMP |
|---|---|---|---|---|---|---|
| EXIF tags (Software, ImageDescription, Orientation, XResolution) | `/app1/ifd/{ushort=n}` | `/ifd/{ushort=n}` | - | `/ifd/{ushort=n}` | - | - |
| EXIF sub IFD (DateTimeOriginal, ExposureTime) | `/app1/ifd/exif/{ushort=n}` | `/ifd/exif/{ushort=n}` | - | `/ifd/exif/{ushort=n}` | - | - |
| XMP | `/xmp/...` | `/ifd/xmp/...` | `/xmp/...` | `/ifd/xmp/...` | - | - |
| PNG text | - | - | `/tEXt/{str=keyword}`, `/[1]tEXt/...`, `/iTXt/...` | - | - | - |
| Policies (System.ApplicationName, System.Title, System.Comment, System.Photo.Orientation) | yes | yes | yes | yes | - | - |
| Color profile | yes | yes | yes (iCCP) | yes | - | - |
| Raw blocks | `/app1`, `/xmp` | `/ifd/xmp` (tag 700) | `/xmp` | `/ifd/xmp` (tag 700) | - | - |

GIF has only its own blocks (`/imgdesc`, `/grctlext`, ...), BMP has no metadata. A PNG tEXt chunk holds one keyword: a
second keyword at `/tEXt` replaces the first, give each its own chunk index (`WicMetadataPaths.PngText("Description", 1)`).
HEIF and JPEG XL couldn't be tested on the CI runner (their encoders don't initialize there); their decoders are listed.
