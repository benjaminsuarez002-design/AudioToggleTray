using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class PendingBalloon
{
	public readonly string Title;

	public readonly string Text;

	public readonly ToolTipIcon Icon;

	public PendingBalloon(string title, string text, ToolTipIcon icon)
	{
		Title = title;
		Text = text;
		Icon = icon;
	}
}
