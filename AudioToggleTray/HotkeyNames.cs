using System.Windows.Forms;

namespace AudioToggleTray;

internal static class HotkeyNames
{
	public static string GetName(int virtualKey)
	{
		if (virtualKey >= 112 && virtualKey <= 135)
		{
			return ((Keys)virtualKey).ToString();
		}
		if (virtualKey >= 48 && virtualKey <= 57)
		{
			return ((char)(48 + (virtualKey - 48))).ToString();
		}
		if (virtualKey >= 65 && virtualKey <= 90)
		{
			return ((Keys)virtualKey).ToString();
		}
		switch ((Keys)virtualKey)
		{
		case Keys.Insert:
			return "Insert";
		case Keys.Delete:
			return "Delete";
		case Keys.Home:
			return "Home";
		case Keys.End:
			return "End";
		case Keys.Prior:
			return "Page Up";
		case Keys.Next:
			return "Page Down";
		case Keys.Scroll:
			return "Scroll Lock";
		case Keys.Pause:
			return "Pause";
		case Keys.Snapshot:
			return "Print Screen";
		case Keys.NumPad0:
		case Keys.NumPad1:
		case Keys.NumPad2:
		case Keys.NumPad3:
		case Keys.NumPad4:
		case Keys.NumPad5:
		case Keys.NumPad6:
		case Keys.NumPad7:
		case Keys.NumPad8:
		case Keys.NumPad9:
			return "Num " + (virtualKey - 96);
		default:
			return ((Keys)virtualKey).ToString();
		}
	}

	public static bool IsSupported(Keys key)
	{
		if (key >= Keys.F1 && key <= Keys.F24)
		{
			return true;
		}
		if (key >= Keys.A && key <= Keys.Z)
		{
			return true;
		}
		if (key >= Keys.D0 && key <= Keys.D9)
		{
			return true;
		}
		if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
		{
			return true;
		}
		if (key != Keys.Insert && key != Keys.Delete && key != Keys.Home && key != Keys.End && key != Keys.Prior && key != Keys.Next && key != Keys.Scroll && key != Keys.Pause)
		{
			return key == Keys.Snapshot;
		}
		return true;
	}
}
