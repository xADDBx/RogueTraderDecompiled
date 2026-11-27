using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Abilities;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic.Abilities;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Insanity;

public class CharInfoInsanityVM : CharInfoComponentVM
{
	public CharInfoFeatureVM InsanityAbility { get; private set; }

	public bool HasInsanityAbility => InsanityAbility != null;

	public CharInfoInsanityVM(IReadOnlyReactiveProperty<BaseUnitEntity> unit)
		: base(unit)
	{
	}

	protected override void RefreshData()
	{
		base.RefreshData();
		ClearInsanityAbility();
		BlueprintAbilityGroup insanityGroup = UIConfig.Instance.InsanityAbilityGroupReference?.Get();
		if (insanityGroup != null && Unit.Value != null)
		{
			Ability ability2 = UIUtilityUnit.CollectAbilities(Unit.Value).FirstOrDefault((Ability ability) => ability.Blueprint.AbilityGroups.Contains(insanityGroup));
			if (ability2 != null)
			{
				InsanityAbility = new CharInfoFeatureVM(ability2, Unit.Value);
			}
		}
	}

	protected override void DisposeImplementation()
	{
		base.DisposeImplementation();
		ClearInsanityAbility();
	}

	private void ClearInsanityAbility()
	{
		InsanityAbility?.Dispose();
		InsanityAbility = null;
	}
}
