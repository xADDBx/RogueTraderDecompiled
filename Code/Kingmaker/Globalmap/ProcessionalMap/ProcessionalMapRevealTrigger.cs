namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapRevealTrigger
{
	private bool _hasState;

	private bool _wasVisible;

	public void Update(bool hasState, bool visible, ProcessionalMapRevealAnimation animation)
	{
		if (!hasState)
		{
			return;
		}
		if (animation != null)
		{
			if (!visible)
			{
				animation.Stop();
			}
			else if (_hasState && !_wasVisible)
			{
				animation.Play();
			}
		}
		_hasState = true;
		_wasVisible = visible;
	}
}
