using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("bde8162b6860747428158d8501c63db7")]
[KDB("Триггер изменения завесы, срабатывающий ПОСЛЕ обновления счётчика завесы (на событии IVeilThicknessChangedHandler из сеттера VeilThicknessCounter). Геттеры текущего значения завесы внутри экшенов вернут УЖЕ НОВОЕ значение. Экшены всегда выполняются на носителе фичи. Если нужно сработать ВО ВРЕМЯ расчёта правила (со СТАРЫМ значением завесы) и/или с таргетом-инициатором — используйте VeilChangeTrigger.")]
public class VeilThicknessChangedTrigger : UnitFactComponentDelegate, IVeilThicknessChangedHandler, ISubscriber, IHashable
{
	[KDB("Экшены при любом изменении значения завесы (и вверх, и вниз).")]
	public ActionList ActionsOnVeilChange;

	[KDB("Экшены, когда завеса выросла.")]
	public ActionList ActionsOnMoreVeil;

	[KDB("Экшены, когда завеса упала.")]
	public ActionList ActionsOnLessVeil;

	[KDB("Экшены, когда значение завесы не изменилось.")]
	public ActionList ActionsOnUnchangedVeil;

	public void HandleVeilThicknessValueChanged(int delta, int value)
	{
		if (base.Owner.IsPreview)
		{
			return;
		}
		if (delta == 0)
		{
			base.Fact.RunActionInContext(ActionsOnUnchangedVeil, base.Owner);
			return;
		}
		base.Fact.RunActionInContext(ActionsOnVeilChange, base.Owner);
		if (delta > 0)
		{
			base.Fact.RunActionInContext(ActionsOnMoreVeil, base.Owner);
		}
		else
		{
			base.Fact.RunActionInContext(ActionsOnLessVeil, base.Owner);
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
