using UnityEngine.Serialization;

namespace Kingmaker.Blueprints.Root.Strings;

public class UIStrings : StringsContainer
{
	public UIMeinMenuTexts MainMenu;

	public UITextCharSheet CharacterSheet;

	public UITextInventory InventoryScreen;

	public UITextGlobalMap GlobalMap;

	public UITextSystemMap SystemMap;

	public UITextGlobalMapPassages GlobalMapPassages;

	public UITextBookEvent BookEvent;

	public UITextAlignment Alignment;

	public UITextActionBar ActionBar;

	public UICommonTexts CommonTexts;

	public UIPartySelectorTexts PartyTexts;

	public UINetLobbyTexts NetLobbyTexts;

	public UINetRolesTexts NetRolesTexts;

	public UINetLobbyErrorsTexts NetLobbyErrorsTexts;

	public UIActionText ActionTexts;

	public UITooltips Tooltips;

	public UITooltipElementLabels TooltipsElementLabels;

	public UISkillcheckTooltip SkillcheckTooltips;

	public UITutorial Tutorial;

	public UITextSettingsUI SettingsUI;

	public UICombatTexts CombatTexts;

	public UITurnBasedTexts TurnBasedTexts;

	public UISpaceCombatTexts SpaceCombatTexts;

	public UIExplorationTexts ExplorationTexts;

	public UIColonizationTexts ColonizationTexts;

	public UIColonyProjectsTexts ColonyProjectsTexts;

	public UIColonyProjectsRewards ColonyProjectsRewards;

	public UIColonyProjectsRequirements ColonyProjectsRequirements;

	public UIColonyNotificationTexts ColonyNotificationTexts;

	public UIColonyEventsTexts ColonyEventsTexts;

	public UIColonyTraitsTexts ColonyTraitsTexts;

	public UITermsOfUseTexts TermsOfUseTexts;

	public UIDialog Dialog;

	public UISaveLoadTexts SaveLoadTexts;

	public UIVendor Vendor;

	public UIShipCustomization ShipCustomization;

	public UICharGen CharGen;

	public UIChangeAppearance ChangeAppearance;

	public UINewGame NewGameWin;

	public UIGameOverScreen GameOverScreen;

	public UINotificationTexts NotificationTexts;

	public UIQuestNotificationTexts QuestNotificationTexts;

	public UIKeyboardTexts KeyboardTexts;

	public UILoot LootWindow;

	public UIQuesJournalTexts QuesJournalTexts;

	public UITransitionTexts Transition;

	public GroupChangerTexts GroupChangerTexts;

	public UIContextMenu ContextMenu;

	public EncyclopediaTexts EncyclopediaTexts;

	public UIControllerModeTexts ControllerModeTexts;

	public UIProfitFactorTexts ProfitFactorTexts;

	public UICombativityTexts CombativityTexts;

	public UIBugReport UIBugReport;

	public UIFeedbackPopupTexts FeedbackPopupTexts;

	public UIAbilityTexts AbilityTexts;

	public UICargoTexts CargoTexts;

	public UIPropertyNames UIPropertyNames;

	public HUDTexts HUDTexts;

	public UIxBoxTexts XBoxTexts;

	public UINintendoSwitchTexts NintendoSwitchTexts;

	public UICombatLogTexts CombatLog;

	public UIInspect Inspect;

	public UIInteractableSettingsReasons InteractableSettingsReasons;

	public UIOvertips Overtips;

	public UIFormationTexts FormationTexts;

	public UILocalMapTexts LocalMapTexts;

	public UICredits Credits;

	public UIEscapeMenu EscapeMenu;

	public UIEpilogues Epilogues;

	public UIDlcManager DlcManager;

	public UIPopupWindows PopUps;

	public UIWeaponCategories WeaponCategories;

	[FormerlySerializedAs("CharscreenPets")]
	public UIPets Pets;

	public UIBlockStrings BlockStrings;

	public UIRedirectStrings RedirectStrings;

	public UIAugmentations UIAugmentations;

	public UITimer UITimer;

	public UIDarkHeresyPopUp UIDarkHeresyPopUp;

	public static UIStrings Instance => LocalizedTexts.Instance.UserInterfacesText;
}
