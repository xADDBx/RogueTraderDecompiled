using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem;
using Kingmaker.StateHasher.Hashers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json;
using Owlcat.QA.Validation;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.UnitLogic.Buffs.Components;

[AllowedOn(typeof(BlueprintBuff))]
[TypeId("74a3a73f738bd324182feecc45d3dfba")]
public class ReplacePortrait : UnitBuffComponentDelegate, IHashable
{
	public class ComponentData : IEntityFactComponentSavableData, IHashable
	{
		[JsonProperty]
		public bool Applied;

		[JsonProperty]
		[CanBeNull]
		public BlueprintPortrait OriginalPortrait;

		[JsonProperty]
		[CanBeNull]
		public PortraitData OriginalPortraitData;

		public override Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			Hash128 val = base.GetHash128();
			result.Append(ref val);
			result.Append(ref Applied);
			Hash128 val2 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(OriginalPortrait);
			result.Append(ref val2);
			Hash128 val3 = ClassHasher<PortraitData>.GetHash128(OriginalPortraitData);
			result.Append(ref val3);
			return result;
		}
	}

	[SerializeField]
	[ValidateNotNull]
	private BlueprintPortraitReference m_Portrait;

	[CanBeNull]
	public BlueprintPortrait Portrait => m_Portrait?.Get();

	protected override void OnActivate()
	{
		if (Portrait != null)
		{
			if (base.Owner.Facts.GetComponents<ReplacePortrait>().Any((ReplacePortrait c) => c != this))
			{
				PFLog.Default.Error("ReplacePortrait: another portrait replacement is already active, skipping");
				return;
			}
			ComponentData componentData = RequestSavableData<ComponentData>();
			componentData.Applied = true;
			componentData.OriginalPortrait = base.Owner.UISettings.PortraitBlueprintRaw;
			componentData.OriginalPortraitData = base.Owner.UISettings.CustomPortraitRaw;
			base.Owner.UISettings.SetPortrait(Portrait);
		}
	}

	protected override void OnDeactivate()
	{
		ComponentData componentData = RequestSavableData<ComponentData>();
		if (componentData.Applied)
		{
			base.Owner.UISettings.SetPortraitUnsafe(componentData.OriginalPortrait, componentData.OriginalPortraitData);
			componentData.Applied = false;
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
