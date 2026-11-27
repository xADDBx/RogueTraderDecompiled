using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("5749ea2c4cd647345958d0a3b119ac09")]
[KDB("Заменяет юнита на другой BlueprintUnit — новая сущность со своими статами, мозгами, фичами, эквипом и размером; для всех проверок это новый юнит. Размер задаёт футпринт на сетке, но не масштабирует модель: другой силуэт — другой префаб.")]
public class ContextActionReplaceUnit : ContextAction
{
	[SerializeField]
	[KDB("Бп юнита, в которого превращаем.")]
	private BlueprintUnitReference m_TargetUnit;

	[KDB("Что делать с оригиналом: Replace — убрать без смерти (нет XP, лута и триггеров на смерть), KillBrutally — убить.")]
	public UnitReplacementPolicy Policy;

	[KDB("Не наследовать фракцию оригинала.")]
	public bool DoNotShareFaction;

	[KDB("Не наследовать боевую группу оригинала. Тогда пати не узнаёт о преемнике автоматически.")]
	public bool DoNotShareCombatGroup;

	[KDB("Не наследовать сумон-пулы оригинала.")]
	public bool DoNotShareSummonPools;

	[KDB("Дизайнерские триггеры входа и выхода из боя на подмене молчат — на обоих юнитах. Движковые события (ход, инициатива, моментум, UI) идут как обычно.")]
	public bool SuppressCombatTriggers;

	[KDB("Преемник катит свою инициативу вместо места оригинала. Без этого мультиход нового бп не применится.")]
	public bool RerollInitiative;

	[KDB("Если новый размер не влезает на место оригинала, преемник переезжает на ближайшую подходящую клетку.")]
	public bool SnapToNearestLegalCell;

	[KDB("Фх и тайминги перехода. Кросс-скейл заметен только на разных префабах.")]
	public Polymorph.VisualTransitionSettings VisualSettings;

	public BlueprintUnit TargetUnit => m_TargetUnit?.Get();

	public override string GetCaption()
	{
		string text = ((TargetUnit != null) ? TargetUnit.name : "???");
		return "Replace unit with " + text;
	}

	protected override void RunAction()
	{
		if (TargetUnit == null)
		{
			Element.LogError(this, "Target unit blueprint is not set up!");
			return;
		}
		if (!(base.Target?.Entity is BaseUnitEntity original))
		{
			Element.LogError(this, "Target is missing or not a BaseUnitEntity!");
			return;
		}
		UnitReplacementSettings settings = new UnitReplacementSettings
		{
			TargetUnit = TargetUnit,
			Policy = Policy,
			DoNotShareFaction = DoNotShareFaction,
			DoNotShareCombatGroup = DoNotShareCombatGroup,
			DoNotShareSummonPools = DoNotShareSummonPools,
			SuppressCombatTriggers = SuppressCombatTriggers,
			RerollInitiative = RerollInitiative,
			SnapToNearestLegalCell = SnapToNearestLegalCell,
			VisualSettings = VisualSettings
		};
		UnitHelper.ReplaceUnit(original, in settings);
	}
}
