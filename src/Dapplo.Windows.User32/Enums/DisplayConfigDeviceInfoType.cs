// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32.Enums;

/// <summary>
///     The kind of information which DisplayConfigGetDeviceInfo retrieves, DISPLAYCONFIG_DEVICE_INFO_TYPE.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ne-wingdi-displayconfig_device_info_type">DISPLAYCONFIG_DEVICE_INFO_TYPE</a>
/// </summary>
public enum DisplayConfigDeviceInfoType : uint
{
    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME: the GDI device name of a source (DISPLAYCONFIG_SOURCE_DEVICE_NAME).
    /// </summary>
    GetSourceName = 1,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME: the monitor name and device path of a target (DISPLAYCONFIG_TARGET_DEVICE_NAME).
    /// </summary>
    GetTargetName = 2,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_PREFERRED_MODE
    /// </summary>
    GetTargetPreferredMode = 3,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_ADAPTER_NAME
    /// </summary>
    GetAdapterName = 4,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_SET_TARGET_PERSISTENCE
    /// </summary>
    SetTargetPersistence = 5,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_BASE_TYPE
    /// </summary>
    GetTargetBaseType = 6,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_SUPPORT_VIRTUAL_RESOLUTION
    /// </summary>
    GetSupportVirtualResolution = 7,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_SET_SUPPORT_VIRTUAL_RESOLUTION
    /// </summary>
    SetSupportVirtualResolution = 8,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO: the advanced color (HDR) state of a target (DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO).
    /// </summary>
    GetAdvancedColorInfo = 9,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_SET_ADVANCED_COLOR_STATE
    /// </summary>
    SetAdvancedColorState = 10,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_SDR_WHITE_LEVEL: the SDR white level of a target in advanced color mode (DISPLAYCONFIG_SDR_WHITE_LEVEL).
    /// </summary>
    GetSdrWhiteLevel = 11,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_GET_MONITOR_SPECIALIZATION
    /// </summary>
    GetMonitorSpecialization = 12,

    /// <summary>
    ///     DISPLAYCONFIG_DEVICE_INFO_SET_MONITOR_SPECIALIZATION
    /// </summary>
    SetMonitorSpecialization = 13
}
