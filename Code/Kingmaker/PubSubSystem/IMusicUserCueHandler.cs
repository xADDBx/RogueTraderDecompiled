using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IMusicUserCueHandler : ISubscriber
{
	void HandleMusicUserCue(string cueName);
}
