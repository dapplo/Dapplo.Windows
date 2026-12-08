// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Dapplo.Windows.Common.Structs;
using Dapplo.Windows.Icons;
using Dapplo.Windows.Icons.Enums;
using Dapplo.Windows.Shell32.Enums;
using Dapplo.Windows.User32;
using Dapplo.Windows.User32.Structs;
// System.Drawing has its own StockIconId on .NET 8 and later
using StockIconId = Dapplo.Windows.Shell32.Enums.StockIconId;

namespace Dapplo.Windows.Example.DocSamples;

/// <summary>
/// Samples for doc/articles/icons.md, wiki/Icon-Creation.md
/// </summary>
public static class IconSamples
{
    public static void ExtractIcons()
    {
        #region ExtractIcons
        // The first icon of an executable or DLL, TIcon is Icon or Bitmap
        using var notepadIcon = IconHelper.ExtractAssociatedIcon<Icon>(@"C:\Windows\notepad.exe");

        // How many icons a file has, and one of them in the small size
        int count = IconHelper.CountAssociatedIcons(@"C:\Windows\System32\shell32.dll");
        using var smallIcon = IconHelper.ExtractAssociatedIcon<Bitmap>(@"C:\Windows\System32\shell32.dll", index: 3, useLargeIcon: false);

        // The icon Explorer shows for a file type, the file doesn't need to exist
        using var pdfIcon = IconHelper.GetFileExtensionIcon<Bitmap>("document.pdf", IconSize.Large, linkOverlay: false);

        // The folder icon
        using var folderIcon = IconHelper.GetFolderIcon<Icon>(IconSize.Small, FolderIconType.Closed);
        #endregion
    }

    public static void WriteIconFile()
    {
        #region WriteIconFile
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
        #endregion
    }

    public static void WriteCursorFile()
    {
        #region WriteCursorFile
        using var cursorImage = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(cursorImage))
        {
            graphics.DrawLine(Pens.Black, 16, 0, 16, 31);
            graphics.DrawLine(Pens.Black, 0, 16, 31, 16);
        }

        // The hot spot is the pixel which "clicks", here the center of the cross
        IconFileWriter.WriteCursorFile("cross.cur", new[] { ((Image)cursorImage, new Point(16, 16)) });
        #endregion
    }

    public static void CaptureCursor(Bitmap screenshot, NativePoint screenshotLocation)
    {
        #region CaptureCursor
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
        #endregion
    }

    public static void SystemIconSizes()
    {
        #region SystemIconSizes
        // The icon sizes of the system, they depend on the DPI of the process
        Size small = new Size(IconHelper.GetSmallIconWidth(), IconHelper.GetSmallIconHeight());
        Size standard = new Size(IconHelper.GetStandardIconWidth(), IconHelper.GetStandardIconHeight());
        #endregion
    }

    public static void GetStockIcons(System.Windows.Forms.Button elevateButton)
    {
        #region StockIcons
        // The shield for a button which needs administrator rights, in the small icon size
        elevateButton.Image = StockIcons.GetIcon<Bitmap>(StockIconId.Shield, 16);
        elevateButton.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;

        // The error icon as the big image of a toast, with its alpha channel: saved as png it stays transparent
        using var error = StockIcons.GetIcon<Bitmap>(StockIconId.Error, 96);
        error?.Save("error.png", ImageFormat.Png);

        // null when Windows has no icon for the id; Icon works as well, and the shortcut overlay can be added
        using var folderLink = StockIcons.GetIcon<Icon>(StockIconId.Folder, 48, StockIconFlags.LinkOverlay);
        #endregion
    }

    public static void TrimCursor()
    {
        #region TrimCursor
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
        #endregion
    }

    public static void SchemeCursor()
    {
        #region SchemeCursor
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
        #endregion
    }
}
