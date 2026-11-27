using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Visual.CutsceneAura;
using Owlcat.QA.Validation;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("1dd3eed6a077fcb4daf40b333a11edb4")]
public class SetCutsceneAuraVisual : GameAction
{
	[ValidateNotNull]
	[SerializeReference]
	public AbstractUnitEvaluator Unit;

	[ValidateNotNull]
	[SerializeField]
	private BlueprintCutsceneAuraVisual.Reference m_Config;

	[Range(0f, 4f)]
	public int Level;

	[Tooltip("Transition time in seconds. Negative = Default Duration of the config, 0 = instant.")]
	public float Duration = -1f;

	public BlueprintCutsceneAuraVisual Config => m_Config?.Get();

	public override string GetCaption()
	{
		return $"Aura visual {Unit} → {Level} ({Config})";
	}

	public override string GetDescription()
	{
		string text = ((Duration < 0f) ? "по умолчанию из конфига" : $"{Duration} с");
		return $"Плавно переводит визуальную ауру {Config} юнита {Unit} на уровень {Level} " + "(0 — ауры нет). Время перехода: " + text + ". Уровень сохраняется. Только визуал, без механики.";
	}

	protected override void RunAction()
	{
		if (!(Unit.GetValue() is BaseUnitEntity baseUnitEntity))
		{
			PFLog.Default.Warning(string.Format("{0}: {1} is not a {2}", "SetCutsceneAuraVisual", Unit, "BaseUnitEntity"));
		}
		else
		{
			baseUnitEntity.GetOrCreate<UnitPartCutsceneAuraVisual>().SetLevel(Config, Level, Duration);
		}
	}
}
