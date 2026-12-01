// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Dapplo.Windows.User32;

/// <summary>
///     Helper for the fixed character buffers of native structs
/// </summary>
internal static class FixedStrings
{
    /// <summary>
    ///     Create a string of a buffer which is 0 terminated, or not when all characters are used
    /// </summary>
    public static unsafe string ToString(char* buffer, int maxLength)
    {
        var length = 0;
        while (length < maxLength && buffer[length] != '\0')
        {
            length++;
        }
        return new string(buffer, 0, length);
    }
}
