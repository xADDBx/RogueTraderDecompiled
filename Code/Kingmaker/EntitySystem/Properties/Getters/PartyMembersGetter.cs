using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties.BaseGetter;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("4dbc2baa79498aa45acb286d045cd5cd")]
public class PartyMembersGetter : PropertyGetter, PropertyContextAccessor.IMechanicContext, PropertyContextAccessor.IRequired, PropertyContextAccessor.IBase
{
	public ConditionsChecker Conditions;

	protected override int GetBaseValue()
	{
		List<BaseUnitEntity> partyAndPets = Game.Instance.Player.PartyAndPets;
		int num = 0;
		foreach (BaseUnitEntity item in partyAndPets)
		{
			using (this.GetMechanicContext().GetDataScope(item))
			{
				if (Conditions.Check())
				{
					num++;
				}
			}
		}
		return num;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Count of party members matching conditions";
	}
}
