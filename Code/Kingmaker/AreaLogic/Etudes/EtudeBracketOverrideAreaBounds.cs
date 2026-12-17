using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Owlcat.QA.Validation;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.AreaLogic.Etudes;

[TypeId("58870a367916c70468a0df4afe773cbf")]
[KDB("Пока этюд активен, камера и/или локальная карта берут границы из указанного ассета вместо границ локации. Из ассета используются только Camera Bounds и Local Map Bounds; если в ассете соответствующая галка Override выключена, берутся его Default Bounds. Этюд должен быть привязан к локации (Linked Area). Команды движения камеры ограничивают цель текущими границами, поэтому этюд должен начаться раньше них. Если активно несколько таких компонентов, действует тот, у которого больше Priority.")]
public class EtudeBracketOverrideAreaBounds : EtudeBracketTrigger, IHashable
{
	[SerializeField]
	[ValidateNotNull]
	[ShowCreator]
	private AreaPartBounds m_Bounds;

	[SerializeField]
	private bool m_OverrideCamera = true;

	[SerializeField]
	private bool m_OverrideLocalMap = true;

	[SerializeField]
	[Tooltip("Among several active overrides the one with the highest priority is used.")]
	private int m_Priority;

	public override bool RequireLinkedArea => true;

	public int Priority => m_Priority;

	public AreaPartBounds Bounds => m_Bounds;

	public bool OverrideCamera => m_OverrideCamera;

	public bool OverrideLocalMap => m_OverrideLocalMap;

	[CanBeNull]
	private static RuntimeAreaSettings Settings => Game.Instance.LoadedAreaState?.Settings;

	public static Bounds GetCameraBounds([NotNull] BlueprintAreaPart areaPart)
	{
		AreaPartBounds areaPartBounds = Settings?.GetCameraBoundsOverride();
		if (!(areaPartBounds != null))
		{
			return areaPart.Bounds.CameraBounds;
		}
		return areaPartBounds.CameraBounds;
	}

	public static Bounds GetLocalMapBounds([NotNull] BlueprintAreaPart areaPart)
	{
		AreaPartBounds areaPartBounds = Settings?.GetLocalMapBoundsOverride();
		if (!(areaPartBounds != null))
		{
			return areaPart.Bounds.LocalMapBounds;
		}
		return areaPartBounds.LocalMapBounds;
	}

	protected override void OnEnter()
	{
		if (m_Bounds == null)
		{
			PFLog.Etudes.Error(base.OwnerBlueprint, "EtudeBracketOverrideAreaBounds: bounds asset is missing");
		}
		else
		{
			Settings?.AddAreaBoundsOverride(this);
		}
	}

	protected override void OnExit()
	{
		Settings?.RemoveAreaBoundsOverride(this);
	}

	protected override void OnResume()
	{
		OnEnter();
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
