// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;

namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The QDC_* flags for GetDisplayConfigBufferSizes and QueryDisplayConfig.
///     See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-querydisplayconfig">QueryDisplayConfig function</a>
/// </summary>
[Flags]
public enum QueryDisplayConfigFlags : uint
{
    /// <summary>
    ///     QDC_ALL_PATHS: all the possible path combinations of sources to targets.
    /// </summary>
    AllPaths = 0x00000001,

    /// <summary>
    ///     QDC_ONLY_ACTIVE_PATHS: only the currently active paths.
    /// </summary>
    OnlyActivePaths = 0x00000002,

    /// <summary>
    ///     QDC_DATABASE_CURRENT: the active paths as defined in the persistence database, this needs a topology id
    ///     and is not supported by <see cref="DisplayConfigApi.TryQueryDisplayConfig"/>.
    /// </summary>
    DatabaseCurrent = 0x00000004,

    /// <summary>
    ///     QDC_VIRTUAL_MODE_AWARE: the caller understands virtual modes (Windows 10 and later).
    /// </summary>
    VirtualModeAware = 0x00000010,

    /// <summary>
    ///     QDC_INCLUDE_HMD: include head-mounted displays.
    /// </summary>
    IncludeHmd = 0x00000020,

    /// <summary>
    ///     QDC_VIRTUAL_REFRESH_RATE_AWARE: the caller understands virtual refresh rates (Windows 11 and later).
    /// </summary>
    VirtualRefreshRateAware = 0x00000040
}
