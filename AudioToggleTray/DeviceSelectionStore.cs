using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AudioToggleTray;

internal sealed class DeviceSelectionStore
{
	private readonly object lockObject = new object();

	private readonly string path;

	private readonly HashSet<string> enabledIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> enabledNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private bool configured;

	private bool notificationsEnabled = true;

	private int hotkeyVirtualKey = 123;

	public DeviceSelectionStore()
	{
		path = Path.Combine(AppLog.AppDirectory, "settings.xml");
		Load();
	}

	public void InitializeIfNeeded(List<AudioDevice> devices)
	{
		lock (lockObject)
		{
			if (!configured)
			{
				enabledIds.Clear();
				for (int i = 0; i < devices.Count; i++)
				{
					enabledIds.Add(devices[i].Id);
					enabledNames[devices[i].Id] = devices[i].Name;
				}
				configured = true;
				SaveLocked();
			}
		}
	}

	private static string Canonical(string name) {
 return System.Text.RegularExpressions.Regex.Replace(name.Trim(), @"\(\d+-\s*", "(");
}
public void ReconcileDevices(List<AudioDevice> devices)
	{
		lock (lockObject)
		{
			if (!configured) return;
			bool changed = false;
			var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < devices.Count; i++) activeIds.Add(devices[i].Id);

			var missingIds = new List<string>();
			foreach (string id in enabledIds) if (!activeIds.Contains(id)) missingIds.Add(id);
			for (int i = 0; i < missingIds.Count; i++)
			{
				string oldId = missingIds[i];
				if (!enabledNames.TryGetValue(oldId, out string oldName) || string.IsNullOrWhiteSpace(oldName)) continue;
				AudioDevice replacement = null;
				for (int j = 0; j < devices.Count; j++)
				{
					if (string.Equals(Canonical(devices[j].Name), Canonical(oldName), StringComparison.OrdinalIgnoreCase))
					{
						if (replacement != null) { replacement = null; break; } replacement = devices[j];
					}
				}
				if (replacement == null) continue;
				enabledIds.Remove(oldId);
				enabledNames.Remove(oldId);
				enabledIds.Add(replacement.Id);
				enabledNames[replacement.Id] = replacement.Name;
				changed = true;
				AppLog.Write("Reconciled selected device by exact name: " + replacement.Name + ".");
			}

			for (int i = 0; i < devices.Count; i++)
			{
				if (enabledIds.Contains(devices[i].Id) && (!enabledNames.TryGetValue(devices[i].Id, out string knownName) || !string.Equals(knownName, devices[i].Name, StringComparison.Ordinal)))
				{
					enabledNames[devices[i].Id] = devices[i].Name;
					changed = true;
				}
			}
			if (changed) SaveLocked();
		}
	}

	public bool IsEnabled(string deviceId)
	{
		lock (lockObject)
		{
			if (!configured)
			{
				return true;
			}
			return enabledIds.Contains(deviceId);
		}
	}

	public int CountEnabled(List<AudioDevice> devices)
	{
		lock (lockObject)
		{
			if (!configured)
			{
				return devices.Count;
			}
			int num = 0;
			for (int i = 0; i < devices.Count; i++)
			{
				if (enabledIds.Contains(devices[i].Id))
				{
					num++;
				}
			}
			return num;
		}
	}

	public List<string> GetUnavailableEnabledDeviceNames(List<AudioDevice> devices)
	{
		lock (lockObject)
		{
			var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < devices.Count; i++) activeIds.Add(devices[i].Id);
			var names = new List<string>();
			foreach (string id in enabledIds)
			{
				if (!activeIds.Contains(id) && enabledNames.TryGetValue(id, out string name) && !string.IsNullOrWhiteSpace(name) && !names.Contains(name))
				{
					names.Add(name);
				}
			}
			return names;
		}
	}

	public void SetEnabled(string deviceId, bool enabled, string deviceName = null)
	{
		lock (lockObject)
		{
			configured = true;
			if (enabled)
			{
				enabledIds.Add(deviceId);
				if (!string.IsNullOrEmpty(deviceName)) enabledNames[deviceId] = deviceName;
			}
			else
			{
				enabledIds.Remove(deviceId);
				enabledNames.Remove(deviceId);
			}
			SaveLocked();
		}
	}

	public void EnableAll(List<AudioDevice> devices)
	{
		lock (lockObject)
		{
			configured = true;
			enabledIds.Clear();
			enabledNames.Clear();
			for (int i = 0; i < devices.Count; i++)
			{
				enabledIds.Add(devices[i].Id);
				enabledNames[devices[i].Id] = devices[i].Name;
			}
			SaveLocked();
		}
	}

	public bool AreNotificationsEnabled()
	{
		lock (lockObject)
		{
			return notificationsEnabled;
		}
	}

	public void SetNotificationsEnabled(bool enabled)
	{
		lock (lockObject)
		{
			notificationsEnabled = enabled;
			SaveLocked();
		}
	}

	public int GetHotkeyVirtualKey()
	{
		lock (lockObject)
		{
			return hotkeyVirtualKey;
		}
	}

	public void SetHotkeyVirtualKey(int virtualKey)
	{
		lock (lockObject)
		{
			hotkeyVirtualKey = virtualKey;
			SaveLocked();
		}
	}

	private void Load()
	{
		try
		{
			if (!File.Exists(path))
			{
				return;
			}
			XDocument xDocument = XDocument.Load(path);
			XElement xElement = xDocument.Element("settings");
			if (xElement == null)
			{
				return;
			}
			configured = string.Equals((string)xElement.Attribute("configured"), "true", StringComparison.OrdinalIgnoreCase);
			XAttribute xAttribute = xElement.Attribute("notificationsEnabled");
			if (xAttribute != null)
			{
				notificationsEnabled = !string.Equals(xAttribute.Value, "false", StringComparison.OrdinalIgnoreCase);
			}
			XAttribute xAttribute2 = xElement.Attribute("hotkeyVirtualKey");
			if (xAttribute2 != null && int.TryParse(xAttribute2.Value, out var result) && HotkeyNames.IsSupported((Keys)result))
			{
				hotkeyVirtualKey = result;
			}
			enabledIds.Clear();
			enabledNames.Clear();
			foreach (XElement item in xElement.Elements("enabledDevice"))
			{
				string text = (string)item.Attribute("id");
				if (!string.IsNullOrEmpty(text))
				{
					enabledIds.Add(text);
					string name = (string)item.Attribute("name");
					if (!string.IsNullOrEmpty(name)) enabledNames[text] = name;
				}
			}
		}
		catch (Exception ex)
		{
			AppLog.Write("Settings load failed: " + ex.Message);
			configured = false;
			notificationsEnabled = true;
			hotkeyVirtualKey = 123;
			enabledIds.Clear();
			enabledNames.Clear();
		}
	}

	private void SaveLocked()
	{
		Directory.CreateDirectory(AppLog.AppDirectory);
		XElement xElement = new XElement("settings", new XAttribute("configured", configured ? "true" : "false"), new XAttribute("notificationsEnabled", notificationsEnabled ? "true" : "false"), new XAttribute("hotkeyVirtualKey", hotkeyVirtualKey.ToString()));
		foreach (string enabledId in enabledIds)
		{
			var element = new XElement("enabledDevice", new XAttribute("id", enabledId));
			if (enabledNames.TryGetValue(enabledId, out string name) && !string.IsNullOrEmpty(name)) element.Add(new XAttribute("name", name));
			xElement.Add(element);
		}
		XDocument xDocument = new XDocument(xElement);
		xDocument.Save(path);
	}
}

