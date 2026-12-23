using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AudioToggleTray;

internal sealed class KeyboardHook : IDisposable
{
	private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

	private struct KBDLLHOOKSTRUCT
	{
		public int vkCode;

		public int scanCode;

		public int flags;

		public int time;

		public IntPtr dwExtraInfo;
	}

	private const int WH_KEYBOARD_LL = 13;

	private const int WM_KEYDOWN = 256;

	private const int WM_KEYUP = 257;

	private const int WM_SYSKEYDOWN = 260;

	private const int WM_SYSKEYUP = 261;

	private readonly LowLevelKeyboardProc proc;

	private readonly Func<int> getVirtualKey;

	private readonly Action pressed;

	private IntPtr hookId = IntPtr.Zero;

	private bool hotkeyIsDown;

	public KeyboardHook(Func<int> getVirtualKey, Action pressed)
	{
		this.getVirtualKey = getVirtualKey;
		this.pressed = pressed;
		proc = HookCallback;
	}

	public void Install()
	{
		if (hookId != IntPtr.Zero)
		{
			return;
		}
		using Process process = Process.GetCurrentProcess();
		using ProcessModule processModule = process.MainModule;
		hookId = SetWindowsHookEx(13, proc, GetModuleHandle(processModule.ModuleName), 0u);
		if (hookId == IntPtr.Zero)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "No se pudo instalar el capturador global de tecla");
		}
	}

	public void Dispose()
	{
		if (hookId != IntPtr.Zero)
		{
			UnhookWindowsHookEx(hookId);
			hookId = IntPtr.Zero;
		}
	}

	private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
	{
		if (nCode >= 0)
		{
			int num = wParam.ToInt32();
			if (((KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT))).vkCode == getVirtualKey())
			{
				switch (num)
				{
				case 256:
				case 260:
					if (!hotkeyIsDown)
					{
						hotkeyIsDown = true;
						pressed();
					}
					return new IntPtr(1);
				case 257:
				case 261:
					hotkeyIsDown = false;
					return new IntPtr(1);
				default:
					return new IntPtr(1);
				}
			}
		}
		return CallNextHookEx(hookId, nCode, wParam, lParam);
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool UnhookWindowsHookEx(IntPtr hhk);

	[DllImport("user32.dll")]
	private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

	[DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
	private static extern IntPtr GetModuleHandle(string lpModuleName);
}
