using System.Drawing;
using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class HotkeyCaptureForm : Form
{
	private readonly Label keyLabel;

	public int SelectedVirtualKey { get; private set; }

	public HotkeyCaptureForm(int currentVirtualKey)
	{
		SelectedVirtualKey = currentVirtualKey;
		Text = "Elegir tecla";
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.ShowInTaskbar = false;
		base.KeyPreview = true;
		base.ClientSize = new Size(360, 150);
		Label value = new Label
		{
			Text = "Presiona la tecla que queres usar.",
			AutoSize = true,
			Location = new Point(16, 18)
		};
		base.Controls.Add(value);
		keyLabel = new Label();
		keyLabel.Text = "Actual: " + HotkeyNames.GetName(currentVirtualKey);
		keyLabel.AutoSize = true;
		keyLabel.Font = new Font(Font.FontFamily, 12f, FontStyle.Bold);
		keyLabel.Location = new Point(16, 52);
		base.Controls.Add(keyLabel);
		Button button = new Button
		{
			Text = "Cancelar",
			DialogResult = DialogResult.Cancel,
			AutoSize = true,
			Location = new Point(250, 105)
		};
		base.Controls.Add(button);
		base.CancelButton = button;
		base.KeyDown += OnCaptureKeyDown;
	}

	private void OnCaptureKeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Escape)
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
			return;
		}
		if (!HotkeyNames.IsSupported(e.KeyCode))
		{
			keyLabel.Text = "Esa tecla no conviene. Proba otra.";
			e.SuppressKeyPress = true;
			return;
		}
		SelectedVirtualKey = (int)e.KeyCode;
		keyLabel.Text = "Elegida: " + HotkeyNames.GetName(SelectedVirtualKey);
		base.DialogResult = DialogResult.OK;
		e.SuppressKeyPress = true;
		Close();
	}
}
