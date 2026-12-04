// Copyright (c) Dapplo and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using Dapplo.Windows.Shell32.Enums;

namespace Dapplo.Windows.Shell32.Interop;

/// <summary>
/// Exposes methods that retrieve information about a Shell item.
/// See <a href="https://learn.microsoft.com/windows/win32/api/shobjidl_core/nn-shobjidl_core-ishellitem">IShellItem interface</a>
/// </summary>
[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
public interface IShellItem
{
    /// <summary>Binds to a handler for an item as specified by the handler ID value (BHID).</summary>
    /// <param name="pbc">A pointer to an IBindCtx interface on a bind context object, or 0</param>
    /// <param name="bhid">The handler ID (BHID) which specifies the type of handler</param>
    /// <param name="riid">The IID of the object type to retrieve</param>
    /// <param name="ppv">Receives the pointer to the requested interface</param>
    void BindToHandler([In] nint pbc, [In] ref System.Guid bhid, [In] ref System.Guid riid, out nint ppv);
    /// <summary>Gets the parent of an IShellItem object.</summary>
    /// <param name="ppsi">Receives the parent IShellItem</param>
    void GetParent(out IShellItem ppsi);
    /// <summary>Gets the display name of the IShellItem object.</summary>
    /// <param name="sigdnName">The form of the display name, see ShellItemDisplayName</param>
    /// <param name="ppszName">Receives the display name</param>
    void GetDisplayName(ShellItemDisplayName sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
    /// <summary>Gets the requested attributes (SFGAO) of the IShellItem object.</summary>
    /// <param name="sfgaoMask">The SFGAO attributes to retrieve</param>
    /// <param name="psfgaoAttribs">Receives the requested attributes</param>
    void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
    /// <summary>Compares two IShellItem objects.</summary>
    /// <param name="psi">The IShellItem to compare with</param>
    /// <param name="hint">SICHINTF value which specifies how to compare</param>
    /// <param name="piOrder">Receives 0 when the items are the same</param>
    void Compare([In] IShellItem psi, uint hint, out int piOrder);
}
