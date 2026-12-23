using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class SettingsForm : Form
{
	private static readonly Color Accent = Color.FromArgb(0, 137, 137);
	private static readonly Color Background = Color.FromArgb(247, 248, 249);
	private static readonly Color Muted = Color.FromArgb(96, 103, 112);
	private readonly AudioDeviceManager audioDeviceManager;
	private readonly Func<ToggleResult> toggleNow;
	private readonly Func<int> rescanDevices;
	private readonly Action hotkeyChanged;
	private readonly Action<string, string, ToolTipIcon> showBalloon;
	private readonly FlowLayoutPanel devicesPanel;
	private readonly List<DeviceRowControl> deviceRows = new List<DeviceRowControl>();
	private readonly ToggleSwitch notificationsBox;
	private readonly ToggleSwitch startupBox;
	private readonly Label hotkeyValueLabel;
	private readonly Label currentNameLabel;
	private readonly Label currentStateLabel;
	private readonly Label statusLabel;
	private readonly Label rotationCountLabel;
	private readonly Button chooseHotkeyButton;
	private readonly Button toggleButton;
	private readonly Button rescanButton;
	private readonly Button markAllButton;
	private bool loading;

	public SettingsForm(AudioDeviceManager manager, Icon icon, Func<ToggleResult> toggle, Func<int> rescan, Action hotkeyChanged, Action<string, string, ToolTipIcon> showBalloon)
	{
		audioDeviceManager = manager;
		toggleNow = toggle;
		rescanDevices = rescan;
		this.hotkeyChanged = hotkeyChanged;
		this.showBalloon = showBalloon;
		Text = "AudioToggleTray";
		Icon = icon;
		StartPosition = FormStartPosition.CenterScreen;
		MinimumSize = new Size(650, 568);
		Size = new Size(700, 618);
		BackColor = Background;
		Font = new Font("Segoe UI", 9f);
		AutoScaleMode = AutoScaleMode.Dpi;

		var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 12), ColumnCount = 1, RowCount = 7, BackColor = Background };
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
		Controls.Add(root);

		var currentCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(16, 8, 14, 8) };
		var current = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Color.Transparent };
		current.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
		current.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		current.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		current.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
		current.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
		currentCard.Controls.Add(current);
		var iconPanel = new DeviceIconPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 12, 4), IconColor = Accent };
		current.Controls.Add(iconPanel, 0, 0);
		current.SetRowSpan(iconPanel, 2);
		var currentCaption = LabelOf("SALIDA ACTUAL", 9f, FontStyle.Bold, Accent);
		currentCaption.Dock = DockStyle.Fill;
		currentCaption.TextAlign = ContentAlignment.BottomLeft;
		current.Controls.Add(currentCaption, 1, 0);
		var currentText = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(0) };
		currentText.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
		currentText.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
		currentNameLabel = LabelOf("Ninguna salida detectada", 12.5f, FontStyle.Bold, Color.FromArgb(24, 27, 31));
		currentNameLabel.Dock = DockStyle.Fill;
		currentNameLabel.AutoEllipsis = true;
		currentNameLabel.TextAlign = ContentAlignment.BottomLeft;
		currentStateLabel = LabelOf("Esperando dispositivos", 9f, FontStyle.Regular, Muted);
		currentStateLabel.Dock = DockStyle.Fill;
		currentText.Controls.Add(currentNameLabel, 0, 0);
		currentText.Controls.Add(currentStateLabel, 0, 1);
		current.Controls.Add(currentText, 1, 1);
		toggleButton = ButtonOf("Siguiente", false);
		toggleButton.Margin = new Padding(12, 10, 0, 0);
		toggleButton.Click += delegate { ToggleNowFromWindow(); };
		current.Controls.Add(toggleButton, 2, 1);
		root.Controls.Add(currentCard, 0, 0);

		var heading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(0) };
		heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		heading.Controls.Add(LabelOf("DISPOSITIVOS EN LA ROTACIÓN", 10f, FontStyle.Bold, Color.FromArgb(35, 39, 44)), 0, 0);
		var helper = LabelOf("La tecla elegida cambia entre los dispositivos marcados", 9f, FontStyle.Regular, Muted);
		helper.Dock = DockStyle.Fill;
		heading.Controls.Add(helper, 0, 1);
		var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = new Padding(0) };
		markAllButton = LinkButton("Marcar todos");
		rescanButton = LinkButton("Escanear");
		markAllButton.Click += delegate { MarkAllDevices(); };
		rescanButton.Click += delegate { RescanFromWindow(); };
		actions.Controls.Add(markAllButton);
		actions.Controls.Add(rescanButton);
		heading.Controls.Add(actions, 1, 0);
		heading.SetRowSpan(actions, 2);
		root.Controls.Add(heading, 0, 1);

		var listCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(1) };
		devicesPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = new Padding(0) };
		devicesPanel.SizeChanged += delegate { ResizeRows(); };
		listCard.Controls.Add(devicesPanel);
		root.Controls.Add(listCard, 0, 2);

		var hotkeyCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(16, 6, 12, 6) };
		var hotkey = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, BackColor = Color.Transparent };
		hotkey.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		hotkey.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		hotkey.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		hotkey.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		var hotkeyTitle = LabelOf("Atajo de teclado", 9.5f, FontStyle.Regular, Color.FromArgb(35, 39, 44));
		hotkeyTitle.Anchor = AnchorStyles.Left;
		hotkey.Controls.Add(hotkeyTitle, 0, 0);
		hotkeyValueLabel = new Label { Size = new Size(60, 28), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), BackColor = Color.FromArgb(242, 244, 246), Margin = new Padding(12, 2, 8, 2), Anchor = AnchorStyles.Right };
		hotkey.Controls.Add(hotkeyValueLabel, 2, 0);
		chooseHotkeyButton = ButtonOf("Cambiar", false);
		chooseHotkeyButton.Click += delegate { ChooseHotkey(); };
		hotkey.Controls.Add(chooseHotkeyButton, 3, 0);
		hotkeyCard.Controls.Add(hotkey);
		root.Controls.Add(hotkeyCard, 0, 3);

		var settingsCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6), Padding = new Padding(16, 2, 12, 2) };
		var settings = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
		settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		settings.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		settings.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
		settings.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
		settings.Controls.Add(SettingText("Mostrar notificaciones", "Avisar al cambiar de salida"), 0, 0);
		settings.Controls.Add(SettingText("Iniciar con Windows", "Mantener la app disponible en la bandeja"), 0, 1);
		notificationsBox = new ToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(8) };
		startupBox = new ToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(8) };
		notificationsBox.CheckedChanged += OnNotificationsChanged;
		startupBox.CheckedChanged += OnStartupChanged;
		settings.Controls.Add(notificationsBox, 1, 0);
		settings.Controls.Add(startupBox, 1, 1);
		settingsCard.Controls.Add(settings);
		root.Controls.Add(settingsCard, 0, 4);

		statusLabel = LabelOf(string.Empty, 8.5f, FontStyle.Regular, Muted);
		statusLabel.Dock = DockStyle.Fill;
		statusLabel.AutoEllipsis = true;
		statusLabel.TextAlign = ContentAlignment.MiddleLeft;
		root.Controls.Add(statusLabel, 0, 5);

		var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent, Margin = new Padding(0) };
		footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		rotationCountLabel = LabelOf("0 dispositivos en la rotación", 9f, FontStyle.Regular, Muted);
		rotationCountLabel.Anchor = AnchorStyles.Left;
		footer.Controls.Add(rotationCountLabel, 0, 0);
		var closeButton = ButtonOf("Cerrar", true);
		closeButton.MinimumSize = new Size(96, 32);
		closeButton.Click += delegate { Hide(); };
		footer.Controls.Add(closeButton, 1, 0);
		root.Controls.Add(footer, 0, 6);

		FormClosing += delegate(object sender, FormClosingEventArgs args) { if (args.CloseReason == CloseReason.UserClosing) { args.Cancel = true; Hide(); } };
	}

	public void RefreshDevices()
	{
		loading = true;
		try
		{
			List<AudioDevice> devices = audioDeviceManager.GetActiveDevices();
			string currentId = audioDeviceManager.GetCurrentDefaultDeviceId();
			devicesPanel.SuspendLayout();
			devicesPanel.Controls.Clear();
			deviceRows.Clear();
			AudioDevice active = null;
			var orderedDevices = new List<AudioDevice>();
			foreach (AudioDevice device in devices)
				if (audioDeviceManager.IsDeviceEnabledForHotkey(device)) orderedDevices.Add(device);
			foreach (AudioDevice device in devices)
				if (!audioDeviceManager.IsDeviceEnabledForHotkey(device)) orderedDevices.Add(device);
			foreach (AudioDevice device in orderedDevices)
			{
				bool isCurrent = string.Equals(device.Id, currentId, StringComparison.OrdinalIgnoreCase);
				if (isCurrent) active = device;
				var row = new DeviceRowControl(device, audioDeviceManager.IsDeviceEnabledForHotkey(device), isCurrent);
				row.RotationChanged += OnRotationChanged;
				row.UseRequested += OnUseRequested;
				deviceRows.Add(row);
				devicesPanel.Controls.Add(row);
			}
			devicesPanel.ResumeLayout();
			ResizeRows();
			currentNameLabel.Text = active == null ? (devices.Count == 0 ? "Ninguna salida detectada" : "Salida actual no detectada") : active.Name;
			currentStateLabel.Text = active == null ? (devices.Count == 0 ? "Pulsa Escanear para actualizar" : "Windows no informó el dispositivo predeterminado") : "Dispositivo activo";
			notificationsBox.Checked = audioDeviceManager.AreNotificationsEnabled();
			startupBox.Checked = StartupManager.IsEnabled();
			hotkeyValueLabel.Text = HotkeyNames.GetName(audioDeviceManager.GetHotkeyVirtualKey());
			UpdateCount();
			List<string> unavailable = audioDeviceManager.GetUnavailableEnabledDeviceNames();
			statusLabel.Text = unavailable.Count > 0 ? "No disponible: " + string.Join(", ", unavailable.ToArray()) : devices.Count + " salida(s) activa(s).";
		}
		finally { loading = false; }
	}

	private void OnRotationChanged(object sender, EventArgs e)
	{
		if (loading || !(sender is DeviceRowControl row)) return;
		if (!row.IsRotationEnabled && CountChecked() == 0)
		{
			loading = true; row.IsRotationEnabled = true; loading = false;
			SetStatus("La rotación necesita al menos una salida marcada.");
			return;
		}
		audioDeviceManager.SetDeviceEnabledForHotkey(row.Device.Id, row.IsRotationEnabled);
		SetStatus((row.IsRotationEnabled ? "Marcada: " : "Quitada: ") + row.Device.Name);
		ReorderRows();
		UpdateCount();
	}

	private void OnUseRequested(object sender, EventArgs e) { if (sender is DeviceRowControl row) UseOutput(row.Device); }
	private void OnNotificationsChanged(object sender, EventArgs e)
	{
		if (loading) return;
		audioDeviceManager.SetNotificationsEnabled(notificationsBox.Checked);
		SetStatus(notificationsBox.Checked ? "Notificaciones activadas." : "Notificaciones desactivadas.");
		if (notificationsBox.Checked) showBalloon("Notificaciones activadas", "AudioToggleTray vuelve a mostrar avisos.", ToolTipIcon.Info);
	}

	private void ChooseHotkey()
	{
		using HotkeyCaptureForm capture = new HotkeyCaptureForm(audioDeviceManager.GetHotkeyVirtualKey());
		if (capture.ShowDialog(this) != DialogResult.OK) return;
		audioDeviceManager.SetHotkeyVirtualKey(capture.SelectedVirtualKey);
		hotkeyChanged();
		hotkeyValueLabel.Text = HotkeyNames.GetName(capture.SelectedVirtualKey);
		SetStatus("Tecla activa: " + hotkeyValueLabel.Text + ".");
	}

	private void OnStartupChanged(object sender, EventArgs e)
	{
		if (loading) return;
		try { StartupManager.SetEnabled(startupBox.Checked); SetStatus(startupBox.Checked ? "Se iniciará con Windows." : "No se iniciará con Windows."); }
		catch (Exception ex) { loading = true; startupBox.Checked = StartupManager.IsEnabled(); loading = false; SetStatus("No pude cambiar el inicio con Windows: " + ex.Message); }
	}

	private void MarkAllDevices()
	{
		audioDeviceManager.EnableAllActiveDevices();
		loading = true; foreach (DeviceRowControl row in deviceRows) row.IsRotationEnabled = true; loading = false;
		ReorderRows(); UpdateCount(); SetStatus("Todas las salidas activas quedaron marcadas.");
	}

	private void UseOutput(AudioDevice selected)
	{
		SetControlsEnabled(false); SetStatus("Cambiando a " + selected.Name + "...");
		ThreadPool.QueueUserWorkItem(delegate
		{
			ToggleResult result;
			try { result = audioDeviceManager.SetDefaultDevice(selected); } catch (Exception ex) { result = new ToggleResult(false, ex.Message); }
			BeginInvoke((MethodInvoker)delegate { SetControlsEnabled(true); RefreshDevices(); SetStatus(result.Message); showBalloon(result.Success ? "Salida seleccionada" : "No se pudo cambiar", result.Message, result.Success ? ToolTipIcon.Info : ToolTipIcon.Warning); });
		});
	}

	private void ToggleNowFromWindow()
	{
		SetControlsEnabled(false); SetStatus("Cambiando a la siguiente salida...");
		ThreadPool.QueueUserWorkItem(delegate
		{
			ToggleResult result;
			try { result = toggleNow(); } catch (Exception ex) { result = new ToggleResult(false, ex.Message); }
			BeginInvoke((MethodInvoker)delegate { SetControlsEnabled(true); RefreshDevices(); SetStatus(result.Message); showBalloon(result.Success ? "Salida cambiada" : "No se pudo cambiar", result.Message, result.Success ? ToolTipIcon.Info : ToolTipIcon.Warning); });
		});
	}

	private void RescanFromWindow()
	{
		SetControlsEnabled(false); SetStatus("Escaneando salidas activas...");
		ThreadPool.QueueUserWorkItem(delegate
		{
			int count = 0; Exception failure = null;
			try { count = rescanDevices(); } catch (Exception ex) { failure = ex; }
			BeginInvoke((MethodInvoker)delegate { SetControlsEnabled(true); RefreshDevices(); SetStatus(failure == null ? count + " salida(s) activa(s)." : "Error al escanear: " + failure.Message); });
		});
	}

	private int CountChecked() { int count = 0; foreach (DeviceRowControl row in deviceRows) if (row.IsRotationEnabled) count++; return count; }
	private void ReorderRows()
	{
		int index = 0;
		foreach (DeviceRowControl row in deviceRows) if (row.IsRotationEnabled) devicesPanel.Controls.SetChildIndex(row, index++);
		foreach (DeviceRowControl row in deviceRows) if (!row.IsRotationEnabled) devicesPanel.Controls.SetChildIndex(row, index++);
		devicesPanel.PerformLayout();
	}
	private void UpdateCount() { int count = CountChecked(); rotationCountLabel.Text = count == 1 ? "1 dispositivo en la rotación" : count + " dispositivos en la rotación"; }
	private void ResizeRows() { int width = Math.Max(100, devicesPanel.ClientSize.Width - (devicesPanel.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0)); foreach (DeviceRowControl row in deviceRows) row.Width = width; }
	private void SetControlsEnabled(bool enabled) { foreach (DeviceRowControl row in deviceRows) row.Enabled = enabled; notificationsBox.Enabled = enabled; startupBox.Enabled = enabled; chooseHotkeyButton.Enabled = enabled; toggleButton.Enabled = enabled; rescanButton.Enabled = enabled; markAllButton.Enabled = enabled; }
	private void SetStatus(string message) => statusLabel.Text = message;

	private static Label LabelOf(string text, float size, FontStyle style, Color color) => new Label { Text = text, AutoSize = true, Font = new Font("Segoe UI", size, style), ForeColor = color, BackColor = Color.Transparent, Margin = new Padding(0) };
	private static Button ButtonOf(string text, bool accent)
	{
		var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(80, 30), FlatStyle = FlatStyle.Flat, BackColor = accent ? Accent : Color.White, ForeColor = accent ? Color.White : Color.FromArgb(35, 39, 44), Cursor = Cursors.Hand, Margin = new Padding(3) };
		button.FlatAppearance.BorderColor = accent ? Accent : Color.FromArgb(202, 207, 213);
		button.FlatAppearance.MouseOverBackColor = accent ? Color.FromArgb(0, 119, 119) : Color.FromArgb(242, 246, 247);
		return button;
	}
	private static Button LinkButton(string text) { var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, ForeColor = Accent, Cursor = Cursors.Hand, Margin = new Padding(2) }; button.FlatAppearance.BorderSize = 0; return button; }
	private static Control SettingText(string title, string subtitle)
	{
		var panel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(0) };
		panel.RowStyles.Add(new RowStyle(SizeType.Percent, 56)); panel.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
		var a = LabelOf(title, 9.5f, FontStyle.Regular, Color.FromArgb(35, 39, 44)); a.Dock = DockStyle.Fill; a.TextAlign = ContentAlignment.BottomLeft;
		var b = LabelOf(subtitle, 8f, FontStyle.Regular, Muted); b.Dock = DockStyle.Fill;
		panel.Controls.Add(a, 0, 0); panel.Controls.Add(b, 0, 1); return panel;
	}
}
