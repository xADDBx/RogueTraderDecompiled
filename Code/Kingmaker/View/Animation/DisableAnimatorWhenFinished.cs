using UnityEngine;

namespace Kingmaker.View.Animation;

public class DisableAnimatorWhenFinished : StateMachineBehaviour
{
	private bool m_ReachedEnd;

	public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
	{
		m_ReachedEnd = false;
	}

	public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
	{
		if (!(stateInfo.normalizedTime < 1f) && !animator.IsInTransition(layerIndex))
		{
			if (!m_ReachedEnd)
			{
				m_ReachedEnd = true;
			}
			else
			{
				animator.enabled = false;
			}
		}
	}
}
