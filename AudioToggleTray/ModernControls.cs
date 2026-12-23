using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class CardPanel : Panel
{
	public CardPanel() { BackColor = Color.White; DoubleBuffered = true; ResizeRedraw = true; }
	protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using var pen = new Pen(Color.FromArgb(218, 222, 226)); e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1); }
}

internal sealed class DeviceIconPanel : Panel
{
	public Color IconColor { get; set; } = Color.FromArgb(0, 137, 137);
	public DeviceIconPanel() { DoubleBuffered = true; BackColor = Color.Transparent; MinimumSize = new Size(40, 40); }
	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		var rect = new Rectangle(3, 3, Width - 7, Height - 7);
		using (var bg = new SolidBrush(Color.FromArgb(239, 248, 248))) e.Graphics.FillEllipse(bg, rect);
		int x = rect.Left + rect.Width / 3, y = rect.Top + rect.Height / 2;
		Point[] speaker = { new Point(x - 7, y - 5), new Point(x - 2, y - 5), new Point(x + 5, y - 11), new Point(x + 5, y + 11), new Point(x - 2, y + 5), new Point(x - 7, y + 5) };
		using (var brush = new SolidBrush(IconColor)) e.Graphics.FillPolygon(brush, speaker);
		using var pen = new Pen(IconColor, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
		e.Graphics.DrawArc(pen, x + 2, y - 9, 16, 18, -55, 110);
	}
}

internal sealed class ToggleSwitch : CheckBox
{
	private static readonly Color Accent = Color.FromArgb(0, 137, 137);
	public ToggleSwitch()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		AutoSize = false;
		Size = MinimumSize = MaximumSize = new Size(44, 24);
		Cursor = Cursors.Hand;
		Text = string.Empty;
		TabStop = false;
		BackColor = Color.White;
		UseVisualStyleBackColor = false;
	}
	protected override void OnPaint(PaintEventArgs e)
	{
		e.Graphics.Clear(BackColor);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Color track = !Enabled ? Color.FromArgb(210, 213, 216) : Checked ? Accent : Color.FromArgb(175, 181, 187);
		using (var brush = new SolidBrush(track)) e.Graphics.FillEllipse(brush, 0, 2, Height - 5, Height - 5);
		using (var brush = new SolidBrush(track)) e.Graphics.FillEllipse(brush, Width - Height + 4, 2, Height - 5, Height - 5);
		using (var brush = new SolidBrush(track)) e.Graphics.FillRectangle(brush, Height / 2 - 2, 2, Width - Height + 5, Height - 5);
		int d = Height - 8, x = Checked ? Width - d - 4 : 4;
		using var knob = new SolidBrush(Color.White); e.Graphics.FillEllipse(knob, x, 4, d, d);
	}
	protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
	protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
}

internal sealed class DeviceRowControl : UserControl
{
	private static readonly Color Accent = Color.FromArgb(0, 137, 137);
	private readonly CheckBox rotationCheck;
	private readonly bool current;
	public AudioDevice Device { get; }
	public bool IsRotationEnabled { get => rotationCheck.Checked; set => rotationCheck.Checked = value; }
	public event EventHandler RotationChanged;
	public event EventHandler UseRequested;

	public DeviceRowControl(AudioDevice device, bool enabled, bool isCurrent)
	{
		Device = device; current = isCurrent; Height = 62; Margin = new Padding(0); Padding = new Padding(12, 5, 12, 5); BackColor = isCurrent ? Color.FromArgb(239, 249, 249) : Color.White; DoubleBuffered = true;
		var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(0) };
		layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 74));
		layout.RowStyles.Add(new RowStyle(SizeType.Percent, 52)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 48)); Controls.Add(layout);
		rotationCheck = new CheckBox { Checked = enabled, AutoSize = true, Anchor = AnchorStyles.Left, Cursor = Cursors.Hand, Margin = new Padding(0) };
		rotationCheck.CheckedChanged += delegate { RotationChanged?.Invoke(this, EventArgs.Empty); }; layout.Controls.Add(rotationCheck, 0, 0); layout.SetRowSpan(rotationCheck, 2);
		var icon = new DeviceIconPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 1, 8, 1), IconColor = isCurrent ? Accent : Color.FromArgb(75, 81, 88) }; layout.Controls.Add(icon, 1, 0); layout.SetRowSpan(icon, 2);
		SplitName(device.Name, out string primary, out string secondary);
		var name = new Label { Text = primary, Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.BottomLeft, Font = new Font("Segoe UI", 9.75f, FontStyle.Bold), ForeColor = Color.FromArgb(30, 34, 38), BackColor = Color.Transparent, Margin = new Padding(0) };
		var detail = new Label { Text = secondary, Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.TopLeft, Font = new Font("Segoe UI", 8.25f), ForeColor = Color.FromArgb(101, 108, 116), BackColor = Color.Transparent, Margin = new Padding(0) };
		layout.Controls.Add(name, 2, 0); layout.Controls.Add(detail, 2, 1);
		if (isCurrent) { var badge = new Label { Text = "ACTUAL", AutoSize = true, Anchor = AnchorStyles.Right, BackColor = Color.White, ForeColor = Accent, Font = new Font("Segoe UI", 8f, FontStyle.Bold), Padding = new Padding(7, 3, 7, 3), Margin = new Padding(6, 0, 6, 0) }; layout.Controls.Add(badge, 3, 0); layout.SetRowSpan(badge, 2); }
		var use = new Button { Text = isCurrent ? "En uso" : "Usar", Dock = DockStyle.Fill, Margin = new Padding(8, 5, 0, 5), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = isCurrent ? Color.FromArgb(125, 130, 136) : Color.FromArgb(35, 39, 44), Enabled = !isCurrent, Cursor = isCurrent ? Cursors.Default : Cursors.Hand };
		use.FlatAppearance.BorderColor = Color.FromArgb(201, 206, 211); use.Click += delegate { UseRequested?.Invoke(this, EventArgs.Empty); }; layout.Controls.Add(use, 4, 0); layout.SetRowSpan(use, 2);
	}
	protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using var pen = new Pen(current ? Color.FromArgb(180, 224, 224) : Color.FromArgb(232, 234, 237)); e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1); }
	private static void SplitName(string source, out string primary, out string secondary)
	{
		primary = source ?? "Dispositivo de audio"; secondary = "Dispositivo de salida"; int open = primary.LastIndexOf(" (", StringComparison.Ordinal);
		if (open > 0 && primary.EndsWith(")", StringComparison.Ordinal)) { secondary = primary.Substring(open + 2, primary.Length - open - 3); primary = primary.Substring(0, open); }
	}
}
