using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Root.SystemMechanics;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.Localization.Shared;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Mechanics.Blueprints;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.MapObjects;
using Kingmaker.View.Mechanics.Destructible;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.View.Mechanics.Entities;

[KnowledgeDatabaseID("4426ea04e605432f9c469c7a6a4eebe0")]
public class DestructibleEntityView : MapObjectView, IDestructionStagesManager
{
	[Serializable]
	private class DestructionStageSettings
	{
		public DestructionStage Type;

		public GridNavmeshModifier NavmeshModifier;
	}

	[SerializeField]
	private bool m_UseCustomBlueprint;

	[SerializeField]
	[HideIf("m_UseCustomBlueprint")]
	private StandardDestructibleObjectType m_StandardBlueprintType;

	[SerializeField]
	[ShowIf("m_UseCustomBlueprint")]
	private BlueprintDestructibleObject.Reference m_CustomBlueprint;

	[SerializeField]
	[StringCreateWindow(StringCreateWindowAttribute.StringType.Name)]
	[Tooltip("Overrides the name from the blueprint for this object only. Covers never display a name.")]
	private SharedStringAsset m_NameOverride;

	public bool m_CanBeAttackedDirectly = true;

	public bool BoundsWithTransform;

	[SerializeField]
	private DestructionStageSettings[] m_DestructionStages = new DestructionStageSettings[0];

	[SerializeField]
	[Tooltip("Fog of war tests the point this far from the object's pivot towards each revealer. Raise it when the pivot sits inside a fog of war blocker (wall, column), otherwise the object stays hidden in fog and cannot be selected.")]
	private float m_FogOfWarFudgeRadius;

	private new Collider[] m_Colliders;

	private DestructionStage m_DestructionStage;

	private DestructionStagesViewManager[] m_VisualManagers = new DestructionStagesViewManager[0];

	[CanBeNull]
	private DestructionStageSettings m_PendingNavmeshStage;

	private int m_PendingVisualSwaps;

	private Vector3? m_OvertipPosition;

	private Rect m_CachedBounds;

	private Bounds m_CachedColliderBounds;

	private Vector3 m_PrevPosition;

	private Quaternion m_PrevRotation;

	private bool m_ForceRecalculateBounds = true;

	[field: SerializeField]
	public bool VisibleInExploration { get; private set; }

	public GridNavmeshModifier GridNavmeshModifier { get; private set; }

	public bool UseCustomBlueprint => m_UseCustomBlueprint;

	public bool HasCustomBlueprint
	{
		get
		{
			if (m_CustomBlueprint != null)
			{
				return !m_CustomBlueprint.IsEmpty();
			}
			return false;
		}
	}

	[CanBeNull]
	public string NameOverride => m_NameOverride.Or(null)?.String?.Text;

	public BlueprintDestructibleObject Blueprint
	{
		get
		{
			if (!m_UseCustomBlueprint)
			{
				return BlueprintWarhammerRoot.Instance.DestructibleObjectsRoot.GetStandardObject(m_StandardBlueprintType);
			}
			return m_CustomBlueprint?.Get() ?? BlueprintWarhammerRoot.Instance.DestructibleObjectsRoot.GetStandardObject(m_StandardBlueprintType);
		}
	}

	public Rect Bounds => CalculateBounds();

	public Bounds ColliderBounds
	{
		get
		{
			CalculateBounds();
			return m_CachedColliderBounds;
		}
	}

	public Bounds RenderersBounds { get; private set; }

	public new DestructibleEntity Data => (DestructibleEntity)base.Data;

	public IEnumerable<DestructionStage> Stages => m_DestructionStages.Select((DestructionStageSettings i) => i.Type);

	protected override bool IsClickable
	{
		get
		{
			if (!CanBeAttackedDirectly)
			{
				return base.IsClickable;
			}
			return true;
		}
	}

	public override bool CanBeAttackedDirectly => m_CanBeAttackedDirectly;

	public override float FogOfWarFudgeRadius
	{
		get
		{
			return m_FogOfWarFudgeRadius;
		}
		set
		{
			m_FogOfWarFudgeRadius = value;
		}
	}

	public Vector3 OvertipPosition
	{
		get
		{
			if (m_OvertipPosition.HasValue)
			{
				return m_OvertipPosition.Value;
			}
			Bounds? bounds = null;
			if (m_Colliders != null)
			{
				Collider[] colliders = m_Colliders;
				foreach (Collider collider in colliders)
				{
					if (!(collider == null) && collider.enabled && collider.gameObject.activeInHierarchy)
					{
						if (!bounds.HasValue)
						{
							bounds = collider.bounds;
						}
						else
						{
							bounds.Value.Encapsulate(collider.bounds);
						}
					}
				}
			}
			Bounds valueOrDefault = bounds.GetValueOrDefault();
			if (!bounds.HasValue)
			{
				valueOrDefault = new Bounds(base.ViewTransform.position, Vector3.one);
				bounds = valueOrDefault;
			}
			RenderersBounds = bounds.Value;
			m_OvertipPosition = bounds.Value.center + new Vector3(0f, bounds.Value.extents.y, 0f);
			return m_OvertipPosition.Value;
		}
	}

	public override Entity CreateEntityData(bool load)
	{
		return Entity.Initialize(new DestructibleEntity(this));
	}

	protected override void Awake()
	{
		base.Awake();
		if (!Application.isPlaying)
		{
			return;
		}
		m_Colliders = GetComponentsInChildren<Collider>(includeInactive: true);
		DestructionStageSettings[] destructionStages = m_DestructionStages;
		foreach (DestructionStageSettings destructionStageSettings in destructionStages)
		{
			if (destructionStageSettings.NavmeshModifier != null)
			{
				destructionStageSettings.NavmeshModifier.gameObject.SetActive(value: false);
			}
		}
		m_VisualManagers = GetComponentsInChildren<DestructionStagesViewManager>(includeInactive: true);
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		DestructionStagesViewManager[] visualManagers = m_VisualManagers;
		for (int i = 0; i < visualManagers.Length; i++)
		{
			visualManagers[i].StagesSwitched -= HandleStagesSwitched;
		}
		m_PendingNavmeshStage = null;
		m_PendingVisualSwaps = 0;
	}

	protected override Color GetHighlightColor()
	{
		return MapObjectView.UIConfig.EnemyHighlightColor;
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		GridNavmeshModifier = this.GetComponentNonAlloc<GridNavmeshModifier>();
		DestructionStagesViewManager[] visualManagers = m_VisualManagers;
		for (int i = 0; i < visualManagers.Length; i++)
		{
			visualManagers[i].StagesSwitched += HandleStagesSwitched;
		}
	}

	private Rect CalculateBounds()
	{
		Vector3 position = base.transform.position;
		Quaternion rotation = base.transform.rotation;
		if (position == m_PrevPosition && rotation == m_PrevRotation && !m_ForceRecalculateBounds)
		{
			return m_CachedBounds;
		}
		m_PrevPosition = position;
		m_PrevRotation = rotation;
		m_ForceRecalculateBounds = false;
		Bounds? bounds = null;
		if (m_Colliders != null)
		{
			for (int i = 0; i < m_Colliders.Length; i++)
			{
				Collider collider = m_Colliders[i];
				if (!(collider == null) && collider.enabled && collider.gameObject.activeInHierarchy)
				{
					if (!bounds.HasValue)
					{
						bounds = collider.bounds;
					}
					else
					{
						bounds.Value.Encapsulate(collider.bounds);
					}
				}
			}
		}
		if (BoundsWithTransform)
		{
			Bounds bounds2 = new Bounds(base.transform.position, base.transform.rotation * base.transform.localScale);
			if (!bounds.HasValue)
			{
				bounds = bounds2;
			}
			else
			{
				bounds.Value.Encapsulate(bounds2);
			}
		}
		Bounds valueOrDefault = bounds.GetValueOrDefault();
		if (!bounds.HasValue)
		{
			valueOrDefault = new Bounds(base.ViewTransform.position, Vector3.one);
			bounds = valueOrDefault;
		}
		m_CachedColliderBounds = bounds.Value;
		m_CachedBounds = new Rect
		{
			xMin = bounds.Value.min.x,
			yMin = bounds.Value.min.z,
			xMax = bounds.Value.max.x,
			yMax = bounds.Value.max.z
		};
		return m_CachedBounds;
	}

	public void ChangeStage(DestructionStage stage, bool onLoad)
	{
		m_ForceRecalculateBounds = true;
		m_DestructionStage = stage;
		UpdateHighlight();
		DestructionStageSettings destructionStageSettings = m_DestructionStages.FirstItem((DestructionStageSettings i) => i.Type == stage);
		if (onLoad || m_VisualManagers.Length == 0)
		{
			m_PendingNavmeshStage = null;
			m_PendingVisualSwaps = 0;
			ApplyNavmeshModifier(destructionStageSettings);
		}
		else
		{
			m_PendingNavmeshStage = destructionStageSettings;
			m_PendingVisualSwaps = m_VisualManagers.Length;
		}
		EventBus.RaiseEvent((IMapObjectEntity)Data, (Action<IDestructibleEntityHandler>)delegate(IDestructibleEntityHandler h)
		{
			h.HandleDestructionStageChanged(stage);
		}, isCheckRuntime: true);
	}

	private void HandleStagesSwitched()
	{
		if (m_PendingVisualSwaps > 0)
		{
			m_PendingVisualSwaps--;
			if (m_PendingVisualSwaps <= 0)
			{
				DestructionStageSettings pendingNavmeshStage = m_PendingNavmeshStage;
				m_PendingNavmeshStage = null;
				ApplyNavmeshModifier(pendingNavmeshStage);
			}
		}
	}

	private void ApplyNavmeshModifier([CanBeNull] DestructionStageSettings stageSettings)
	{
		GridNavmeshModifier gridNavmeshModifier = stageSettings?.NavmeshModifier;
		if (stageSettings != null && !(gridNavmeshModifier == GridNavmeshModifier))
		{
			if (GridNavmeshModifier != null)
			{
				GridNavmeshModifier.gameObject.SetActive(value: false);
			}
			if (gridNavmeshModifier != null)
			{
				gridNavmeshModifier.gameObject.SetActive(value: true);
			}
			GridNavmeshModifier = gridNavmeshModifier;
		}
	}

	protected override void OnDrawGizmosSelected()
	{
		if (m_Colliders.Empty())
		{
			m_Colliders = GetComponentsInChildren<Collider>(includeInactive: true);
		}
		base.OnDrawGizmosSelected();
	}

	protected override bool ShouldBeHighlighted()
	{
		if (CanBeAttackedDirectly && m_DestructionStage != DestructionStage.Destroyed)
		{
			return base.ShouldBeHighlighted();
		}
		return false;
	}

	public override void UpdateViewActive()
	{
		base.UpdateViewActive();
		if (Data.IsViewActive)
		{
			Data.GetDestructionStagesManagerOptional()?.UpdateOnIsInGameTrue();
		}
	}

	string IDestructionStagesManager.get_name()
	{
		return base.name;
	}
}
