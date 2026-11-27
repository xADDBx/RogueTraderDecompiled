using System;
using Kingmaker.Localization;
using Owlcat.Runtime.Core.Utility.EditorAttributes;

namespace Kingmaker.Blueprints.Root.Strings;

[Serializable]
public class UIRedirectStrings
{
	[InfoBox("Name of the projectile-redirection defence on its chance row in the attack breakdown, shown next to the rolled chance.")]
	public LocalizedString Redirect;
}
