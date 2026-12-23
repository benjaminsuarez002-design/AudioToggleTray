using System.Runtime.InteropServices;

namespace AudioToggleTray;

[ComImport]
[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyStore
{
	[PreserveSig]
	int GetCount(out uint cProps);

	[PreserveSig]
	int GetAt(uint iProp, out PROPERTYKEY pkey);

	[PreserveSig]
	int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);

	[PreserveSig]
	int SetValue(ref PROPERTYKEY key, ref PROPVARIANT propvar);

	[PreserveSig]
	int Commit();
}
