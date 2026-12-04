// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Dapplo.Windows.Magnification.Enums;

/// <summary>
///     The filter mode of <see cref="MagnificationApi.MagSetWindowFilterList"/>.
///     See <a href="https://learn.microsoft.com/windows/win32/api/magnification/nf-magnification-magsetwindowfilterlist">MagSetWindowFilterList function</a>
/// </summary>
public enum MagnifierFilterMode
{
    /// <summary>
    ///     MW_FILTERMODE_EXCLUDE: Exclude the windows from magnification.
    /// </summary>
    Exclude = 0,

    /// <summary>
    ///     MW_FILTERMODE_INCLUDE: Magnify the windows. This value is not supported on Windows 7 or newer.
    /// </summary>
    Include = 1
}
