using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Localization;
using Kingmaker.UI.Sound;
using UnityEngine;

namespace Kingmaker.Globalmap.Blueprints.Exploration;

[TypeId("7647257c40be5f745a92dae04af7ec47")]
public class BlueprintPointOfInterestActions : BlueprintPointOfInterest
{
	[SerializeField]
	[ShowCreator]
	[CanBeNull]
	[Tooltip("ActionsHolder blueprint to run when the point is clicked. Runs after the point is marked used.")]
	private ActionsReference m_InteractActionsHolder;

	[SerializeField]
	[Tooltip("Optional notification shown to the player on click. Leave empty for no notification.")]
	private LocalizedString m_InteractNotification;

	[SerializeField]
	[Tooltip("The point never becomes explored: every click runs the actions again. OnInteractedActions run only when the point is explored, e.g. by ExplorePointOfInterest.")]
	private bool m_IsRepeating;

	[SerializeField]
	[CanBeNull]
	[Tooltip("Optional UI sound played on click. Leave empty for no sound.")]
	private BlueprintUISound.UISound m_InteractSound;

	[CanBeNull]
	public ActionsHolder InteractActionsHolder => m_InteractActionsHolder?.Get();

	public string InteractNotification => m_InteractNotification;

	public bool IsRepeating => m_IsRepeating;

	[CanBeNull]
	public BlueprintUISound.UISound InteractSound => m_InteractSound;
}
