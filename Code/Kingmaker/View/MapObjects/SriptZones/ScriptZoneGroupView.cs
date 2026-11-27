using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Persistence.JsonUtility;
using Kingmaker.Mechanics.Entities;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.View.MapObjects.SriptZones;

[KnowledgeDatabaseID("c3946a03baee67a44abcf59d642bb87e")]
public class ScriptZoneGroupView : EntityViewBase
{
	public class ScriptZoneGroupData : SimpleEntity, IHashable
	{
		public ScriptZoneGroupData(EntityViewBase view)
			: base(view)
		{
		}

		protected ScriptZoneGroupData(JsonConstructorMark _)
			: base(_)
		{
		}

		public override Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			Hash128 val = base.GetHash128();
			result.Append(ref val);
			return result;
		}
	}

	private readonly List<ScriptZone> m_Zones = new List<ScriptZone>();

	public IReadOnlyList<ScriptZone> Zones => m_Zones;

	public override bool CreatesDataOnLoad => true;

	protected override void OnEnable()
	{
		base.OnEnable();
		m_Zones.Clear();
		GetComponentsInChildren(m_Zones);
	}

	public override Entity CreateEntityData(bool load)
	{
		return Entity.Initialize(new ScriptZoneGroupData(this));
	}

	public bool ContainsUnit(AbstractUnitEntity unit)
	{
		if (unit == null)
		{
			return false;
		}
		foreach (ScriptZone zone in m_Zones)
		{
			if (zone == null || zone.Data == null)
			{
				continue;
			}
			if (zone.Data.ContainsUnit(unit))
			{
				return true;
			}
			if (!zone.IsActive)
			{
				continue;
			}
			foreach (IScriptZoneShape shape in zone.Shapes)
			{
				if (shape.Contains(unit.Position, unit.SizeRect))
				{
					return true;
				}
			}
		}
		return false;
	}

	public void SetActive(bool value)
	{
		foreach (ScriptZone zone in m_Zones)
		{
			if (zone != null && zone.Data != null)
			{
				zone.IsActive = value;
			}
		}
	}
}
