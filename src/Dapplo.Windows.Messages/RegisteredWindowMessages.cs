// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Dapplo.Windows.Messages.Enums;
using static Dapplo.Windows.Messages.Native.MessageNativeMethods;

namespace Dapplo.Windows.Messages;

/// <summary>
/// Registers application defined window messages (RegisterWindowMessage), which are unique on the desktop,
/// and resolves the name of a message id.
/// See <a href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-registerwindowmessagew">RegisterWindowMessageW</a>.
/// </summary>
public static class RegisteredWindowMessages
{
    /// <summary>
    /// Get the name of a window message: for a message registered with <see cref="Register"/> (0xC000 through 0xFFFF) this is the registered name,
    /// for the other messages the name of the <see cref="WindowsMessages"/> value (or the number, when it has no name).
    /// </summary>
    /// <param name="messageId">uint with the message id, e.g. as returned by <see cref="Register"/></param>
    /// <returns>string with the name, null when the id is in the registered range but no message with this id was registered</returns>
    public static string GetName(uint messageId)
    {
        // Not a message which we can resolve
        if (messageId < (uint) WindowsMessages.WM_APPLICATION_STRING)
        {
            return ((WindowsMessages)messageId).ToString();
        }
        // We "abuse" the GetClipboardFormatName to get this information, looks weird but it works
        unsafe
        {
            const int capacity = 256;
            var clipboardFormatName = stackalloc char[capacity];

            int numberOfChars = GetClipboardFormatName(messageId, clipboardFormatName, capacity);
            if (numberOfChars <= 0)
            {
                return null;
            }
            return new string(clipboardFormatName, 0, numberOfChars);

        }
    }

    /// <summary>
    /// Register a window message, which is unique on the desktop: every process which registers the same name gets the same id.
    /// Use this e.g. to communicate between instances of an application with PostMessage / SendMessage.
    /// </summary>
    /// <param name="name">string with the unique name of the message, e.g. "MyApp.ShowMainWindow"</param>
    /// <returns>uint with the message id, in the range 0xC000 through 0xFFFF, or 0 when it failed (use Marshal.GetLastWin32Error for the reason)</returns>
    public static uint Register(string name)
    {
        return RegisterWindowMessage(name);
    }
}
