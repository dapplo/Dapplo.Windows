// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     How <see cref="User32Api.PeekMessage"/> handles the messages,
///     see <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-peekmessagew">PeekMessageW</a>.
/// </summary>
[Flags]
public enum PeekMessageFlags : uint
{
    /// <summary>
    ///     PM_NOREMOVE: Messages are not removed from the queue after processing by PeekMessage.
    /// </summary>
    NoRemove = 0x0000,

    /// <summary>
    ///     PM_REMOVE: Messages are removed from the queue after processing by PeekMessage.
    /// </summary>
    Remove = 0x0001,

    /// <summary>
    ///     PM_NOYIELD: Prevents the system from releasing any thread that is waiting for the caller to go idle.
    /// </summary>
    NoYield = 0x0002
}
