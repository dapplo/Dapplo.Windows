// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Dapplo.Windows.User32.Enums;

namespace Dapplo.Windows.User32.Structs;

/// <summary>
///     The target (the monitor) of a display path, DISPLAYCONFIG_PATH_TARGET_INFO.
///     The adapter id and target id identify the target only until the next restart (or a configuration change), don't persist them,
///     use the device path of <see cref="DisplayConfigTargetDeviceName"/> instead.
///     See <a href="https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-displayconfig_path_target_info">DISPLAYCONFIG_PATH_TARGET_INFO</a>
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct DisplayConfigPathTargetInfo
{
    private readonly Luid _adapterId;
    private readonly uint _id;
    private readonly uint _modeInfoIdx;
    private readonly VideoOutputTechnology _outputTechnology;
    private readonly DisplayConfigRotation _rotation;
    private readonly DisplayConfigScaling _scaling;
    private readonly DisplayConfigRational _refreshRate;
    private readonly DisplayConfigScanLineOrdering _scanLineOrdering;
    private readonly int _targetAvailable;
    private readonly uint _statusFlags;

    /// <summary>
    ///     The adapter of the target, only valid until the next restart.
    /// </summary>
    public Luid AdapterId => _adapterId;

    /// <summary>
    ///     The id of the target on the adapter.
    /// </summary>
    public uint Id => _id;

    /// <summary>
    ///     The index into the mode array, or with QDC_VIRTUAL_MODE_AWARE the desktop mode index (low 16 bits) and target mode index (high 16 bits).
    ///     0xFFFFFFFF when there is no mode.
    /// </summary>
    public uint ModeInfoIndex => _modeInfoIdx;

    /// <summary>
    ///     The connector of the target
    /// </summary>
    public VideoOutputTechnology OutputTechnology => _outputTechnology;

    /// <summary>
    ///     The rotation of the target
    /// </summary>
    public DisplayConfigRotation Rotation => _rotation;

    /// <summary>
    ///     How the source is scaled to the target
    /// </summary>
    public DisplayConfigScaling Scaling => _scaling;

    /// <summary>
    ///     The refresh rate of the target
    /// </summary>
    public DisplayConfigRational RefreshRate => _refreshRate;

    /// <summary>
    ///     The scan line ordering of the output
    /// </summary>
    public DisplayConfigScanLineOrdering ScanLineOrdering => _scanLineOrdering;

    /// <summary>
    ///     True when the target is available, which is only valid for paths of QDC_ALL_PATHS
    /// </summary>
    public bool TargetAvailable => _targetAvailable != 0;

    /// <summary>
    ///     The DISPLAYCONFIG_TARGET_* status flags (in use, forcible, forced, ...)
    /// </summary>
    public uint StatusFlags => _statusFlags;
}
