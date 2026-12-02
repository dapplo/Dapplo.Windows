// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using Dapplo.Windows.Common.Structs;

namespace Dapplo.Windows.Automation;

/// <summary>
///     Where a tracked UI Automation element is now, a value of <see cref="UiAutomationTracker.Track(IntPtr, UiAutomationArea)"/>
/// </summary>
public readonly struct UiAutomationTrackedBounds : IEquatable<UiAutomationTrackedBounds>
{
    /// <summary>
    ///     Create a value, e.g. for a test
    /// </summary>
    /// <param name="bounds">NativeRect where the element is, screen pixels</param>
    /// <param name="visibleBounds">NativeRect with the visible part, empty when it isn't visible</param>
    /// <param name="isOffscreen">bool, UIA_IsOffscreenPropertyId</param>
    public UiAutomationTrackedBounds(NativeRect bounds, NativeRect visibleBounds, bool isOffscreen)
    {
        Bounds = bounds;
        VisibleBounds = visibleBounds.IsEmpty ? NativeRect.Empty : visibleBounds;
        IsOffscreen = isOffscreen;
    }

    /// <summary>
    ///     Where the element is now, screen pixels (physical pixels for a per-monitor DPI aware process). May be partly or completely outside
    ///     the viewport of the scrollable area it is in, and outside the window.
    /// </summary>
    public NativeRect Bounds { get; }

    /// <summary>
    ///     <see cref="Bounds"/> clipped to the viewport of the nearest scrollable ancestor and to the window; <see cref="NativeRect.Empty"/>
    ///     when the element isn't visible (scrolled out of view, or <see cref="IsOffscreen"/>)
    /// </summary>
    public NativeRect VisibleBounds { get; }

    /// <summary>
    ///     UIA_IsOffscreenPropertyId of the element: true when the provider says it is scrolled out of view, collapsed or hidden
    /// </summary>
    public bool IsOffscreen { get; }

    /// <summary>
    ///     True when part of the element is visible (<see cref="VisibleBounds"/> isn't empty)
    /// </summary>
    public bool IsVisible => !VisibleBounds.IsEmpty;

    /// <inheritdoc />
    public bool Equals(UiAutomationTrackedBounds other) => Bounds == other.Bounds && VisibleBounds == other.VisibleBounds && IsOffscreen == other.IsOffscreen;

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is UiAutomationTrackedBounds other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return (Bounds.GetHashCode() * 397 ^ VisibleBounds.GetHashCode()) * 397 ^ (IsOffscreen ? 1 : 0);
        }
    }

    /// <summary>Equality</summary>
    public static bool operator ==(UiAutomationTrackedBounds left, UiAutomationTrackedBounds right) => left.Equals(right);

    /// <summary>Inequality</summary>
    public static bool operator !=(UiAutomationTrackedBounds left, UiAutomationTrackedBounds right) => !left.Equals(right);

    /// <inheritdoc />
    public override string ToString() => $"UiAutomationTrackedBounds {{Bounds: {Bounds}; VisibleBounds: {VisibleBounds}; IsOffscreen: {IsOffscreen}}}";
}
