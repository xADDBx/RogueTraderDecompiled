using System;

namespace Kingmaker.AreaLogic.SceneControllables;

[AttributeUsage(AttributeTargets.Field)]
public sealed class ControllableAnimatorStateAttribute : Attribute
{
	public string ReferenceFieldName { get; }

	public ControllableAnimatorStateAttribute(string referenceFieldName)
	{
		ReferenceFieldName = referenceFieldName;
	}
}
