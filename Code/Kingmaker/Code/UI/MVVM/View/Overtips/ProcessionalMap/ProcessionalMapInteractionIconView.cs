using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using Owlcat.Runtime.UI.MVVM;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap;

public abstract class ProcessionalMapInteractionIconView : ViewBase<ProcessionalMapInteractionVM>
{
	[Tooltip("The plate under the icon — one sprite for every interaction type, from UIConfig.ProcessionalInteractionIcons.Back. What is authored here is the placeholder used until the config has one.")]
	[SerializeField]
	private Image m_BackImage;

	[Tooltip("The interaction's own icon, drawn over the plate — per type from UIConfig.ProcessionalInteractionIcons.Icons. Switched off when neither the config nor the prefab has a sprite for the type, so an unauthored type shows a bare plate and not a white box.")]
	[SerializeField]
	private Image m_IconImage;

	[Tooltip("Material of the icon while the interaction is shown but inactive (InteractableConditions fail) — a desaturating PF/GUI/HSV material, since a tint only darkens a coloured sprite. Empty: the icon keeps its colours.")]
	[SerializeField]
	private Material m_InactiveIconMaterial;

	protected static UIConfig.ProcessionalMapInteractionIcons Icons => UIConfig.Instance.ProcessionalInteractionIcons;

	protected virtual void ApplyIcons(ProcessionalMapInteractionType type)
	{
		UIConfig.ProcessionalMapInteractionIcons icons = Icons;
		UIConfig.ProcessionalMapInteractionIcons.Entry entry = icons?.GetEntry(type);
		if (entry == null)
		{
			PFLog.UI.Log($"{GetType().Name}: no icon authored in UIConfig for interaction type '{type}', " + "keeping what the prefab authored.");
		}
		ApplySprite(m_BackImage, icons?.Back);
		ApplySprite(m_IconImage, entry?.Icon);
	}

	protected void ApplyIconInteractable(bool interactable)
	{
		if (!(m_IconImage == null) && !(m_InactiveIconMaterial == null))
		{
			m_IconImage.material = (interactable ? null : m_InactiveIconMaterial);
		}
	}

	protected static void ApplySprite(Image image, Sprite sprite)
	{
		if (!(image == null))
		{
			if (sprite != null)
			{
				image.sprite = sprite;
			}
			image.enabled = image.sprite != null;
		}
	}
}
