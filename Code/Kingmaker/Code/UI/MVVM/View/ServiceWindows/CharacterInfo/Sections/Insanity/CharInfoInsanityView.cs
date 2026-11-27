using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Abilities;
using Kingmaker.Code.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Insanity;
using Kingmaker.UI.Common;
using Owlcat.Runtime.Core.Utility;
using TMPro;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Insanity;

public class CharInfoInsanityView : CharInfoComponentView<CharInfoInsanityVM>
{
	[SerializeField]
	private TextMeshProUGUI m_Title;

	[SerializeField]
	protected CharInfoFeatureSimpleBaseView m_AbilityView;

	private AccessibilityTextHelper m_TextHelper;

	protected override void BindViewImplementation()
	{
		if (m_TextHelper == null)
		{
			m_TextHelper = new AccessibilityTextHelper(m_Title);
		}
		base.BindViewImplementation();
		m_Title.text = UIStrings.Instance.CharacterSheet.Insanity;
		m_TextHelper.UpdateTextSize();
	}

	protected override void DestroyViewImplementation()
	{
		m_AbilityView.Or(null)?.Unbind();
		base.DestroyViewImplementation();
		m_TextHelper.Dispose();
	}

	protected override void RefreshView()
	{
		base.RefreshView();
		bool hasInsanityAbility = base.ViewModel.HasInsanityAbility;
		m_AbilityView.SetActiveState(hasInsanityAbility);
		m_AbilityView.Bind(base.ViewModel.InsanityAbility);
		if (hasInsanityAbility)
		{
			Show();
		}
		else
		{
			Hide();
		}
	}
}
