using System;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Persistence.JsonUtility;
using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Mechanics.Blueprints;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View.Mechanics.Entities;
using Kingmaker.Visual.HitSystem;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.EntitySystem.Entities;

public class DestructibleEntity : MapObjectEntity, PartStatsContainer.IOwner, IEntityPartOwner<PartStatsContainer>, IEntityPartOwner, PartHealth.IOwner, IEntityPartOwner<PartHealth>, PartDestructionStagesManager.IOwner, IEntityPartOwner<PartDestructionStagesManager>, IHashable
{
	private Rect m_FootprintBounds;

	private IntRect m_SizeRect;

	private Vector3 m_Forward;

	public new BlueprintDestructibleObject Blueprint => (BlueprintDestructibleObject)base.Blueprint;

	public new DestructibleEntityView View => (DestructibleEntityView)base.View;

	public override ViewHandlingOnDisposePolicyType DefaultViewHandlingOnDisposePolicy => ViewHandlingOnDisposePolicyType.Deactivate;

	public override bool CanBeAttackedDirectly => View.Or(null)?.CanBeAttackedDirectly ?? base.CanBeAttackedDirectly;

	public override string Name
	{
		get
		{
			string text = View.Or(null)?.NameOverride;
			if (string.IsNullOrEmpty(text))
			{
				return base.Name;
			}
			return text;
		}
	}

	public PartStatsContainer Stats => GetRequired<PartStatsContainer>();

	public PartHealth Health => GetRequired<PartHealth>();

	public PartDestructionStagesManager DestructionStages => GetRequired<PartDestructionStagesManager>();

	public SurfaceType SurfaceType => Blueprint.SurfaceType;

	public override IntRect SizeRect
	{
		get
		{
			Rect rect = View.Or(null)?.Bounds ?? default(Rect);
			if (rect == default(Rect))
			{
				return default(IntRect);
			}
			if (!TryUpdateFootprint(rect))
			{
				return default(IntRect);
			}
			return m_SizeRect;
		}
	}

	public override Vector3 Forward
	{
		get
		{
			Rect rect = View.Or(null)?.Bounds ?? default(Rect);
			if (rect != default(Rect) && TryUpdateFootprint(rect))
			{
				return m_Forward;
			}
			return GetForward(rect.size.x, rect.size.y);
		}
	}

	public override Vector3 Position
	{
		get
		{
			return (View.Or(null)?.Bounds ?? default(Rect)).center.To3D();
		}
		set
		{
			Vector3 vector = (View.Or(null)?.Bounds ?? default(Rect)).center.To3D();
			base.Position = value + (base.Position - vector);
		}
	}

	public override bool CanBeTurnedOn
	{
		get
		{
			BaseUnitEntity unit;
			return !this.GetOccupiedNodes().Any((CustomGridNodeBase node) => node.TryGetUnit(out unit));
		}
	}

	private bool TryUpdateFootprint(Rect bounds)
	{
		if (bounds == m_FootprintBounds)
		{
			return true;
		}
		CustomGridNodeBase nearestNodeXZUnwalkable = Position.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable == null || !(nearestNodeXZUnwalkable.Graph is CustomGridGraph graph))
		{
			return false;
		}
		IntRect cellsUnderBounds = GridAreaHelper.GetCellsUnderBounds(graph, bounds);
		Vector3 forward = GetForward(cellsUnderBounds.Width, cellsUnderBounds.Height);
		IntRect rect = new IntRect(0, 0, Math.Min(cellsUnderBounds.Width, cellsUnderBounds.Height) - 1, Math.Max(cellsUnderBounds.Width, cellsUnderBounds.Height) - 1);
		IntRect bounds2 = GridAreaHelper.GetOffsets(rect, CustomGraphHelper.GuessDirection(forward)).Bounds;
		int num = cellsUnderBounds.xmin - nearestNodeXZUnwalkable.XCoordinateInGrid - bounds2.xmin;
		int num2 = cellsUnderBounds.ymin - nearestNodeXZUnwalkable.ZCoordinateInGrid - bounds2.ymin;
		m_SizeRect = new IntRect(num, num2, num + rect.Width - 1, num2 + rect.Height - 1);
		m_Forward = forward;
		m_FootprintBounds = bounds;
		return true;
	}

	private static Vector3 GetForward(float sizeX, float sizeZ)
	{
		if (!(sizeX > sizeZ))
		{
			return Vector3.back;
		}
		return Vector3.left;
	}

	public DestructibleEntity(DestructibleEntityView view)
		: base(view.UniqueId, view.IsInGameBySettings, view.Blueprint)
	{
	}

	public DestructibleEntity(string uniqueId, bool isInGame, BlueprintDestructibleObject blueprint)
		: base(uniqueId, isInGame, blueprint)
	{
	}

	protected DestructibleEntity(JsonConstructorMark _)
		: base(_)
	{
	}

	protected override void OnCreateParts()
	{
		base.OnCreateParts();
		GetOrCreate<PartStatsContainer>();
		GetOrCreate<PartHealth>();
		GetOrCreate<PartDestructionStagesManager>();
		Stats.Container.Register(StatType.DamageAbsorption);
		Stats.Container.Register(StatType.DamageDeflection);
	}

	protected override void OnInitialize()
	{
		base.OnInitialize();
		AddFact(BlueprintWarhammerRoot.Instance.CommonDestructibleEntityFact);
	}

	public override StatBaseValue GetStatBaseValue(StatType type)
	{
		return type switch
		{
			StatType.HitPoints => Blueprint.HitPoints, 
			StatType.WarhammerToughness => Blueprint.Toughness, 
			StatType.DamageDeflection => Blueprint.DamageDeflection, 
			StatType.DamageAbsorption => Blueprint.DamageAbsorption, 
			_ => base.GetStatBaseValue(type), 
		};
	}

	[CanBeNull]
	public static DestructibleEntity FindByNode(CustomGridNodeBase node)
	{
		if (node == null)
		{
			return null;
		}
		foreach (DestructibleEntity destructibleEntity in Game.Instance.State.DestructibleEntities)
		{
			if (destructibleEntity.GetOccupiedNodes().Contains(node))
			{
				return destructibleEntity;
			}
		}
		return null;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
