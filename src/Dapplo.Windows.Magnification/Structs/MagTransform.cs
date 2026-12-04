// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace Dapplo.Windows.Magnification.Structs;

/// <summary>
///     The transformation matrix of a magnifier control, a 3x3 matrix of floats in row order.
///     For a magnification by a factor use <see cref="Scale"/>: the factor in M11 and M22, 1 in M33.
///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/ns-magnification-magtransform">MAGTRANSFORM structure</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct MagTransform
{
#pragma warning disable 1591
    public float M11, M12, M13;
    public float M21, M22, M23;
    public float M31, M32, M33;
#pragma warning restore 1591

    /// <summary>
    ///     The transformation which magnifies by a factor
    /// </summary>
    /// <param name="factor">float with the magnification factor, 1 is no magnification</param>
    /// <returns>MagTransform</returns>
    public static MagTransform Scale(float factor) => new MagTransform { M11 = factor, M22 = factor, M33 = 1 };

    /// <summary>
    ///     The identity transformation, no magnification
    /// </summary>
    public static MagTransform Identity => Scale(1);
}
