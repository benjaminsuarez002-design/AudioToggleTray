using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace AudioToggleTray;

internal sealed class AudioDeviceManager
{
	private const uint DEVICE_STATE_ACTIVE = 1u;

	private readonly object devicesLock = new object();

	private readonly DeviceSelectionStore selectionStore = new DeviceSelectionStore();

	private List<AudioDevice> activeDevices = new List<AudioDevice>();

	public int RescanActiveDevices()
	{
		List<AudioDevice> list = EnumerateActiveRenderDevices();
		lock (devicesLock)
		{
			activeDevices = list;
		}
		selectionStore.InitializeIfNeeded(list);
		selectionStore.ReconcileDevices(list);
		AppLog.Write("Active devices: " + string.Join(" | ", list.ConvertAll((AudioDevice device) => device.Name).ToArray()));
		return list.Count;
	}

	public List<AudioDevice> GetActiveDevices()
	{
		return GetCachedDevices();
	}

	public string GetCurrentDefaultDeviceId()
	{
		return GetDefaultAudioEndpointId();
	}

	public bool IsDeviceEnabledForHotkey(AudioDevice device)
	{
		return selectionStore.IsEnabled(device.Id);
	}

	public int GetEnabledActiveDeviceCount()
	{
		return selectionStore.CountEnabled(GetCachedDevices());
	}

	public void SetDeviceEnabledForHotkey(string deviceId, bool enabled)
	{
		AudioDevice device = FindDeviceById(GetCachedDevices(), deviceId);
		selectionStore.SetEnabled(deviceId, enabled, device?.Name);
	}

	public void EnableAllActiveDevices()
	{
		selectionStore.EnableAll(GetCachedDevices());
	}

	public bool AreNotificationsEnabled()
	{
		return selectionStore.AreNotificationsEnabled();
	}

	public void SetNotificationsEnabled(bool enabled)
	{
		selectionStore.SetNotificationsEnabled(enabled);
	}

	public int GetHotkeyVirtualKey()
	{
		return selectionStore.GetHotkeyVirtualKey();
	}

	public void SetHotkeyVirtualKey(int virtualKey)
	{
		selectionStore.SetHotkeyVirtualKey(virtualKey);
	}

	public ToggleResult SetDefaultDevice(string deviceId)
	{
		List<AudioDevice> cachedDevices = GetCachedDevices();
		AudioDevice audioDevice = FindDeviceById(cachedDevices, deviceId);
		if (audioDevice == null)
		{
			return new ToggleResult(success: false, "Esa salida ya no está activa.", requiresAttention: true);
		}
		return SetDefaultDevice(audioDevice);
	}

	public List<string> GetUnavailableEnabledDeviceNames()
	{
		return selectionStore.GetUnavailableEnabledDeviceNames(GetCachedDevices());
	}

	public ToggleResult SetDefaultDevice(AudioDevice device)
	{
		if (device == null)
		{
			return new ToggleResult(success: false, "No se indicó una salida de audio.");
		}
		return SetDeviceWithExactNameRecovery(device);
	}

	private readonly HashSet<string>[] known = new HashSet<string>[2];
private readonly string[,] previous = new string[2,3];
private readonly Dictionary<string,DateTime> arrivals = new Dictionary<string,DateTime>();
public void WatchAudio() {
 for(int i=0;i<2;i++){
  var flow=(EDataFlow)i;
  var active=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var d in EnumerateActiveRenderDevices(flow)) active.Add(d.Id);
  if(known[i]!=null){
   foreach(var id in active) if(!known[i].Contains(id)) arrivals[id]=DateTime.UtcNow.AddSeconds(4);
   if(i==0 && !active.SetEquals(known[i])) RescanActiveDevices();
  }
  known[i]=active;
  for(int j=0;j<3;j++){
   var role=(ERole)j;
   string current=GetDefaultAudioEndpointId(flow,role), old=previous[i,j];
   if(current==null) continue;
   if(current!=old && active.Contains(old) && arrivals.TryGetValue(current,out var until) && until>DateTime.UtcNow){
    var policy=(IPolicyConfig)new PolicyConfigClient();
    try { Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(old,role)); }
    finally { Marshal.ReleaseComObject(policy); }
   } else previous[i,j]=current;
  }
 }
}
public ToggleResult ToggleWithRescanRetry()
	{
		string defaultAudioEndpointId = GetDefaultAudioEndpointId();
		RescanActiveDevices(); AppLog.Write("Toggle requested. Current=" + SafeShortId(defaultAudioEndpointId) + ".");
		ToggleResult toggleResult = TryToggleFromCache(defaultAudioEndpointId);
		if (toggleResult.Success || toggleResult.RequiresAttention)
		{
			return toggleResult;
		}
		RescanActiveDevices();
		string defaultAudioEndpointId2 = GetDefaultAudioEndpointId();
		AppLog.Write("Retry after rescan. Current=" + SafeShortId(defaultAudioEndpointId2) + ".");
		ToggleResult toggleResult2 = TryToggleFromCache(defaultAudioEndpointId2);
		if (toggleResult2.Success)
		{
			return new ToggleResult(success: true, toggleResult2.Message + " (despues de escanear)");
		}
		if (!string.IsNullOrEmpty(toggleResult2.Message))
		{
			return toggleResult2;
		}
		return new ToggleResult(success: false, "Se escaneo de nuevo, pero Windows no confirmo otro dispositivo activo.");
	}

	private ToggleResult TryToggleFromCache(string currentId)
	{
		List<AudioDevice> selectedCachedDevices = GetSelectedCachedDevices();
		if (selectedCachedDevices.Count == 0)
		{
			RescanActiveDevices();
			selectedCachedDevices = GetSelectedCachedDevices();
		}
		if (selectedCachedDevices.Count == 0)
		{
			return new ToggleResult(success: false, "No hay salidas marcadas para F12.");
		}
		if (selectedCachedDevices.Count == 1)
		{
			if (!string.Equals(selectedCachedDevices[0].Id, currentId, StringComparison.OrdinalIgnoreCase))
			{
				return SetDeviceWithExactNameRecovery(selectedCachedDevices[0]);
			}
			return new ToggleResult(success: false, "Solo hay una salida marcada para F12: " + selectedCachedDevices[0].Name);
		}
		AudioDevice audioDevice = PickNextDevice(selectedCachedDevices, currentId);
		if (audioDevice == null)
		{
			return new ToggleResult(success: false, "No encontre otra salida activa.");
		}
		AppLog.Write("Trying target: " + audioDevice.Name + " (" + SafeShortId(audioDevice.Id) + ").");
		return SetDeviceWithExactNameRecovery(audioDevice);
	}

	private ToggleResult SetDeviceWithExactNameRecovery(AudioDevice target)
	{
		string previousDeviceId = GetDefaultAudioEndpointId();
		ToggleResult firstAttempt = TrySetDeviceAndConfirm(target);
		if (firstAttempt.Success)
		{
			return firstAttempt;
		}

		AppLog.Write("Target failed. Rescanning for exact-name replacement: " + target.Name + ". Reason=" + firstAttempt.Message);
		try
		{
			RescanActiveDevices();
		}
		catch (Exception ex)
		{
			RestorePreviousDevice(previousDeviceId);
			return new ToggleResult(false, "Falló el cambio a " + target.Name + " y no se pudo reescanear: " + ex.Message, true);
		}

		AudioDevice replacement = FindExactNameReplacement(GetCachedDevices(), target);
		if (replacement == null)
		{
			RestorePreviousDevice(previousDeviceId);
			return new ToggleResult(false, "No se encontró \"" + target.Name + "\" después de volver a escanear. Conecta el dispositivo o elige otra salida.", true);
		}

		AppLog.Write("Exact-name replacement found: " + replacement.Name + " (" + SafeShortId(replacement.Id) + ").");
		ToggleResult replacementAttempt = TrySetDeviceAndConfirm(replacement);
		if (!replacementAttempt.Success)
		{
			RestorePreviousDevice(previousDeviceId);
			return new ToggleResult(false, "Se encontró nuevamente \"" + target.Name + "\", pero Windows no pudo activarlo. " + replacementAttempt.Message, true);
		}

		if (selectionStore.IsEnabled(target.Id))
		{
			selectionStore.SetEnabled(target.Id, false);
			selectionStore.SetEnabled(replacement.Id, true, replacement.Name);
			AppLog.Write("Migrated selected device ID after reconnect.");
		}
		return new ToggleResult(true, replacement.Name + " (reconectado)");
	}

	private void RestorePreviousDevice(string previousDeviceId)
	{
		if (string.IsNullOrEmpty(previousDeviceId)) return;
		try
		{
			SetDefaultAudioEndpoint(previousDeviceId);
			bool confirmed = WaitUntilDefaultIs(previousDeviceId, 1000);
			AppLog.Write("Previous output restore result=" + confirmed + ".");
		}
		catch (Exception ex)
		{
			AppLog.Write("Previous output restore failed: " + ex.Message);
		}
	}

	private ToggleResult TrySetDeviceAndConfirm(AudioDevice target)
	{
		try
		{
			SetDefaultAudioEndpoint(target.Id);
			if (WaitUntilDefaultIs(target.Id, 1500))
			{
				return new ToggleResult(success: true, target.Name);
			}
			return new ToggleResult(success: false, "Windows no confirmó el cambio a " + target.Name + ".");
		}
		catch (Exception ex)
		{
			AppLog.Write("Set device failed for " + target.Name + ": " + ex.Message);
			return new ToggleResult(false, ex.Message);
		}
	}

	private static AudioDevice FindExactNameReplacement(List<AudioDevice> devices, AudioDevice failed)
	{
		string expectedName = (failed.Name ?? string.Empty).Trim();
		for (int i = 0; i < devices.Count; i++)
		{
			AudioDevice candidate = devices[i];
			if (!string.Equals(candidate.Id, failed.Id, StringComparison.OrdinalIgnoreCase) &&
				string.Equals((candidate.Name ?? string.Empty).Trim(), expectedName, StringComparison.OrdinalIgnoreCase))
			{
				return candidate;
			}
		}
		return null;
	}

	private static string SafeShortId(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return "(none)";
		}
		if (id.Length <= 18)
		{
			return id;
		}
		return id.Substring(0, 18) + "...";
	}

	private static AudioDevice PickNextDevice(List<AudioDevice> devices, string currentId)
	{
		if (devices.Count == 0)
		{
			return null;
		}
		int num = -1;
		for (int i = 0; i < devices.Count; i++)
		{
			if (string.Equals(devices[i].Id, currentId, StringComparison.OrdinalIgnoreCase))
			{
				num = i;
				break;
			}
		}
		if (num < 0)
		{
			for (int j = 0; j < devices.Count; j++)
			{
				if (!string.Equals(devices[j].Id, currentId, StringComparison.OrdinalIgnoreCase))
				{
					return devices[j];
				}
			}
			return devices[0];
		}
		return devices[(num + 1) % devices.Count];
	}

	private List<AudioDevice> GetCachedDevices()
	{
		lock (devicesLock)
		{
			return new List<AudioDevice>(activeDevices);
		}
	}

	private List<AudioDevice> GetSelectedCachedDevices()
	{
		List<AudioDevice> cachedDevices = GetCachedDevices();
		List<AudioDevice> list = new List<AudioDevice>();
		for (int i = 0; i < cachedDevices.Count; i++)
		{
			if (selectionStore.IsEnabled(cachedDevices[i].Id))
			{
				list.Add(cachedDevices[i]);
			}
		}
		return list;
	}

	private static AudioDevice FindDeviceById(List<AudioDevice> devices, string deviceId)
	{
		for (int i = 0; i < devices.Count; i++)
		{
			if (string.Equals(devices[i].Id, deviceId, StringComparison.OrdinalIgnoreCase))
			{
				return devices[i];
			}
		}
		return null;
	}

	private static bool WaitUntilDefaultIs(string expectedId, int timeoutMilliseconds)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
		{
			string defaultAudioEndpointId = GetDefaultAudioEndpointId();
			if (string.Equals(defaultAudioEndpointId, expectedId, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
			Thread.Sleep(100);
		}
		return false;
	}

	private static List<AudioDevice> EnumerateActiveRenderDevices(EDataFlow flow = EDataFlow.eRender)
	{
		List<AudioDevice> list = new List<AudioDevice>();
		IMMDeviceEnumerator iMMDeviceEnumerator = null;
		IMMDeviceCollection ppDevices = null;
		try
		{
			iMMDeviceEnumerator = CreateDeviceEnumerator();
			int errorCode = iMMDeviceEnumerator.EnumAudioEndpoints(flow, 1u, out ppDevices);
			Marshal.ThrowExceptionForHR(errorCode);
			Marshal.ThrowExceptionForHR(ppDevices.GetCount(out var pcDevices));
			for (uint num = 0u; num < pcDevices; num++)
			{
				IMMDevice ppDevice = null;
				try
				{
					Marshal.ThrowExceptionForHR(ppDevices.Item(num, out ppDevice));
					Marshal.ThrowExceptionForHR(ppDevice.GetId(out var ppstrId));
					string text = GetDeviceName(ppDevice);
					if (string.IsNullOrEmpty(text))
					{
						text = ppstrId;
					}
					list.Add(new AudioDevice(ppstrId, text));
				}
				finally
				{
					if (ppDevice != null)
					{
						Marshal.ReleaseComObject(ppDevice);
					}
				}
			}
			return list;
		}
		finally
		{
			if (ppDevices != null)
			{
				Marshal.ReleaseComObject(ppDevices);
			}
			if (iMMDeviceEnumerator != null)
			{
				Marshal.ReleaseComObject(iMMDeviceEnumerator);
			}
		}
	}

	private static string GetDefaultAudioEndpointId(EDataFlow flow = EDataFlow.eRender, ERole role = ERole.eMultimedia)
	{
		IMMDeviceEnumerator iMMDeviceEnumerator = null;
		IMMDevice ppEndpoint = null;
		try
		{
			iMMDeviceEnumerator = CreateDeviceEnumerator();
			if (iMMDeviceEnumerator.GetDefaultAudioEndpoint(flow, role, out ppEndpoint) != 0 || ppEndpoint == null)
			{
				return null;
			}
			Marshal.ThrowExceptionForHR(ppEndpoint.GetId(out var ppstrId));
			return ppstrId;
		}
		finally
		{
			if (ppEndpoint != null)
			{
				Marshal.ReleaseComObject(ppEndpoint);
			}
			if (iMMDeviceEnumerator != null)
			{
				Marshal.ReleaseComObject(iMMDeviceEnumerator);
			}
		}
	}

	private void SetDefaultAudioEndpoint(string deviceId)
	{
		IPolicyConfig policyConfig = null;
		object obj = null;
		try
		{
			obj = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")));
			policyConfig = (IPolicyConfig)obj;
			arrivals.Remove(deviceId); Marshal.ThrowExceptionForHR(policyConfig.SetDefaultEndpoint(deviceId, ERole.eConsole));
			Marshal.ThrowExceptionForHR(policyConfig.SetDefaultEndpoint(deviceId, ERole.eMultimedia));
			Marshal.ThrowExceptionForHR(policyConfig.SetDefaultEndpoint(deviceId, ERole.eCommunications));
		}
		finally
		{
			if (policyConfig != null)
			{
				Marshal.ReleaseComObject(policyConfig);
			}
			else if (obj != null)
			{
				Marshal.ReleaseComObject(obj);
			}
		}
	}

	private static string GetDeviceName(IMMDevice device)
	{
		IPropertyStore ppProperties = null;
		PROPVARIANT pv = default(PROPVARIANT);
		PROPERTYKEY key = new PROPERTYKEY
		{
			fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
			pid = 14
		};
		try
		{
			Marshal.ThrowExceptionForHR(device.OpenPropertyStore(0u, out ppProperties));
			Marshal.ThrowExceptionForHR(ppProperties.GetValue(ref key, out pv));
			return pv.GetStringValue();
		}
		finally
		{
			PropVariantClear(ref pv);
			if (ppProperties != null)
			{
				Marshal.ReleaseComObject(ppProperties);
			}
		}
	}

	[DllImport("ole32.dll")]
	private static extern int PropVariantClear(ref PROPVARIANT pvar);

	private static IMMDeviceEnumerator CreateDeviceEnumerator()
	{
		return (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
	}
}


