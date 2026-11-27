using System;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Progression.Features;

namespace Kingmaker;

public struct ShowBossHPBarUIStruct
{
	public string Id;

	public string BossName;

	public Func<int> CurrentHPGetter;

	public Func<int> MaxHPGetter;

	public bool ShowThresholdMark;

	public Func<int> NextThresholdHPGetter;

	public BlueprintFeature ThresholdFeature;

	public MechanicEntity Boss;
}
