using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.UI.Common;
using Owlcat.Runtime.UI.Tooltips;
using TMPro;

namespace Kingmaker.Code.UI.MVVM.VM.Tooltip.Templates;

public class TooltipTemplateProcessionalMapNode : TooltipBaseTemplate
{
	private readonly ProcessionalMapObjectEntity m_Node;

	public TooltipTemplateProcessionalMapNode(ProcessionalMapObjectEntity node)
	{
		m_Node = node;
	}

	public override IEnumerable<ITooltipBrick> GetHeader(TooltipTemplateType type)
	{
		ProcessionalMapDangerLevel dangerLevel = m_Node.DangerLevel;
		if (dangerLevel != 0)
		{
			yield return CreateDangerLevelBrick(dangerLevel);
		}
		yield return new TooltipBrickTitle(m_Node.AuthoredName);
	}

	public override IEnumerable<ITooltipBrick> GetBody(TooltipTemplateType type)
	{
		List<string> questNames = UIUtilitySpaceQuests.GetQuestsStringList(UIUtilitySpaceQuests.GetQuestsForProcessionalMapObject(m_Node), null);
		if (questNames.Count > 0)
		{
			yield return new TooltipBrickTitle(UIStrings.Instance.QuesJournalTexts.Quests, TooltipTitleType.H3, TextAlignmentOptions.Left);
			yield return new TooltipBrickUnifiedStatus(UnifiedStatus.Quest, string.Join(Environment.NewLine, questNames));
		}
	}

	private static TooltipBrickDangerLevel CreateDangerLevelBrick(ProcessionalMapDangerLevel dangerLevel)
	{
		UIConfig.ProcessionalDangerLevelVisuals.Entry entry = UIConfig.Instance.ProcessionalDangerVisuals.Get(dangerLevel);
		return new TooltipBrickDangerLevel(UIStrings.Instance.ExplorationTexts.GetProcessionalDangerLevelName(dangerLevel), entry.Background, entry.Skull, entry.SkullsPerSide);
	}
}
