using System;
using Kingmaker.Utility.Attributes;

namespace Kingmaker.AreaLogic.Etudes;

public struct EtudeShowCounterUIStruct
{
	public string Id;

	public EtudeUICounterTypes Type;

	public string Label;

	public bool ShowSubLabel;

	[ShowIf("ShowSubLabel")]
	public string SubLabel;

	public bool ShowAdditionalLabel;

	public string AdditionalLabel;

	public Func<int> ValueGetter;

	public Func<int> TargetValueGetter;

	public Func<int> AdditionalValueGetter;
}
