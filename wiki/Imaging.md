# Imaging

Package **Dapplo.Windows.Imaging**: the Windows Imaging Component (WIC) without WPF, System.Drawing or another pixel
library. It lists the image codecs of the PC (also HEIF, AVIF, WebP and JPEG XL from the Store), encodes and decodes
images from and into your own memory, and reads and writes their metadata. Full version:
[Images through WIC](https://www.dapplo.net/Dapplo.Windows/articles/imaging.html).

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

## Encoding

`WicImage.Encode` reads the pixels from memory (a pointer and a stride) or row by row from a callback, and writes to a
.NET stream. A missing codec throws a `WicCodecNotFoundException`, so you can fall back.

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

GIF gets exactly the colors of the pixels when there are at most 256, `WicEncodeOptions.Palette` sets your own palette and
`Dither` uses error diffusion when colors have to be reduced.

## Decoding

`WicImage.Decode` decodes the first frame into memory which you supply once the size is known, into memory of the size
from `GetFrameInfo`, or row by row. `applyOrientation: true` makes a photo upright. `WicFrameInfo.HasResolution` tells
whether the file stores a resolution or `DpiX` / `DpiY` are only the default of the decoder.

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

## Metadata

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

Metadata is written in `WicEncodeOptions.Metadata`; what the encoder doesn't accept is reported in
`WicEncodeResult.MetadataIssues`, it never fails the encoding.
