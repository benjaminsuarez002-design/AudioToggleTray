using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class SystemHotkeySink : NativeWindow, IDisposable
{
	private const int WM_HOTKEY = 786;

	private const int HotkeyId = 16724;

	private const uint MOD_NOREPEAT = 16384u;

	private readonly Action pressed;

	private bool registered;

	public SystemHotkeySink(Action pressed)
	{
		this.pressed = pressed;
		CreateHandle(new CreateParams());
	}

	public bool Register(int virtualKey)
	{
		UnregisterCurrent();
		if (base.Handle == IntPtr.Zero)
		{
			CreateHandle(new CreateParams());
		}
		if (virtualKey == 123) return false; registered = RegisterHotKey(base.Handle, 16724, 16384u, (uint)virtualKey);
		if (!registered)
		{
			int lastWin32Error = Marshal.GetLastWin32Error();
			AppLog.Write("RegisterHotKey failed for " + HotkeyNames.GetName(virtualKey) + ": " + lastWin32Error + ".");
		}
		return registered;
	}

	public void Dispose()
	{
		UnregisterCurrent();
		if (base.Handle != IntPtr.Zero)
		{
			DestroyHandle();
		}
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 786)
		{
			pressed();
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	private void UnregisterCurrent()
	{
		if (registered && base.Handle != IntPtr.Zero)
		{
			UnregisterHotKey(base.Handle, 16724);
			registered = false;
		}
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}

