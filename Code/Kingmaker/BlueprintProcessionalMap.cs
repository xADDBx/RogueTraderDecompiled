using System;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Camera;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using UnityEngine;

namespace Kingmaker;

[TypeId("9dbf653aa47bf6e47b7a77feb0e5c747")]
public class BlueprintProcessionalMap : BlueprintArea
{
	public bool AlsoRevealRouteNeighbours;

	[SerializeField]
	private BlueprintProcessionalMapObject.Reference m_StartMapObject;

	[Tooltip("Minimum played time, in minutes, between two autosaves made before flights to the same map object. 0 lets every such flight autosave.")]
	[SerializeField]
	[Min(0f)]
	private float m_TravelAutosaveCooldownMinutes = 1f;

	[Header("SpaceCombatBackgroundComposer")]
	[Tooltip("Space background shown by BackgroundComposerStandAlone while the ship is in the procession.")]
	public SpaceCombatBackgroundComposerConfigs BackgroundComposerConfig;

	public BlueprintProcessionalMapObject StartMapObject => m_StartMapObject?.Get();

	public TimeSpan TravelAutosaveCooldown => TimeSpan.FromMinutes(m_TravelAutosaveCooldownMinutes);

	public override GameModeType AreaStatGameMode => GameModeType.ProcessionalMap;

	public override BlueprintCameraSettings CameraSettings => BlueprintRoot.Instance.CameraRoot.ProcessionalGlobalMapSettings;

	public override SceneReference ActiveUIScene => GameScenes.ProcessionalMapUIRef;
}
