using System;
using System.Runtime.InteropServices;

namespace AudioToggleTray;

internal struct PROPVARIANT
{
	public ushort vt;

	public ushort wReserved1;

	public ushort wReserved2;

	public ushort wReserved3;

	public IntPtr p;

	public string GetStringValue()
	{
		if (vt == 31 && p != IntPtr.Zero)
		{
			return Marshal.PtrToStringUni(p);
		}
		if (vt == 8 && p != IntPtr.Zero)
		{
			return Marshal.PtrToStringBSTR(p);
		}
		return null;
	}
}
