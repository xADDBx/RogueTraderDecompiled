namespace Core.Cheats;

public class CheatPropertyInfo
{
	public string Name { get; set; }

	public string Description { get; set; }

	public string ExampleUsage { get; set; }

	public ExecutionPolicy ExecutionPolicy { get; set; }

	public string Type { get; set; }

	public string Category { get; set; }

	public CheatPropertyInfo(string name, string description, string exampleUsage, ExecutionPolicy executionPolicy, string type, string category = null)
	{
		Name = name;
		Description = description;
		ExampleUsage = exampleUsage;
		ExecutionPolicy = executionPolicy;
		Type = type;
		Category = category;
	}

	public CheatPropertyInfo()
	{
	}
}
