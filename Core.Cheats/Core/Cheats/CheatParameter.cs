namespace Core.Cheats;

public struct CheatParameter
{
	public string Name { get; set; }

	public string Type { get; set; }

	public bool HasDefaultValue { get; set; }

	public object DefaultValue { get; set; }
}
