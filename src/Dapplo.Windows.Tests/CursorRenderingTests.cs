// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using Dapplo.Windows.Icons;
using Dapplo.Windows.Icons.Enums;
using Dapplo.Windows.Icons.Structs;
using Dapplo.Windows.User32;
using Xunit;

namespace Dapplo.Windows.Tests;

/// <summary>
///     Rendering of (enlarged) cursors: BitmapFromHIcon keeps the alpha of the edges, and the pointer scheme files of the system cursors
/// </summary>
public class CursorRenderingTests
{
    private const int ImageCursor = 2;

    [DllImport("user32.dll", EntryPoint = "LoadCursorW")]
    private static extern IntPtr LoadCursor(IntPtr hInstance, IntPtr cursorName);

    [DllImport("user32.dll", EntryPoint = "LoadImageW", SetLastError = true)]
    private static extern IntPtr LoadImage(IntPtr hInstance, IntPtr name, int type, int cx, int cy, uint flags);

    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string moduleName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIcon(IntPtr hInstance, int width, int height, byte planes, byte bitsPixel, byte[] andBits, byte[] xorBits);

    /// <summary>
    ///     The IDC_* (= OCR_*) values with the value names under HKCU\Control Panel\Cursors
    /// </summary>
    private static readonly Dictionary<int, string> ExpectedSchemeNames = new()
    {
        { 32512, "Arrow" }, { 32513, "IBeam" }, { 32514, "Wait" }, { 32515, "Crosshair" }, { 32516, "UpArrow" },
        { 32642, "SizeNWSE" }, { 32643, "SizeNESW" }, { 32644, "SizeWE" }, { 32645, "SizeNS" }, { 32646, "SizeAll" },
        { 32648, "No" }, { 32649, "Hand" }, { 32650, "AppStarting" }, { 32651, "Help" }, { 32671, "Pin" }, { 32672, "Person" }
    };

    [Fact]
    public void SystemCursorId_MapsEveryIdcToItsSchemeValue()
    {
        var ids = Enum.GetValues(typeof(SystemCursorId)).Cast<SystemCursorId>().ToList();
        Assert.Equal(ExpectedSchemeNames.Keys.OrderBy(k => k), ids.Select(id => (int)id).OrderBy(k => k));
        foreach (var id in ids)
        {
            Assert.Equal(ExpectedSchemeNames[(int)id], CursorHelper.GetCursorSchemeValueName(id));
        }
        Assert.Null(CursorHelper.GetCursorSchemeValueName((SystemCursorId)1));
    }

    [Fact]
    public void TryGetSystemCursorId_FindsTheSharedHandles()
    {
        foreach (var id in new[] { SystemCursorId.Arrow, SystemCursorId.IBeam, SystemCursorId.Hand, SystemCursorId.SizeAll })
        {
            var shared = LoadCursor(IntPtr.Zero, (IntPtr)(int)id);
            Assert.NotEqual(IntPtr.Zero, shared);
            Assert.True(CursorHelper.TryGetSystemCursorId(shared, out var found));
            Assert.Equal(id, found);
        }
        Assert.False(CursorHelper.TryGetSystemCursorId(IntPtr.Zero, out _));
    }

    [Theory]
    [InlineData(64)]
    [InlineData(80)]
    public void LoadCursorFromScheme_HasTheRequestedSize(int size)
    {
        Assert.SkipWhen(CursorHelper.GetCursorSchemeFile(SystemCursorId.Arrow) == null, "The pointer scheme has no file for Arrow on this machine");
        var hCursor = CursorHelper.LoadCursorFromScheme(SystemCursorId.Arrow, size);
        Assert.NotEqual(IntPtr.Zero, hCursor);
        try
        {
            Assert.Equal(new Size(size, size), GetCursorBitmapSize(hCursor));
        }
        finally
        {
            User32Api.DestroyCursor(hCursor);
        }
    }

    /// <summary>
    ///     The shared IDC_ARROW handle has 32x32 bitmaps, drawn bigger Windows uses a bigger image of the cursor: the result must have smooth edges
    ///     (partly transparent pixels) and the shape of the raw pixels of the arrow loaded in that size.
    /// </summary>
    [Theory]
    [InlineData(64)]
    [InlineData(96)]
    public void BitmapFromHIcon_KeepsTheAlphaOfAnEnlargedArrow(int size)
    {
        using var reference = LoadReferenceArrow(size);
        Assert.SkipWhen(reference == null, "Neither the pointer scheme file nor the user32 resource of IDC_ARROW could be loaded with an alpha channel");
        Assert.Equal(new Size(size, size), reference.Size);

        var sharedArrow = LoadCursor(IntPtr.Zero, (IntPtr)(int)SystemCursorId.Arrow);
        using var rendered = CursorHelper.BitmapFromHIcon(sharedArrow, size, size, DrawIconExFlags.DI_NORMAL, PixelFormat.Format32bppArgb);
        Assert.Equal(PixelFormat.Format32bppArgb, rendered.PixelFormat);
        Assert.Equal(new Size(size, size), rendered.Size);

        var renderedAlpha = ReadAlpha(rendered);
        var referenceAlpha = ReadAlpha(reference);
        int renderedPartial = renderedAlpha.Count(a => a != 0 && a != 255);
        int referencePartial = referenceAlpha.Count(a => a != 0 && a != 255);
        Assert.True(referencePartial > 0, "The reference arrow has no partly transparent pixels");
        Assert.True(renderedPartial > 0, $"BitmapFromHIcon at {size} has no partly transparent pixels (reference has {referencePartial})");

        // Same shape: every pixel which is more than half opaque in one must be (partly) visible in the other within 1 pixel.
        // On the build machine the drawn arrow at 96 is a bit bolder than the file (1125 against 996 opaque pixels, 37 of them more than 1 pixel off, 4x as many partly transparent pixels), so the shapes may differ in 5 %.
        int referenceOpaque = referenceAlpha.Count(a => a >= 128);
        Assert.True(referenceOpaque > 0, "The reference arrow has no opaque pixels");
        int different = CountUncovered(renderedAlpha, referenceAlpha, size) + CountUncovered(referenceAlpha, renderedAlpha, size);
        Assert.True(different <= Math.Max(4, referenceOpaque / 20),
            $"At {size} {different} opaque pixels have no visible counterpart within 1 pixel in the reference ({_referenceSource}), which has {referenceOpaque} opaque pixels, bounds {Bounds(referenceAlpha, size)}, partial {referencePartial}; rendered {renderedAlpha.Count(a => a >= 128)} opaque, bounds {Bounds(renderedAlpha, size)}, partial {renderedPartial}");
    }

    /// <summary>
    ///     A monochrome icon (AND/XOR, no alpha channel) drawn into Format32bppArgb takes the opacity from the mask
    /// </summary>
    [Fact]
    public void BitmapFromHIcon_TakesTheOpacityOfAnIconWithoutAlphaFromTheMask()
    {
        // 32x32, 1 bpp, 4 bytes per row: transparent (AND 1, XOR 0) except a white block (AND 0, XOR 1) at x 8-15, y 4-11
        var andBits = Enumerable.Repeat((byte)0xFF, 4 * 32).ToArray();
        var xorBits = new byte[4 * 32];
        for (int y = 4; y < 12; y++)
        {
            andBits[y * 4 + 1] = 0x00;
            xorBits[y * 4 + 1] = 0xFF;
        }
        var hIcon = CreateIcon(IntPtr.Zero, 32, 32, 1, 1, andBits, xorBits);
        Assert.NotEqual(IntPtr.Zero, hIcon);
        try
        {
            using var rendered = CursorHelper.BitmapFromHIcon(hIcon, 32, 32, DrawIconExFlags.DI_NORMAL, PixelFormat.Format32bppArgb);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    var pixel = rendered.GetPixel(x, y);
                    bool inBlock = x >= 8 && x < 16 && y >= 4 && y < 12;
                    Assert.Equal(inBlock ? 255 : 0, pixel.A);
                    if (inBlock)
                    {
                        Assert.Equal(Color.White.ToArgb(), pixel.ToArgb());
                    }
                }
            }
        }
        finally
        {
            NativeIconMethods.DestroyIcon(hIcon);
        }
    }

    /// <summary>
    ///     The raw pixels of the arrow at the size: from the file of the pointer scheme, or else from the cursor resource of user32
    /// </summary>
    private static Bitmap LoadReferenceArrow(int size)
    {
        if (CursorHelper.TryLoadSchemeCursorBitmap(SystemCursorId.Arrow, size, out var schemeBitmap, out _))
        {
            _referenceSource = "scheme " + CursorHelper.GetCursorSchemeFile(SystemCursorId.Arrow);
            return schemeBitmap;
        }
        _referenceSource = "user32 resource";
        var hUser32 = GetModuleHandle("user32.dll");
        var hCursor = hUser32 == IntPtr.Zero ? IntPtr.Zero : LoadImage(hUser32, (IntPtr)(int)SystemCursorId.Arrow, ImageCursor, size, size, 0);
        if (hCursor == IntPtr.Zero)
        {
            return null;
        }
        try
        {
            return CursorHelper.TryGetRawCursorBitmap(hCursor, out var bitmap, out _) ? bitmap : null;
        }
        finally
        {
            User32Api.DestroyCursor(hCursor);
        }
    }

    private static string _referenceSource = "";

    /// <summary>
    ///     The number of pixels which are more than half opaque in one, while the other has no visible pixel within 1 pixel of it
    /// </summary>
    private static int CountUncovered(byte[] alpha, byte[] other, int size)
    {
        int uncovered = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (alpha[y * size + x] < 128) continue;
                bool covered = false;
                for (int dy = -1; dy <= 1 && !covered; dy++)
                {
                    for (int dx = -1; dx <= 1 && !covered; dx++)
                    {
                        int ox = x + dx, oy = y + dy;
                        covered = ox >= 0 && oy >= 0 && ox < size && oy < size && other[oy * size + ox] != 0;
                    }
                }
                if (!covered) uncovered++;
            }
        }
        return uncovered;
    }

    private static string Bounds(byte[] alpha, int size)
    {
        int left = size, top = size, right = -1, bottom = -1;
        for (int i = 0; i < alpha.Length; i++)
        {
            if (alpha[i] < 128) continue;
            int x = i % size, y = i / size;
            left = Math.Min(left, x); top = Math.Min(top, y); right = Math.Max(right, x); bottom = Math.Max(bottom, y);
        }
        return $"{left},{top}-{right},{bottom}";
    }

    private static Size GetCursorBitmapSize(IntPtr hCursor)
    {
        var iconInfo = IconInfoEx.Create();
        Assert.True(NativeIconMethods.GetIconInfoEx(hCursor, ref iconInfo));
        iconInfo.TakeBitmaps(out var bitmaskBitmap, out var colorBitmap);
        using (bitmaskBitmap)
        using (colorBitmap)
        {
            if (colorBitmap.IsInvalid)
            {
                using var mask = Image.FromHbitmap(bitmaskBitmap.DangerousGetHandle());
                return new Size(mask.Width, mask.Height / 2);
            }
            using var color = Image.FromHbitmap(colorBitmap.DangerousGetHandle());
            return color.Size;
        }
    }

    private static byte[] ReadAlpha(Bitmap bitmap)
    {
        var alpha = new byte[bitmap.Width * bitmap.Height];
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[bitmap.Width * 4];
            for (int y = 0; y < bitmap.Height; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                for (int x = 0; x < bitmap.Width; x++)
                {
                    alpha[y * bitmap.Width + x] = row[x * 4 + 3];
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
        return alpha;
    }
}
