using System;
using System.Threading;
using System.Windows.Forms;

namespace AudioToggleTray;

internal static class Program
{
	private const string MutexName = "Local\\AudioToggleTrayF12";

	private const string WakeEventName = "Local\\AudioToggleTrayWake";

	[STAThread]
	private static void Main(string[] args)
	{
		if (!Updater.WaitForPrevious(args)) return; bool createdNew;
		using (new Mutex(initiallyOwned: true, "Local\\AudioToggleTrayF12", out createdNew))
		{
			if (!createdNew)
			{
				SignalRunningInstance();
				return;
			}
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(defaultValue: false);
			bool showSettings = Array.IndexOf(args, "--settings") >= 0;
			var tray = new TrayAppContext("Local\\AudioToggleTrayWake", showSettings); using (var updater = new Updater(tray)) Application.Run(tray);
		}
	}

	private static void SignalRunningInstance()
	{
		try
		{
			using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting("Local\\AudioToggleTrayWake");
			eventWaitHandle.Set();
		}
		catch
		{
		}
	}
}

