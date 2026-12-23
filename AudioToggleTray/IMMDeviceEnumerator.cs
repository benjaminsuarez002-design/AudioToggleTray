using System;
using System.Runtime.InteropServices;

namespace AudioToggleTray;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
internal interface IMMDeviceEnumerator
{
	[PreserveSig]
	int EnumAudioEndpoints(EDataFlow dataFlow, uint dwStateMask, out IMMDeviceCollection ppDevices);

	[PreserveSig]
	int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppEndpoint);

	[PreserveSig]
	int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);

	[PreserveSig]
	int RegisterEndpointNotificationCallback(IntPtr pClient);

	[PreserveSig]
	int UnregisterEndpointNotificationCallback(IntPtr pClient);
}
