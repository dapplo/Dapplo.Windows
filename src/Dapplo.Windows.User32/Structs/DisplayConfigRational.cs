// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     A fractional value, e.g. a refresh rate, DISPLAYCONFIG_RATIONAL.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_rational">DISPLAYCONFIG_RATIONAL</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct DisplayConfigRational
{
    private readonly uint _numerator;
    private readonly uint _denominator;

    /// <summary>
    ///     The numerator
    /// </summary>
    public uint Numerator => _numerator;

    /// <summary>
    ///     The denominator
    /// </summary>
    public uint Denominator => _denominator;

    /// <summary>
    ///     The value as double, 0 when the denominator is 0
    /// </summary>
    public double ToDouble() => _denominator == 0 ? 0 : (double)_numerator / _denominator;

    /// <inheritdoc />
    public override string ToString() => $"{_numerator}/{_denominator}";
}
