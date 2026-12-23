using System;
using System.Runtime.InteropServices;

namespace AudioToggleTray;

[ComImport]
[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDevice
{
	[PreserveSig]
	int Activate(ref Guid iid, uint dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);

	[PreserveSig]
	int OpenPropertyStore(uint stgmAccess, out IPropertyStore ppProperties);

	[PreserveSig]
	int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

	[PreserveSig]
	int GetState(out uint pdwState);
}
