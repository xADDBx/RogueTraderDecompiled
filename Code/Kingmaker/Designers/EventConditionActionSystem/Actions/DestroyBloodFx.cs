using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Visual.Particles;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.Visual.Effects.ParticleSumEmitter;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[AllowMultipleComponents]
[TypeId("2e416c77899789b48ad59315416068a8")]
public class DestroyBloodFx : GameAction
{
	protected override void RunAction()
	{
		FxHelper.DestroyAllBlood();
		MonoSingleton<ParticleSystemCustomSubEmitterDelegate>.Instance.ClearAllParticles();
	}

	public override string GetDescription()
	{
		return "Убирает с локации все лужи крови и FX расчленения, оставшиеся от смертей юнитов, вместе с упавшими на землю частицами (кости, мясо, капли). Срабатывает мгновенно, без затухания — ставить под фейд.";
	}

	public override string GetCaption()
	{
		return "Destroy blood fx";
	}
}
