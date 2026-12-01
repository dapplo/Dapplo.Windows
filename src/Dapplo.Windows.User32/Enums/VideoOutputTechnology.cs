// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The connector of a display, DISPLAYCONFIG_VIDEO_OUTPUT_TECHNOLOGY.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ne-wingdi-displayconfig_video_output_technology">DISPLAYCONFIG_VIDEO_OUTPUT_TECHNOLOGY</a>
/// </summary>
public enum VideoOutputTechnology : uint
{
    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_OTHER: a connector type which is none of the others.
    /// </summary>
    Other = 0xFFFFFFFF,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_HD15: VGA connector.
    /// </summary>
    Hd15 = 0,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_SVIDEO: S-video connector.
    /// </summary>
    SVideo = 1,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_COMPOSITE_VIDEO: composite video connector.
    /// </summary>
    CompositeVideo = 2,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_COMPONENT_VIDEO: component video connector.
    /// </summary>
    ComponentVideo = 3,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_DVI: Digital Video Interface (DVI) connector.
    /// </summary>
    Dvi = 4,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_HDMI: High-Definition Multimedia Interface (HDMI) connector.
    /// </summary>
    Hdmi = 5,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_LVDS: Low Voltage Differential Swing (LVDS) or MIPI DSI connector.
    /// </summary>
    Lvds = 6,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_D_JPN: D-Jpn connector.
    /// </summary>
    DJpn = 8,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_SDI: SDI connector.
    /// </summary>
    Sdi = 9,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_DISPLAYPORT_EXTERNAL: external DisplayPort, the display is a separate device.
    /// </summary>
    DisplayPortExternal = 10,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_DISPLAYPORT_EMBEDDED: embedded DisplayPort, e.g. the panel of a laptop.
    /// </summary>
    DisplayPortEmbedded = 11,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_UDI_EXTERNAL: external Unified Display Interface (UDI).
    /// </summary>
    UdiExternal = 12,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_UDI_EMBEDDED: embedded Unified Display Interface (UDI).
    /// </summary>
    UdiEmbedded = 13,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_SDTVDONGLE: a dongle cable that supports standard definition television (SDTV).
    /// </summary>
    SdtvDongle = 14,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_MIRACAST: a Miracast (wireless) display.
    /// </summary>
    Miracast = 15,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_INDIRECT_WIRED: a wired indirect display (e.g. a USB display).
    /// </summary>
    IndirectWired = 16,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_INDIRECT_VIRTUAL: a virtual indirect display.
    /// </summary>
    IndirectVirtual = 17,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_DISPLAYPORT_USB_TUNNEL: DisplayPort over USB-C (tunneled).
    /// </summary>
    DisplayPortUsbTunnel = 18,

    /// <summary>
    ///     DISPLAYCONFIG_OUTPUT_TECHNOLOGY_INTERNAL: the display is connected internally, without a connector the driver can name.
    /// </summary>
    Internal = 0x80000000
}
