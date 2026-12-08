// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Dapplo.Windows.Icons.Enums;

/// <summary>
/// The standard (shared) system cursors: the IDC_* values for <c>LoadCursor(NULL, IDC_*)</c>, which are the same numbers as the OCR_* values of <c>SetSystemCursor</c>.
/// Each has a value under <c>HKEY_CURRENT_USER\Control Panel\Cursors</c> with the file of the current pointer scheme, see <see cref="CursorHelper.GetCursorSchemeValueName"/>.
/// </summary>
public enum SystemCursorId
{
    /// <summary>IDC_ARROW / OCR_NORMAL, the normal select pointer (scheme value "Arrow")</summary>
    Arrow = 32512,

    /// <summary>IDC_IBEAM / OCR_IBEAM, text select (scheme value "IBeam")</summary>
    IBeam = 32513,

    /// <summary>IDC_WAIT / OCR_WAIT, busy (scheme value "Wait")</summary>
    Wait = 32514,

    /// <summary>IDC_CROSS / OCR_CROSS, precision select (scheme value "Crosshair")</summary>
    Cross = 32515,

    /// <summary>IDC_UPARROW / OCR_UP, alternate select (scheme value "UpArrow")</summary>
    UpArrow = 32516,

    /// <summary>IDC_SIZENWSE / OCR_SIZENWSE, diagonal resize 1 (scheme value "SizeNWSE")</summary>
    SizeNWSE = 32642,

    /// <summary>IDC_SIZENESW / OCR_SIZENESW, diagonal resize 2 (scheme value "SizeNESW")</summary>
    SizeNESW = 32643,

    /// <summary>IDC_SIZEWE / OCR_SIZEWE, horizontal resize (scheme value "SizeWE")</summary>
    SizeWE = 32644,

    /// <summary>IDC_SIZENS / OCR_SIZENS, vertical resize (scheme value "SizeNS")</summary>
    SizeNS = 32645,

    /// <summary>IDC_SIZEALL / OCR_SIZEALL, move (scheme value "SizeAll")</summary>
    SizeAll = 32646,

    /// <summary>IDC_NO / OCR_NO, unavailable (scheme value "No")</summary>
    No = 32648,

    /// <summary>IDC_HAND / OCR_HAND, link select (scheme value "Hand")</summary>
    Hand = 32649,

    /// <summary>IDC_APPSTARTING / OCR_APPSTARTING, working in background (scheme value "AppStarting")</summary>
    AppStarting = 32650,

    /// <summary>IDC_HELP / OCR_HELP, help select (scheme value "Help")</summary>
    Help = 32651,

    /// <summary>IDC_PIN, location select (scheme value "Pin")</summary>
    Pin = 32671,

    /// <summary>IDC_PERSON, person select (scheme value "Person")</summary>
    Person = 32672
}
