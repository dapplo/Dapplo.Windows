// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace Dapplo.Windows.Shell32.Interop;

/// <summary>
/// Exposes methods that allow access to the items in a collection of Shell items.
/// See <a href="https://learn.microsoft.com/windows/win32/api/shobjidl_core/nn-shobjidl_core-ishellitemarray">IShellItemArray interface</a>
/// </summary>
[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("B63EA76D-1F85-456F-A19C-48159EFA858B")]
public interface IShellItemArray
{
    /// <summary>Binds to an object by means of the specified handler.</summary>
    /// <param name="pbc">A pointer to an IBindCtx interface on a bind context object, or 0</param>
    /// <param name="bhid">The handler ID (BHID)</param>
    /// <param name="riid">The IID of the object type to retrieve</param>
    /// <param name="ppvOut">Receives the pointer to the requested interface</param>
    void BindToHandler([In] nint pbc, [In] ref System.Guid bhid, [In] ref System.Guid riid, out nint ppvOut);
    /// <summary>Gets a property store.</summary>
    /// <param name="flags">GETPROPERTYSTOREFLAGS</param>
    /// <param name="riid">The IID of the object type to retrieve</param>
    /// <param name="ppv">Receives the pointer to the requested interface</param>
    void GetPropertyStore(int flags, [In] ref System.Guid riid, out nint ppv);
    /// <summary>Gets a property description list for the items in the shell item array.</summary>
    /// <param name="keyType">A reference to the PROPERTYKEY</param>
    /// <param name="riid">The IID of the interface to retrieve</param>
    /// <param name="ppv">Receives the pointer to the requested interface</param>
    void GetPropertyDescriptionList([In] nint keyType, [In] ref System.Guid riid, out nint ppv);
    /// <summary>Gets the attributes of the set of items contained in an IShellItemArray.</summary>
    /// <param name="attribFlags">SIATTRIBFLAGS, how to combine the attributes</param>
    /// <param name="sfgaoMask">The SFGAO attributes to retrieve</param>
    /// <param name="psfgaoAttribs">Receives the attributes</param>
    void GetAttributes(uint attribFlags, uint sfgaoMask, out uint psfgaoAttribs);
    /// <summary>Gets the number of items in the given IShellItem array.</summary>
    /// <param name="pdwNumItems">Receives the number of items</param>
    void GetCount(out uint pdwNumItems);
    /// <summary>Gets the item at the given index in the IShellItemArray.</summary>
    /// <param name="dwIndex">The index of the item</param>
    /// <param name="ppsi">Receives the IShellItem</param>
    void GetItemAt(uint dwIndex, out IShellItem ppsi);
    /// <summary>Gets an enumerator of the items in the array.</summary>
    /// <param name="ppenumShellItems">Receives the IEnumShellItems pointer</param>
    void EnumItems(out nint ppenumShellItems);
}
