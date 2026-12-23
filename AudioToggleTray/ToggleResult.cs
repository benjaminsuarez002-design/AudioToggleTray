namespace AudioToggleTray;

internal sealed class ToggleResult
{
	public readonly bool Success;

	public readonly string Message;

	public readonly bool RequiresAttention;

	public ToggleResult(bool success, string message, bool requiresAttention = false)
	{
		Success = success;
		Message = message;
		RequiresAttention = requiresAttention;
	}
}
