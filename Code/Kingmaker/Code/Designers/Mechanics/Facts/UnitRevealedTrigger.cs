using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Code.Designers.Mechanics.Facts;

[KDB("Выполняет Actions, когда игрок впервые увидел юнита (например, сразу после призыва). Срабатывает один раз за жизнь юнита; после загрузки сейва повторно не срабатывает. Юнит, появившийся вне поля зрения, сработает позже — когда его впервые увидят.")]
[AllowedOn(typeof(BlueprintUnit))]
[TypeId("8a149fca8b037e04eaed033e940bdf7a")]
public class UnitRevealedTrigger : UnitFactComponentDelegate, IEntityRevealedHandler<EntitySubscriber>, IEntityRevealedHandler, ISubscriber<IEntity>, ISubscriber, IEventTag<IEntityRevealedHandler, EntitySubscriber>, IHashable
{
	public ActionList Actions;

	public void HandleEntityRevealed()
	{
		if (base.Owner.IsPreview)
		{
			return;
		}
		using (base.Fact.MaybeContext?.GetDataScope(base.OwnerTargetWrapper))
		{
			base.Fact.RunActionInContext(Actions, base.OwnerTargetWrapper);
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
