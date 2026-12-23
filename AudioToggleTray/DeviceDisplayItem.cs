namespace AudioToggleTray;

internal sealed class DeviceDisplayItem
{
	public readonly AudioDevice Device;

	private readonly bool current;

	public DeviceDisplayItem(AudioDevice device, bool current)
	{
		Device = device;
		this.current = current;
	}

	public override string ToString()
	{
		if (!current)
		{
			return Device.Name;
		}
		return Device.Name + " (actual)";
	}
}
