using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using UnityEngine;

namespace Kingmaker.Globalmap.Blueprints.SectorMap;

[TypeId("26ce44c3d7634d54afef5387f8b9b300")]
public class BlueprintSectorMapPointStarSystem : BlueprintSectorMapPoint
{
	[Serializable]
	public new class Reference : BlueprintReference<BlueprintSectorMapPointStarSystem>
	{
	}

	[CanBeNull]
	public BlueprintAreaReference StarSystemToTransit;

	[CanBeNull]
	public BlueprintAreaEnterPointReference StarSystemAreaPoint;

	[CanBeNull]
	public ConditionsChecker BookEventConditions;

	[CanBeNull]
	public BlueprintDialogReference OverrideBookEvent;

	public bool IsFakeSystem;

	[Tooltip("Areas this fake system stands for in the UI: an active quest objective whose Areas hit one of them puts a quest mark on this point.")]
	[ShowIf("IsFakeSystem")]
	[SerializeField]
	private List<BlueprintAreaReference> m_FakeSystemConnectedAreas = new List<BlueprintAreaReference>();

	[CanBeNull]
	public ConditionsChecker ConditionsToVisitAutomatically;

	public IEnumerable<BlueprintArea> FakeSystemConnectedAreas => m_FakeSystemConnectedAreas.EmptyIfNull().Dereference();
}
