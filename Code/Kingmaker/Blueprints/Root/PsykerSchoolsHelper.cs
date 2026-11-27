using System;
using System.Linq;
using Kingmaker.UnitLogic.Progression.Features;
using UnityEngine;

namespace Kingmaker.Blueprints.Root;

[Serializable]
public class PsykerSchoolsHelper
{
	[SerializeField]
	private BlueprintAbilityGroupReference m_Divination;

	[SerializeField]
	private BlueprintAbilityGroupReference m_Biomancy;

	[SerializeField]
	private BlueprintAbilityGroupReference m_Pyromancy;

	[SerializeField]
	private BlueprintAbilityGroupReference m_Sanctic;

	[SerializeField]
	private BlueprintAbilityGroupReference m_Telepathy;

	[SerializeField]
	private BlueprintFeatureReference m_DivinationFeature;

	[SerializeField]
	private BlueprintFeatureReference m_BiomancyFeature;

	[SerializeField]
	private BlueprintFeatureReference m_PyromancyFeature;

	[SerializeField]
	private BlueprintFeatureReference m_SancticFeature;

	[SerializeField]
	private BlueprintFeatureReference m_TelepathyFeature;

	public BlueprintAbilityGroup Divination => m_Divination?.Get();

	public BlueprintAbilityGroup Biomancy => m_Biomancy?.Get();

	public BlueprintAbilityGroup Pyromancy => m_Pyromancy?.Get();

	public BlueprintAbilityGroup Sanctic => m_Sanctic?.Get();

	public BlueprintAbilityGroup Telepathy => m_Telepathy?.Get();

	public bool HasAnyPsykerSchool(ReferenceArrayProxy<BlueprintAbilityGroup> list)
	{
		return list.Any((BlueprintAbilityGroup g) => g == Divination || g == Biomancy || g == Pyromancy || g == Sanctic || g == Telepathy);
	}

	public BlueprintFeature GetMatchingFeature(BlueprintAbilityGroup group)
	{
		if (group == Divination)
		{
			return m_DivinationFeature?.Get();
		}
		if (group == Biomancy)
		{
			return m_BiomancyFeature?.Get();
		}
		if (group == Pyromancy)
		{
			return m_PyromancyFeature?.Get();
		}
		if (group == Sanctic)
		{
			return m_SancticFeature?.Get();
		}
		if (group == Telepathy)
		{
			return m_TelepathyFeature?.Get();
		}
		return null;
	}

	public BlueprintFeature GetPsykerSchoolFeature(ReferenceArrayProxy<BlueprintAbilityGroup> groups)
	{
		foreach (BlueprintAbilityGroup item in groups)
		{
			BlueprintFeature matchingFeature = GetMatchingFeature(item);
			if (matchingFeature != null)
			{
				return matchingFeature;
			}
		}
		return null;
	}
}
