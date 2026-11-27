using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("d0da535738ae4b4bb8152126acf94812")]
public class ContextActionOnRandomNodesAround : ContextAction
{
	private const int MAX_RADIUS = 100;

	[SerializeField]
	private ActionList m_Actions;

	[SerializeField]
	private ContextValue m_NumberOfPoints;

	[InfoBox("Max radius, in tiles, to search for. Limit is 100 tiles.")]
	[HideIf("m_UseAbilityPattern")]
	[SerializeField]
	private ContextValue m_TilesRadius;

	[SerializeField]
	private bool m_OnlyFreeNodes;

	[InfoBox("Draw the candidate cells from the ability's own AoE pattern — the cells the player sees highlighted while aiming — instead of a square ring around the target. Needs an ability that HAS a pattern; without one the action falls back to the ring.")]
	[SerializeField]
	private bool m_UseAbilityPattern;

	public bool UseAbilityPattern => m_UseAbilityPattern;

	public override string GetCaption()
	{
		if (!m_UseAbilityPattern)
		{
			return "Run a context action on random grid nodes around target";
		}
		return "Run a context action on random cells of the ability's pattern";
	}

	protected override void RunAction()
	{
		if ((bool)ContextData<UnitHelper.PreviewUnit>.Current || base.Context.MaybeCaster.IsPreview() || base.Context.MaybeCaster == null)
		{
			return;
		}
		List<CustomGridNodeBase> list = TempList.Get<CustomGridNodeBase>();
		if (m_UseAbilityPattern)
		{
			AbilityExecutionContext abilityContext = base.AbilityContext;
			if (abilityContext != null)
			{
				CollectNodes(abilityContext.Pattern.Nodes, list);
			}
		}
		if (list.Empty())
		{
			int radius = Mathf.Clamp(m_TilesRadius.Calculate(base.Context), 1, 100);
			CollectNodes(GridAreaHelper.GetNodesSpiralAround(base.Target.NearestNode, base.Target.SizeRect, radius), list);
		}
		if (list.Empty())
		{
			return;
		}
		int num = m_NumberOfPoints.Calculate(base.Context);
		if (num < list.Count)
		{
			while (num > 0 && !list.Empty())
			{
				CustomGridNodeBase customGridNodeBase = list.Random(PFStatefulRandom.Mechanics);
				RunActionsOnNode(customGridNodeBase);
				list.Remove(customGridNodeBase);
				num--;
			}
			return;
		}
		foreach (CustomGridNodeBase item in list)
		{
			RunActionsOnNode(item);
		}
	}

	private void CollectNodes(IEnumerable<CustomGridNodeBase> nodes, List<CustomGridNodeBase> result)
	{
		foreach (CustomGridNodeBase node in nodes)
		{
			if (node.Walkable && (!m_OnlyFreeNodes || !node.ContainsUnit()))
			{
				result.Add(node);
			}
		}
	}

	private void RunActionsOnNode(CustomGridNodeBase node)
	{
		using (base.Context.GetDataScope(new TargetWrapper(node.Vector3Position)))
		{
			m_Actions.Run();
		}
	}
}
