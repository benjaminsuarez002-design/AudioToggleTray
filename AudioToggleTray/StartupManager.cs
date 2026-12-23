using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace AudioToggleTray;

internal static class StartupManager
{
	private const string ShortcutName = "AudioToggleTray.lnk";

	public static bool IsEnabled()
	{
		return File.Exists(GetShortcutPath());
	}

	public static void SetEnabled(bool enabled)
	{
		if (enabled)
		{
			CreateShortcut();
			return;
		}
		string shortcutPath = GetShortcutPath();
		if (File.Exists(shortcutPath))
		{
			File.Delete(shortcutPath);
		}
	}

	private static void CreateShortcut()
	{
		string shortcutPath = GetShortcutPath();
		Directory.CreateDirectory(Path.GetDirectoryName(shortcutPath));
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		object target = Activator.CreateInstance(typeFromProgID);
		object obj = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, target, new object[1] { shortcutPath });
		Type type = obj.GetType();
		type.InvokeMember("TargetPath", BindingFlags.SetProperty, null, obj, new object[1] { Application.ExecutablePath });
		type.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, obj, new object[1] { Path.GetDirectoryName(Application.ExecutablePath) });
		type.InvokeMember("Description", BindingFlags.SetProperty, null, obj, new object[1] { "Cambia la salida de audio con F12 y escanea dispositivos al iniciar Windows" });
		type.InvokeMember("Save", BindingFlags.InvokeMethod, null, obj, null);
	}

	private static string GetShortcutPath()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "AudioToggleTray.lnk");
	}
}
