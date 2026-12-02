// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Runtime.InteropServices;

namespace Dapplo.Windows.Automation.Interop;

/// <summary>
///     The handler for AddPropertyChangedEventHandler (a COM callable wrapper). UI Automation calls it on a thread of its own: it only
///     signals, the element is read on the tracker's thread.
/// </summary>
[ComVisible(true)]
internal sealed class PropertyChangedHandler : IUIAutomationPropertyChangedEventHandler
{
    private readonly Action _changed;

    public PropertyChangedHandler(Action changed)
    {
        _changed = changed;
    }

    public int HandlePropertyChangedEvent(IUIAutomationElement sender, int propertyId, object newValue)
    {
        try
        {
            _changed();
        }
        catch (Exception)
        {
            // Nothing may reach UI Automation
        }
        return UiaConstants.S_OK;
    }
}
