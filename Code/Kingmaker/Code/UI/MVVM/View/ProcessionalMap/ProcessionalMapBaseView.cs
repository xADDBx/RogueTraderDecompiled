using Kingmaker.Code.UI.MVVM.View.ProcessionalMap.InputLayers;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.MVVM;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap;

public abstract class ProcessionalMapBaseView : ViewBase<ProcessionalMapVM>, IInitializable
{
	public const string ProcessionalMapBaseInputLayerContextName = "ProcessionalMapBaseInputLayer";

	protected ProcessionalMapMainInputLayer ProcessionalMapBaseInputLayer;

	public virtual void Initialize()
	{
	}

	protected override void BindViewImplementation()
	{
		ProcessionalMapBaseInputLayer = new ProcessionalMapMainInputLayer
		{
			ContextName = "ProcessionalMapBaseInputLayer"
		};
		CreateBaseInputImpl(ProcessionalMapBaseInputLayer);
		GamePad.Instance.SetBaseLayer(ProcessionalMapBaseInputLayer);
	}

	protected override void DestroyViewImplementation()
	{
		GamePad.Instance.SetBaseLayer(null);
		ProcessionalMapBaseInputLayer?.Dispose();
		ProcessionalMapBaseInputLayer = null;
	}

	protected virtual void CreateBaseInputImpl(InputLayer baseInputLayer)
	{
	}
}
