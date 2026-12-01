// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Windows.Forms;
using Dapplo.Windows.User32;
using Dapplo.Windows.User32.Enums;
using Xunit;

namespace Dapplo.Windows.Tests;

/// <summary>
///     Tests for the click-through helpers of <see cref="WindowStyleExtensions"/> and the layered window attributes.
///     The windows are hidden forms, only their handle is created.
/// </summary>
public class ClickThroughTests
{
    private const ExtendedWindowStyleFlags Layered = ExtendedWindowStyleFlags.WS_EX_LAYERED;
    private const ExtendedWindowStyleFlags Transparent = ExtendedWindowStyleFlags.WS_EX_TRANSPARENT;
    private const ExtendedWindowStyleFlags OtherStyles = ExtendedWindowStyleFlags.WS_EX_TOOLWINDOW | ExtendedWindowStyleFlags.WS_EX_TOPMOST | ExtendedWindowStyleFlags.WS_EX_NOACTIVATE;

    [Theory]
    [InlineData(ExtendedWindowStyleFlags.WS_NONE)]
    [InlineData(OtherStyles)]
    [InlineData(OtherStyles | Layered)]
    [InlineData(OtherStyles | Transparent)]
    [InlineData(OtherStyles | Layered | Transparent)]
    public void WithClickThrough_True_AddsBothAndKeepsTheOthers(ExtendedWindowStyleFlags style)
    {
        var result = style.WithClickThrough(true);
        Assert.Equal(style | Layered | Transparent, result);
        Assert.True(result.IsClickThrough());
    }

    [Theory]
    [InlineData(ExtendedWindowStyleFlags.WS_NONE)]
    [InlineData(OtherStyles)]
    [InlineData(OtherStyles | Layered)]
    [InlineData(OtherStyles | Transparent)]
    [InlineData(OtherStyles | Layered | Transparent)]
    public void WithClickThrough_False_RemovesBothAndKeepsTheOthers(ExtendedWindowStyleFlags style)
    {
        var result = style.WithClickThrough(false);
        Assert.Equal(style & OtherStyles, result);
        Assert.False(result.IsClickThrough());
    }

    [Fact]
    public void WithClickThrough_RoundTrip_RestoresAStyleWithoutThem()
    {
        Assert.Equal(OtherStyles, OtherStyles.WithClickThrough(true).WithClickThrough(false));
        // The high bit (a negative int) survives the arithmetic
        var highBit = unchecked((ExtendedWindowStyleFlags)int.MinValue) | OtherStyles;
        Assert.Equal(highBit, highBit.WithClickThrough(true).WithClickThrough(false));
    }

    [Fact]
    public void IsClickThrough_NeedsBoth()
    {
        Assert.False(Layered.IsClickThrough());
        Assert.False(Transparent.IsClickThrough());
        Assert.True((Layered | Transparent | OtherStyles).IsClickThrough());
    }

    [StaFact]
    public void SetClickThrough_AddsTheStylesAndKeepsTheWindowOpaque_RemovingRestoresTheStyle()
    {
        using var form = new Form { Text = "click-through test", ShowInTaskbar = false };
        var handle = form.Handle;
        Assert.True(WindowStyleExtensions.TryGetExtendedWindowStyle(handle, out var originalStyle));
        Assert.False(originalStyle.IsClickThrough());

        Assert.True(WindowStyleExtensions.SetClickThrough(handle, true));
        Assert.True(WindowStyleExtensions.TryGetExtendedWindowStyle(handle, out var clickThroughStyle));
        Assert.Equal(originalStyle.WithClickThrough(true), clickThroughStyle);
        Assert.True(User32Api.GetLayeredWindowAttributes(handle, out _, out var alpha, out var flags));
        Assert.Equal(255, alpha);
        Assert.Equal(LayeredWindowAttributeFlags.Alpha, flags);

        // Already click-through: nothing changes
        Assert.True(WindowStyleExtensions.SetClickThrough(handle, true));

        Assert.True(WindowStyleExtensions.SetClickThrough(handle, false));
        Assert.True(WindowStyleExtensions.TryGetExtendedWindowStyle(handle, out var restoredStyle));
        Assert.Equal(originalStyle, restoredStyle);
    }

    [StaFact]
    public void SetClickThrough_AlreadyLayered_KeepsTheLayeredAttributes()
    {
        using var form = new Form { Text = "click-through layered test", ShowInTaskbar = false };
        var handle = form.Handle;
        Assert.True(WindowStyleExtensions.TryGetExtendedWindowStyle(handle, out var originalStyle));
        User32Api.SetExtendedWindowStyle(handle, originalStyle | Layered);
        Assert.True(User32Api.SetLayeredWindowAttributes(handle, 0x00FF00FF, 128, LayeredWindowAttributeFlags.Alpha | LayeredWindowAttributeFlags.ColorKey));

        Assert.True(WindowStyleExtensions.SetClickThrough(handle, true));
        Assert.True(User32Api.GetLayeredWindowAttributes(handle, out var colorKey, out var alpha, out var flags));
        Assert.Equal(0x00FF00FFu, colorKey);
        Assert.Equal(128, alpha);
        Assert.Equal(LayeredWindowAttributeFlags.Alpha | LayeredWindowAttributeFlags.ColorKey, flags);
    }

    [StaFact]
    public void SetClickThrough_InvalidWindow_ReturnsFalse()
    {
        IntPtr invalidHandle;
        using (var form = new Form())
        {
            invalidHandle = form.Handle;
        }
        Assert.False(User32Api.IsWindow(invalidHandle));
        Assert.False(WindowStyleExtensions.TryGetExtendedWindowStyle(invalidHandle, out _));
        Assert.False(WindowStyleExtensions.SetClickThrough(invalidHandle, true));
        Assert.False(User32Api.SetLayeredWindowAttributes(invalidHandle, 0, 255, LayeredWindowAttributeFlags.Alpha));
    }
}
