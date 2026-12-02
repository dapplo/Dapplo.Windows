// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using Dapplo.Windows.Common.Extensions;
using Dapplo.Windows.Common.Structs;

namespace Dapplo.Windows.Automation;

/// <summary>
///     Where a tracked text range (a word or a line) is now, a value of <see cref="UiAutomationTracker.TrackText(IntPtr, NativeRect)"/>
/// </summary>
public sealed class UiAutomationTrackedText : IEquatable<UiAutomationTrackedText>
{
    private static readonly IReadOnlyList<NativeRect> NoRectangles = Array.Empty<NativeRect>();

    /// <summary>
    ///     Create a value, e.g. for a test
    /// </summary>
    /// <param name="text">string with the text of the range</param>
    /// <param name="rectangles">the rectangles of the range, one per line, screen pixels; null for none</param>
    /// <param name="visibleBounds">NativeRect with the visible part, empty when it isn't visible</param>
    public UiAutomationTrackedText(string text, IReadOnlyList<NativeRect> rectangles, NativeRect visibleBounds)
    {
        Text = text ?? string.Empty;
        Rectangles = rectangles ?? NoRectangles;
        var bounds = NativeRect.Empty;
        foreach (var rectangle in Rectangles)
        {
            bounds = bounds.Union(rectangle);
        }
        Bounds = bounds;
        VisibleBounds = visibleBounds.IsEmpty ? NativeRect.Empty : visibleBounds;
    }

    /// <summary>
    ///     The text of the range, as it was when tracking started
    /// </summary>
    public string Text { get; }

    /// <summary>
    ///     The rectangles of the range (IUIAutomationTextRange::GetBoundingRectangles), one per line, screen pixels; empty when the provider
    ///     reports none (most providers report none for text which is scrolled out of view)
    /// </summary>
    public IReadOnlyList<NativeRect> Rectangles { get; }

    /// <summary>
    ///     The union of <see cref="Rectangles"/>, <see cref="NativeRect.Empty"/> when there are none
    /// </summary>
    public NativeRect Bounds { get; }

    /// <summary>
    ///     <see cref="Bounds"/> clipped to the viewport of the nearest scrollable element and to the window, empty when the text isn't visible
    /// </summary>
    public NativeRect VisibleBounds { get; }

    /// <summary>
    ///     True when part of the text is visible (<see cref="VisibleBounds"/> isn't empty)
    /// </summary>
    public bool IsVisible => !VisibleBounds.IsEmpty;

    /// <inheritdoc />
    public bool Equals(UiAutomationTrackedText other)
    {
        if (other is null)
        {
            return false;
        }
        if (ReferenceEquals(this, other))
        {
            return true;
        }
        if (VisibleBounds != other.VisibleBounds || Rectangles.Count != other.Rectangles.Count || Text != other.Text)
        {
            return false;
        }
        for (var index = 0; index < Rectangles.Count; index++)
        {
            if (Rectangles[index] != other.Rectangles[index])
            {
                return false;
            }
        }
        return true;
    }

    /// <inheritdoc />
    public override bool Equals(object obj) => Equals(obj as UiAutomationTrackedText);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return (Bounds.GetHashCode() * 397 ^ VisibleBounds.GetHashCode()) * 397 ^ Rectangles.Count;
        }
    }

    /// <inheritdoc />
    public override string ToString() => $"UiAutomationTrackedText {{Bounds: {Bounds}; VisibleBounds: {VisibleBounds}; Rectangles: {Rectangles.Count}; Length: {Text.Length}}}";
}
