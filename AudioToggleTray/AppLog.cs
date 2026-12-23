using System;
using System.IO;

namespace AudioToggleTray;

internal static class AppLog
{
	private static readonly object LockObject = new object();

	public static readonly string AppDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AudioToggleTray");

	public static void Write(string message)
	{
		try
		{
			Directory.CreateDirectory(AppDirectory);
			string path = Path.Combine(AppDirectory, "AudioToggleTray.log");
			string contents = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine;
			lock (LockObject)
			{
				File.AppendAllText(path, contents);
			}
		}
		catch
		{
		}
	}
}
