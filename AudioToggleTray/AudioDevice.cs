namespace AudioToggleTray;

internal sealed class AudioDevice
{
	public readonly string Id;

	public readonly string Name;

	public AudioDevice(string id, string name)
	{
		Id = id;
		Name = name;
	}
}
