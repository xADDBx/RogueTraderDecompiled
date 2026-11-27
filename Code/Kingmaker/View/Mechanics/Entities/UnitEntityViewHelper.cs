using JetBrains.Annotations;
using Kingmaker.Code.Enums.Helper;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Visual.Animation;
using Kingmaker.Visual.CharactersRigidbody;
using UnityEngine;

namespace Kingmaker.View.Mechanics.Entities;

public static class UnitEntityViewHelper
{
	public static IKController GetIKControllerOptional([NotNull] this AbstractUnitEntityView view)
	{
		return (view as UnitEntityView)?.IkController;
	}

	public static RigidbodyCreatureController GetRigidbodyControllerOptional([NotNull] this AbstractUnitEntityView view)
	{
		return (view as UnitEntityView)?.RigidbodyController;
	}

	public static Vector3 GetViewPosition([NotNull] this AbstractUnitEntityView view, Vector3 mechanicsPosition)
	{
		if (view.MovementAgent.NodeLinkTraverser.IsTraverseNow)
		{
			return SizePathfindingHelper.FromMechanicsToViewPosition(view.EntityData, mechanicsPosition);
		}
		Vector3 viewPositionOnGround = view.GetViewPositionOnGround(mechanicsPosition);
		UnitPartJump unitPartJump = view.EntityData?.GetOptional<UnitPartJump>();
		if (unitPartJump != null && unitPartJump.TryGetMinFlightHeight(out var minHeight))
		{
			viewPositionOnGround.y = Mathf.Max(viewPositionOnGround.y, minHeight + view.EntityData.FlyHeight);
		}
		return viewPositionOnGround;
	}
}
