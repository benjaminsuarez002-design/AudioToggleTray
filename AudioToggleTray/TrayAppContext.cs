using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class TrayAppContext : ApplicationContext
{
	private readonly NotifyIcon notifyIcon;

	private readonly KeyboardHook keyboardHook;

	private readonly RawInputHotkeySink rawInputHotkeySink;

	private readonly SystemHotkeySink systemHotkeySink;

	private readonly AudioDeviceManager audioDeviceManager;

	private readonly Icon appIcon;

	private readonly ContextMenuStrip menu;

	private readonly SynchronizationContext uiContext;

	private readonly Control uiInvoker;

	private readonly EventWaitHandle wakeEvent;

	private readonly RegisteredWaitHandle wakeRegistration;

	private readonly System.Windows.Forms.Timer notificationTimer;

	private readonly object switchLock = new object();

	private SettingsForm settingsForm;

	private PendingBalloon pendingBalloon;

	private bool keepMenuOpenAfterF12Click;

	private System.Threading.Timer watcher; private int lastHotkeyTick;

	private volatile bool switchInProgress;

	public TrayAppContext(string wakeEventName, bool showSettingsOnStart = false)
	{
		uiContext = SynchronizationContext.Current;
		audioDeviceManager = new AudioDeviceManager();
		appIcon = LoadAppIcon();
		uiInvoker = new Control();
		_ = uiInvoker.Handle;
		notificationTimer = new System.Windows.Forms.Timer();
		notificationTimer.Interval = 350;
		System.Windows.Forms.Timer timer = notificationTimer;
		EventHandler value = delegate
		{
			ShowPendingBalloon();
		};
		timer.Tick += value;
		wakeEvent = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, wakeEventName);
		wakeRegistration = ThreadPool.RegisterWaitForSingleObject(wakeEvent, delegate
		{
			ShowSettingsWindow();
		}, null, -1, executeOnlyOnce: false);
		notifyIcon = new NotifyIcon();
		notifyIcon.Icon = appIcon;
		notifyIcon.Text = BuildTrayText();
		notifyIcon.Visible = true;
		menu = new ContextMenuStrip();
		menu.Opening += delegate
		{
			RebuildMenu();
		};
		menu.Closing += OnMenuClosing;
		notifyIcon.ContextMenuStrip = menu;
		notifyIcon.DoubleClick += delegate
		{
			ShowSettingsWindow();
		};
		RebuildMenu();
		keyboardHook = new KeyboardHook(GetHotkeyVirtualKey, OnHotkeyPressed);
		try
		{
			keyboardHook.Install();
			AppLog.Write("Keyboard hook installed.");
		}
		catch (Exception ex)
		{
			AppLog.Write("Keyboard hook failed: " + ex.Message);
			ShowBalloon("F12 no capturado", ex.Message, ToolTipIcon.Warning);
		}
		rawInputHotkeySink = new RawInputHotkeySink(GetHotkeyVirtualKey, OnHotkeyPressed);
		try
		{
			rawInputHotkeySink.Install();
			AppLog.Write("Raw input hotkey sink installed.");
		}
		catch (Exception ex2)
		{
			AppLog.Write("Raw input hotkey sink failed: " + ex2.Message);
		}
		systemHotkeySink = new SystemHotkeySink(OnHotkeyPressed);
		ApplyHotkeySettings();
		AppLog.Write("Application started.");
		Rescan(notify: false);
if(watcher==null) watcher=new System.Threading.Timer(_=>{
 if(!Monitor.TryEnter(switchLock)) return;
 try { audioDeviceManager.WatchAudio(); }
 catch(Exception ex){ AppLog.Write(ex.Message); }
 finally { Monitor.Exit(switchLock); }
},null,0,700);
		if (showSettingsOnStart)
		{
			ShowSettingsWindow();
		}
	}

	private void RebuildMenu()
	{
		menu.Items.Clear();
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("Abrir ventana");
		toolStripMenuItem.Click += delegate
		{
			ShowSettingsWindow();
		};
		menu.Items.Add(toolStripMenuItem);
		ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem("Cambiar salida ahora");
		toolStripMenuItem2.Click += delegate
		{
			ToggleFromUser();
		};
		menu.Items.Add(toolStripMenuItem2);
		ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem("Escanear dispositivos");
		toolStripMenuItem3.Click += delegate
		{
			Rescan(notify: true);
		};
		menu.Items.Add(toolStripMenuItem3);
		menu.Items.Add(new ToolStripSeparator());
		ToolStripMenuItem toolStripMenuItem4 = new ToolStripMenuItem("Salir");
		toolStripMenuItem4.Click += delegate
		{
			ExitThread();
		};
		menu.Items.Add(toolStripMenuItem4);
	}

	private void ShowSettingsWindow()
	{
		PostToUi(delegate
		{
			ShowSettingsWindowCore();
		});
	}

	private void ShowSettingsWindowCore()
	{
		AppLog.Write("Showing settings window.");
		if (settingsForm == null || settingsForm.IsDisposed)
		{
			settingsForm = new SettingsForm(audioDeviceManager, appIcon, ToggleForWindow, RescanForWindow, ApplyHotkeySettings, ShowBalloon);
			settingsForm.FormClosed += delegate
			{
				settingsForm = null;
			};
		}
		settingsForm.RefreshDevices();
		settingsForm.Show();
		ShowWindow(settingsForm.Handle, 5);
		if (settingsForm.WindowState == FormWindowState.Minimized)
		{
			settingsForm.WindowState = FormWindowState.Normal;
		}
		settingsForm.Activate();
		settingsForm.BringToFront();
		SetForegroundWindow(settingsForm.Handle);
	}

	private ToggleResult ToggleForWindow()
	{
		lock (switchLock)
		{
			ToggleResult toggleResult = audioDeviceManager.ToggleWithRescanRetry();
			AppLog.Write("Window toggle finished. Success=" + toggleResult.Success + ". Message=" + toggleResult.Message);
			return toggleResult;
		}
	}

	private int RescanForWindow()
	{
		int num = audioDeviceManager.RescanActiveDevices();
		AppLog.Write("Window rescan finished. Active render devices=" + num + ".");
		PostRebuildMenu();
		return num;
	}

	private void AddSetOutputItems(ToolStripMenuItem parent, List<AudioDevice> devices, string currentId)
	{
		if (devices.Count == 0)
		{
			ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("No hay salidas activas");
			toolStripMenuItem.Enabled = false;
			parent.DropDownItems.Add(toolStripMenuItem);
			return;
		}
		for (int i = 0; i < devices.Count; i++)
		{
			AudioDevice audioDevice = devices[i];
			bool flag = string.Equals(audioDevice.Id, currentId, StringComparison.OrdinalIgnoreCase);
			ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem(flag ? (audioDevice.Name + " (actual)") : audioDevice.Name);
			toolStripMenuItem2.Checked = flag;
			toolStripMenuItem2.Tag = audioDevice;
			toolStripMenuItem2.Click += delegate(object sender, EventArgs args)
			{
				ToolStripMenuItem toolStripMenuItem3 = (ToolStripMenuItem)sender;
				AudioDevice outputFromMenu = (AudioDevice)toolStripMenuItem3.Tag;
				SetOutputFromMenu(outputFromMenu);
			};
			parent.DropDownItems.Add(toolStripMenuItem2);
		}
	}

	private void AddF12DeviceItems(ToolStripMenuItem parent, List<AudioDevice> devices)
	{
		if (devices.Count == 0)
		{
			ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("No hay salidas activas");
			toolStripMenuItem.Enabled = false;
			parent.DropDownItems.Add(toolStripMenuItem);
			return;
		}
		ToolStripMenuItem toolStripMenuItem2 = new ToolStripMenuItem("Marcar todas");
		toolStripMenuItem2.Click += delegate(object sender, EventArgs args)
		{
			KeepMenuOpenAfterF12Click();
			audioDeviceManager.EnableAllActiveDevices();
			SetSiblingChecks((ToolStripMenuItem)sender, value: true);
			ShowBalloon("F12 actualizado", "Todas las salidas activas quedaron marcadas.", ToolTipIcon.Info);
		};
		parent.DropDownItems.Add(toolStripMenuItem2);
		parent.DropDownItems.Add(new ToolStripSeparator());
		for (int num = 0; num < devices.Count; num++)
		{
			AudioDevice audioDevice = devices[num];
			bool flag = audioDeviceManager.IsDeviceEnabledForHotkey(audioDevice);
			ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem(audioDevice.Name);
			toolStripMenuItem3.Checked = flag;
			toolStripMenuItem3.Tag = audioDevice;
			toolStripMenuItem3.Click += delegate(object sender, EventArgs args)
			{
				ToolStripMenuItem toolStripMenuItem4 = (ToolStripMenuItem)sender;
				AudioDevice device = (AudioDevice)toolStripMenuItem4.Tag;
				ToggleF12Device(toolStripMenuItem4, device);
			};
			parent.DropDownItems.Add(toolStripMenuItem3);
		}
	}

	private void OnMenuClosing(object sender, ToolStripDropDownClosingEventArgs e)
	{
		if (keepMenuOpenAfterF12Click && e.CloseReason == ToolStripDropDownCloseReason.ItemClicked)
		{
			e.Cancel = true;
		}
	}

	private void OnF12DropDownClosing(object sender, ToolStripDropDownClosingEventArgs e)
	{
		if (keepMenuOpenAfterF12Click && e.CloseReason == ToolStripDropDownCloseReason.ItemClicked)
		{
			e.Cancel = true;
		}
	}

	private void KeepMenuOpenAfterF12Click()
	{
		keepMenuOpenAfterF12Click = true;
		PostToUi(delegate
		{
			keepMenuOpenAfterF12Click = false;
		});
	}

	private static void SetSiblingChecks(ToolStripMenuItem clicked, bool value)
	{
		ToolStrip owner = clicked.Owner;
		if (owner == null)
		{
			return;
		}
		foreach (ToolStripItem item in owner.Items)
		{
			if (item is ToolStripMenuItem toolStripMenuItem && toolStripMenuItem.Tag is AudioDevice)
			{
				toolStripMenuItem.Checked = value;
			}
		}
	}

	private void SetOutputFromMenu(AudioDevice device)
	{
		ThreadPool.QueueUserWorkItem(delegate
		{
			try
			{
				ToggleResult toggleResult = audioDeviceManager.SetDefaultDevice(device);
				AppLog.Write("Manual output set. Success=" + toggleResult.Success + ". Message=" + toggleResult.Message);
				PostRebuildMenu();
				ShowBalloon(toggleResult.Success ? "Salida seleccionada" : "No se pudo cambiar", toggleResult.Message, toggleResult.Success ? ToolTipIcon.Info : ToolTipIcon.Warning);
				if (toggleResult.RequiresAttention)
				{
					ShowSettingsWindow();
				}
			}
			catch (Exception ex)
			{
				AppLog.Write("Manual output set failed: " + ex.Message);
				ShowBalloon("Error de audio", ex.Message, ToolTipIcon.Error);
			}
		});
	}

	private void ToggleF12Device(ToolStripMenuItem clicked, AudioDevice device)
	{
		KeepMenuOpenAfterF12Click();
		bool flag = audioDeviceManager.IsDeviceEnabledForHotkey(device);
		if (flag && audioDeviceManager.GetEnabledActiveDeviceCount() <= 1)
		{
			clicked.Checked = true;
			ShowBalloon("F12 necesita una salida", "Deje al menos una salida marcada para F12.", ToolTipIcon.Warning);
		}
		else
		{
			audioDeviceManager.SetDeviceEnabledForHotkey(device.Id, !flag);
			clicked.Checked = !flag;
			ShowBalloon("F12 actualizado", ((!flag) ? "Marcada: " : "Quitada: ") + device.Name, ToolTipIcon.Info);
		}
	}

	private void ToggleNotifications(ToolStripMenuItem item)
	{
		bool flag = !audioDeviceManager.AreNotificationsEnabled();
		audioDeviceManager.SetNotificationsEnabled(flag);
		item.Checked = flag;
		if (flag)
		{
			ShowBalloon("Notificaciones activadas", "AudioToggleTray vuelve a mostrar avisos.", ToolTipIcon.Info);
		}
	}

	private int GetHotkeyVirtualKey()
	{
		return audioDeviceManager.GetHotkeyVirtualKey();
	}

	private void ApplyHotkeySettings()
	{
		PostToUi(delegate
		{
			int hotkeyVirtualKey = audioDeviceManager.GetHotkeyVirtualKey();
			notifyIcon.Text = BuildTrayText();
			if (systemHotkeySink != null)
			{
				bool flag = systemHotkeySink.Register(hotkeyVirtualKey);
				AppLog.Write("System hotkey " + HotkeyNames.GetName(hotkeyVirtualKey) + " register result=" + flag + ".");
			}
		});
	}

	private string BuildTrayText()
	{
		return "Audio Toggle - " + HotkeyNames.GetName(audioDeviceManager.GetHotkeyVirtualKey());
	}

	private void OnHotkeyPressed()
	{
		int tickCount = Environment.TickCount;
		int num = tickCount - lastHotkeyTick;
		if (num < 0 || num >= 250)
		{
			lastHotkeyTick = tickCount;
			AppLog.Write("Hotkey captured: " + HotkeyNames.GetName(audioDeviceManager.GetHotkeyVirtualKey()) + ".");
			ToggleFromUser();
		}
	}

	private void ToggleFromUser()
	{
		if (switchInProgress)
		{
			return;
		}
		switchInProgress = true;
		ThreadPool.QueueUserWorkItem(delegate
		{
			try
			{
				lock (switchLock)
				{
					ToggleResult toggleResult = audioDeviceManager.ToggleWithRescanRetry();
					AppLog.Write("Toggle finished. Success=" + toggleResult.Success + ". Message=" + toggleResult.Message);
					if (toggleResult.Success)
					{
						ShowBalloon("Salida cambiada", toggleResult.Message, ToolTipIcon.Info);
					}
					else
					{
						ShowBalloon("No se pudo cambiar", toggleResult.Message, ToolTipIcon.Warning);
						if (toggleResult.RequiresAttention)
						{
							ShowSettingsWindow();
						}
					}
				}
			}
			catch (Exception ex)
			{
				ShowBalloon("Error de audio", ex.Message, ToolTipIcon.Error);
			}
			finally
			{
				switchInProgress = false;
			}
		});
	}

	private void Rescan(bool notify)
	{
		try
		{
			int num = audioDeviceManager.RescanActiveDevices();
			AppLog.Write("Rescan finished. Active render devices=" + num + ".");
			PostRebuildMenu();
			if (notify)
			{
				ShowBalloon("Dispositivos escaneados", num + " salida(s) activa(s)", ToolTipIcon.Info);
			}
		}
		catch (Exception ex)
		{
			AppLog.Write("Rescan failed: " + ex.Message);
			if (notify)
			{
				ShowBalloon("Error al escanear", ex.Message, ToolTipIcon.Error);
			}
		}
	}

	private void ShowBalloon(string title, string text, ToolTipIcon icon)
	{
		if (audioDeviceManager.AreNotificationsEnabled() || icon != ToolTipIcon.Info)
		{
			PostToUi(delegate
			{
				pendingBalloon = new PendingBalloon(title, text, icon);
				notificationTimer.Stop();
				notificationTimer.Start();
			});
		}
	}

	private void ShowPendingBalloon()
	{
		notificationTimer.Stop();
		PendingBalloon pendingBalloon = this.pendingBalloon;
		this.pendingBalloon = null;
		if (pendingBalloon != null)
		{
			ShowBalloonCore(pendingBalloon);
		}
	}

	private void ShowBalloonCore(PendingBalloon balloon)
	{
		try
		{
			notifyIcon.Visible = false;
			notifyIcon.Visible = true;
			notifyIcon.BalloonTipTitle = balloon.Title;
			notifyIcon.BalloonTipText = balloon.Text;
			notifyIcon.BalloonTipIcon = balloon.Icon;
			notifyIcon.ShowBalloonTip(900);
		}
		catch
		{
		}
	}

	private void PostRebuildMenu()
	{
		PostToUi(delegate
		{
			RebuildMenu();
		});
	}

	private void PostToUi(MethodInvoker action)
	{
		try
		{
			if (uiInvoker != null && !uiInvoker.IsDisposed && uiInvoker.IsHandleCreated)
			{
				uiInvoker.BeginInvoke(action);
				return;
			}
		}
		catch
		{
		}
		if (uiContext != null)
		{
			uiContext.Post(delegate
			{
				action();
			}, null);
		}
		else
		{
			action();
		}
	}

	protected override void ExitThreadCore()
	{
		keyboardHook.Dispose();
		rawInputHotkeySink.Dispose();
		systemHotkeySink.Dispose();
		if (settingsForm != null && !settingsForm.IsDisposed)
		{
			settingsForm.Close();
		}
		if (uiInvoker != null)
		{
			uiInvoker.Dispose();
		}
		notificationTimer.Stop();
		notificationTimer.Dispose();
		notifyIcon.Visible = false;
		notifyIcon.Dispose();
		if (wakeRegistration != null)
		{
			wakeRegistration.Unregister(null);
		}
		if (wakeEvent != null)
		{
			wakeEvent.Dispose();
		}
		if (appIcon != null)
		{
			appIcon.Dispose();
		}
		base.ExitThreadCore();
	}

	private static Icon LoadAppIcon()
	{
		try
		{
			Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
			if (icon != null)
			{
				return icon;
			}
		}
		catch
		{
		}
		return (Icon)SystemIcons.Application.Clone();
	}

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);
}


