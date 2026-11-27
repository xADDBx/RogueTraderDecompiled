using System.Collections.Generic;
using System.Globalization;
using Kingmaker.Blueprints.Encyclopedia;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;
using Kingmaker.Code.Utility;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Modifiers;
using Kingmaker.UI.Common;
using Kingmaker.UI.MVVM.VM.Tooltip.Bricks;
using Owlcat.Runtime.UI.Tooltips;

namespace Kingmaker.UI.MVVM.VM.Tooltip.Templates;

public class TooltipTemplateAbsorption : TooltipBaseTemplate
{
	private const int NeutralMultiplierPercents = 100;

	private readonly RuleCalculateStatsArmor m_StatsRule;

	private readonly BlueprintEncyclopediaGlossaryEntry m_AbsorptionGlossaryEntry;

	private readonly StatModifiersBreakdownData m_AbsoprtionValueModifiersData;

	public TooltipTemplateAbsorption(RuleCalculateStatsArmor statsRule)
	{
		m_StatsRule = statsRule;
		m_AbsorptionGlossaryEntry = UIUtility.GetGlossaryEntry("Absorption");
		StatModifiersBreakdown.AddCompositeModifiersManager(m_StatsRule.AbsorptionCompositeModifiers);
		m_AbsoprtionValueModifiersData = StatModifiersBreakdown.Build();
	}

	public override IEnumerable<ITooltipBrick> GetHeader(TooltipTemplateType type)
	{
		yield return new TooltipBrickTitle(m_AbsorptionGlossaryEntry?.Title);
	}

	public override IEnumerable<ITooltipBrick> GetBody(TooltipTemplateType type)
	{
		List<ITooltipBrick> list = new List<ITooltipBrick>();
		list.Add(new TooltipBrickSeparator());
		list.Add(new TooltipBrickIconStatValue(UIStrings.Instance.CharacterSheet.Equipment, UIConfig.Instance.PercentHelper.AddPercentTo(m_StatsRule.ResultBaseAbsorption), null, null, TooltipBrickIconStatValueType.Normal, TooltipBrickIconStatValueType.Normal, TooltipBrickIconStatValueStyle.Bold));
		AddAbsorptionModifiers(list);
		list.Add(new TooltipBrickText(UIStrings.Instance.Inspect.UnconditionalModifiers, TooltipTextType.Simple, isHeader: false, TooltipTextAlignment.Left));
		list.Add(new TooltipBrickText(m_AbsorptionGlossaryEntry?.GetDescription()));
		return list;
	}

	private void AddAbsorptionModifiers(List<ITooltipBrick> bricks)
	{
		if (m_AbsoprtionValueModifiersData.HasBonuses)
		{
			bricks.Add(new TooltipBricksGroupStart());
			AddAbsorptionModifiers(bricks, m_AbsoprtionValueModifiersData);
			bricks.Add(new TooltipBricksGroupEnd());
		}
	}

	private void AddAbsorptionModifiers(List<ITooltipBrick> bricks, StatModifiersBreakdownData breakdownData)
	{
		foreach (StatBonusEntry sortedBonuse in breakdownData.SortedBonuses)
		{
			string text = string.Empty;
			if (sortedBonuse.Descriptor != 0)
			{
				text = Game.Instance.BlueprintRoot.LocalizedTexts.Descriptors.GetText(sortedBonuse.Descriptor);
			}
			else if (!string.IsNullOrWhiteSpace(sortedBonuse.Source))
			{
				text = sortedBonuse.Source;
			}
			if (sortedBonuse.Descriptor != 0 && !string.IsNullOrWhiteSpace(sortedBonuse.Source))
			{
				text = text + " [" + sortedBonuse.Source + "]";
			}
			TooltipBrickIconStatValueType type = ((!((sortedBonuse.Type == ModifierType.PctMul || sortedBonuse.Type == ModifierType.PctMul_Extra) ? (sortedBonuse.Bonus < 100) : (sortedBonuse.Bonus < 0))) ? TooltipBrickIconStatValueType.Positive : TooltipBrickIconStatValueType.Negative);
			bricks.Add(new TooltipBrickIconStatValue(text, GetBonusValueText(sortedBonuse), null, null, type));
		}
	}

	private static string GetBonusValueText(StatBonusEntry bonus)
	{
		switch (bonus.Type)
		{
		case ModifierType.PctAdd:
			return "×" + ((float)bonus.Bonus / 100f + 1f).ToString(CultureInfo.InvariantCulture);
		case ModifierType.PctMul:
		case ModifierType.PctMul_Extra:
			return "×" + ((float)bonus.Bonus / 100f).ToString(CultureInfo.InvariantCulture);
		default:
		{
			string valueWithSign = UIConstsExtensions.GetValueWithSign(bonus.Bonus);
			return UIConfig.Instance.PercentHelper.AddPercentTo(valueWithSign);
		}
		}
	}
}
