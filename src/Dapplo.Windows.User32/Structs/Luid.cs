// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Runtime.InteropServices;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     A locally unique identifier (LUID), e.g. of a display adapter.
///     A LUID is only unique until the system restarts, don't persist it.
///     See <a href="https://learn.microsoft.com/windows/win32/api/winnt/ns-winnt-luid">LUID structure</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct Luid : IEquatable<Luid>
{
    private readonly uint _lowPart;
    private readonly int _highPart;

    /// <summary>
    ///     Create a LUID from its parts
    /// </summary>
    /// <param name="lowPart">uint with the low-order bits</param>
    /// <param name="highPart">int with the high-order bits</param>
    public Luid(uint lowPart, int highPart)
    {
        _lowPart = lowPart;
        _highPart = highPart;
    }

    /// <summary>
    ///     The low-order bits
    /// </summary>
    public uint LowPart => _lowPart;

    /// <summary>
    ///     The high-order bits
    /// </summary>
    public int HighPart => _highPart;

    /// <summary>
    ///     The LUID as one 64 bit value
    /// </summary>
    public long ToInt64() => ((long)_highPart << 32) | _lowPart;

    /// <inheritdoc />
    public bool Equals(Luid other) => _lowPart == other._lowPart && _highPart == other._highPart;

    /// <inheritdoc />
    public override bool Equals(object obj) => obj is Luid other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => ToInt64().GetHashCode();

    /// <summary>
    ///     Compare two LUIDs
    /// </summary>
    public static bool operator ==(Luid left, Luid right) => left.Equals(right);

    /// <summary>
    ///     Compare two LUIDs
    /// </summary>
    public static bool operator !=(Luid left, Luid right) => !left.Equals(right);

    /// <inheritdoc />
    public override string ToString() => $"{_highPart:X8}:{_lowPart:X8}";
}
