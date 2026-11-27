using JetBrains.Annotations;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules.Modifiers;

namespace Kingmaker.UI.Common;

public struct StatBonusEntry
{
	public int Bonus;

	[CanBeNull]
	public string Source;

	public ModifierDescriptor Descriptor;

	public ModifierType Type;

	public static int Compare(StatBonusEntry x, StatBonusEntry y)
	{
		return ModifierDescriptorComparer.Instance.Compare(x.Descriptor, y.Descriptor);
	}
}
