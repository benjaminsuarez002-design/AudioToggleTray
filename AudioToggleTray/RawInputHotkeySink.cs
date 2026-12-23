using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class RawInputHotkeySink : NativeWindow, IDisposable
{
	private struct RAWINPUTDEVICE
	{
		public ushort usUsagePage;

		public ushort usUsage;

		public uint dwFlags;

		public IntPtr hwndTarget;
	}

	private struct RAWINPUTHEADER
	{
		public uint dwType;

		public uint dwSize;

		public IntPtr hDevice;

		public IntPtr wParam;
	}

	private struct RAWKEYBOARD
	{
		public ushort MakeCode;

		public ushort Flags;

		public ushort Reserved;

		public ushort VKey;

		public uint Message;

		public uint ExtraInformation;
	}

	private struct RAWINPUT
	{
		public RAWINPUTHEADER header;

		public RAWKEYBOARD keyboard;
	}

	private const int WM_INPUT = 255;

	private const int WM_KEYDOWN = 256;

	private const int WM_SYSKEYDOWN = 260;

	private const uint RID_INPUT = 268435459u;

	private const uint RIM_TYPEKEYBOARD = 1u;

	private const uint RIDEV_REMOVE = 1u;

	private const uint RIDEV_INPUTSINK = 256u;

	private readonly Func<int> getVirtualKey;

	private readonly Action pressed;

	private bool installed;

	public RawInputHotkeySink(Func<int> getVirtualKey, Action pressed)
	{
		this.getVirtualKey = getVirtualKey;
		this.pressed = pressed;
	}

	public void Install()
	{
		if (base.Handle == IntPtr.Zero)
		{
			CreateHandle(new CreateParams());
		}
		RAWINPUTDEVICE[] array = new RAWINPUTDEVICE[1];
		array[0].usUsagePage = 1;
		array[0].usUsage = 6;
		array[0].dwFlags = 256u;
		array[0].hwndTarget = base.Handle;
		if (!RegisterRawInputDevices(array, (uint)array.Length, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))))
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "No se pudo registrar Raw Input para la tecla");
		}
		installed = true;
	}

	public void Dispose()
	{
		if (installed)
		{
			RAWINPUTDEVICE[] array = new RAWINPUTDEVICE[1];
			array[0].usUsagePage = 1;
			array[0].usUsage = 6;
			array[0].dwFlags = 1u;
			array[0].hwndTarget = IntPtr.Zero;
			RegisterRawInputDevices(array, (uint)array.Length, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)));
			installed = false;
		}
		if (base.Handle != IntPtr.Zero)
		{
			DestroyHandle();
		}
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 255)
		{
			HandleRawInput(m.LParam);
		}
		base.WndProc(ref m);
	}

	private bool held; private void HandleRawInput(IntPtr rawInputHandle)
	{
		uint pcbSize = 0u;
		uint cbSizeHeader = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER));
		if (GetRawInputData(rawInputHandle, 268435459u, IntPtr.Zero, ref pcbSize, cbSizeHeader) != 0 || pcbSize == 0)
		{
			return;
		}
		IntPtr intPtr = Marshal.AllocHGlobal((int)pcbSize);
		try
		{
			uint rawInputData = GetRawInputData(rawInputHandle, 268435459u, intPtr, ref pcbSize, cbSizeHeader);
			if (rawInputData != uint.MaxValue)
			{
				RAWINPUT rAWINPUT = (RAWINPUT)Marshal.PtrToStructure(intPtr, typeof(RAWINPUT));
				if (rAWINPUT.header.dwType == 1 && rAWINPUT.keyboard.VKey == getVirtualKey())
				{
					bool down = rAWINPUT.keyboard.Message == 256 || rAWINPUT.keyboard.Message == 260; if (down && !held) pressed(); held = down;
				}
			}
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterRawInputDevices([In] RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, uint cbSizeHeader);
}

