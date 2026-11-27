using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.EntitySystem.Entities;

public class AreaEffectSpawnOverridePart : EntityPart<AreaEffectEntity>, IHashable
{
	[JsonProperty]
	[CanBeNull]
	private List<Vector3> m_PatternPositions;

	[JsonProperty(IsReference = false)]
	private Vector3 m_ApplicationPosition;

	[JsonProperty]
	private bool m_ApplicationPositionIsSet;

	[JsonProperty]
	private bool m_PatternWithAttackPattern;

	[JsonProperty]
	private bool m_GetOrientationFromCaster;

	[JsonProperty]
	private float m_ViewRotationY;

	[JsonProperty]
	private bool m_ViewRotationYIsSet;

	private bool m_WasRestored;

	public bool GetOrientationFromCaster => m_GetOrientationFromCaster;

	internal void Capture(OverrideAreaEffectPatternData? overridenPattern, bool getOrientationFromCaster)
	{
		m_GetOrientationFromCaster = getOrientationFromCaster;
		m_PatternPositions?.Clear();
		m_ApplicationPosition = default(Vector3);
		m_ApplicationPositionIsSet = false;
		m_PatternWithAttackPattern = false;
		m_ViewRotationY = 0f;
		m_ViewRotationYIsSet = false;
		MechanicEntity mechanicEntity = base.Owner.Context?.MaybeCaster;
		if (getOrientationFromCaster && mechanicEntity != null)
		{
			m_ViewRotationY = mechanicEntity.Orientation;
			m_ViewRotationYIsSet = true;
		}
		if (!overridenPattern.HasValue)
		{
			return;
		}
		OrientedPatternData pattern = overridenPattern.Value.Pattern;
		m_PatternWithAttackPattern = overridenPattern.Value.OverridePatternWithAttackPattern;
		CustomGridNodeBase applicationNode = pattern.ApplicationNode;
		if (applicationNode != null)
		{
			m_ApplicationPosition = applicationNode.Vector3Position;
			m_ApplicationPositionIsSet = true;
		}
		if (m_PatternPositions == null)
		{
			m_PatternPositions = new List<Vector3>();
		}
		foreach (CustomGridNodeBase node in pattern.Nodes)
		{
			m_PatternPositions.Add(node.Vector3Position);
		}
	}

	public OverrideAreaEffectPatternData? RestorePattern([NotNull] TargetWrapper target)
	{
		m_WasRestored = false;
		if (m_PatternPositions == null || m_PatternPositions.Count == 0)
		{
			return null;
		}
		CustomGridNodeBase customGridNodeBase = (m_ApplicationPositionIsSet ? m_ApplicationPosition.GetNearestNodeXZUnwalkable() : null);
		if (customGridNodeBase == null)
		{
			PFLog.Default.Warning($"AreaEffectEntity {base.Owner.Blueprint}: the stored pattern anchor no longer resolves to a grid node" + " (anchorStored=" + m_ApplicationPositionIsSet + "), falling back to the blueprint pattern.");
			return null;
		}
		if (!m_PatternWithAttackPattern && target.NearestNode == null)
		{
			PFLog.Default.Warning($"AreaEffectEntity {base.Owner.Blueprint}: no target node to orient the restored pattern around," + " falling back to the blueprint pattern.");
			return null;
		}
		List<CustomGridNodeBase> value;
		using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			foreach (Vector3 patternPosition in m_PatternPositions)
			{
				CustomGridNodeBase nearestNodeXZUnwalkable = patternPosition.GetNearestNodeXZUnwalkable();
				if (nearestNodeXZUnwalkable != null)
				{
					value.Add(nearestNodeXZUnwalkable);
				}
			}
			if (value.Count == 0)
			{
				PFLog.Default.Warning($"AreaEffectEntity {base.Owner.Blueprint}: none of the {m_PatternPositions.Count} stored cells resolve" + " on this grid, falling back to the blueprint pattern.");
				return null;
			}
			if (value.Count != m_PatternPositions.Count)
			{
				PFLog.Default.Warning($"AreaEffectEntity {base.Owner.Blueprint}: restored {value.Count} of {m_PatternPositions.Count} stored" + " cells, the rest no longer exist on this grid — the area is smaller than it was.");
			}
			OverrideAreaEffectPatternData value2 = new OverrideAreaEffectPatternData(new OrientedPatternData(value, customGridNodeBase), m_PatternWithAttackPattern);
			m_WasRestored = true;
			return value2;
		}
	}

	public float? GetViewRotationY([NotNull] TargetWrapper target, [NotNull] MechanicsContext context)
	{
		if (m_GetOrientationFromCaster && m_ViewRotationYIsSet)
		{
			return m_ViewRotationY;
		}
		if (!m_GetOrientationFromCaster || context.MaybeCaster == null)
		{
			return target.Orientation;
		}
		return null;
	}

	protected override void OnViewDidAttach()
	{
		base.OnViewDidAttach();
		if (m_WasRestored)
		{
			m_WasRestored = false;
			base.Owner.RequestUnitsUpdate();
			EventBus.RaiseEvent((IAreaEffectEntity)base.Owner, (Action<IAreaEffectPatternChangedHandler>)delegate(IAreaEffectPatternChangedHandler h)
			{
				h.HandleAreaEffectPatternChanged();
			}, isCheckRuntime: true);
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		List<Vector3> patternPositions = m_PatternPositions;
		if (patternPositions != null)
		{
			for (int i = 0; i < patternPositions.Count; i++)
			{
				Vector3 obj = patternPositions[i];
				Hash128 val2 = UnmanagedHasher<Vector3>.GetHash128(ref obj);
				result.Append(ref val2);
			}
		}
		result.Append(ref m_ApplicationPosition);
		result.Append(ref m_ApplicationPositionIsSet);
		result.Append(ref m_PatternWithAttackPattern);
		result.Append(ref m_GetOrientationFromCaster);
		result.Append(ref m_ViewRotationY);
		result.Append(ref m_ViewRotationYIsSet);
		return result;
	}
}
