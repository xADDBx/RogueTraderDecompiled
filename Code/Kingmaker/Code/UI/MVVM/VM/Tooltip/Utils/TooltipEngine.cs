using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.View.Tooltip;
using Kingmaker.Code.UI.MVVM.View.Tooltip.Bricks;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.UI.MVVM.View.Tooltip.Bricks;
using Kingmaker.UI.MVVM.View.Tooltip.PC.Bricks;
using Kingmaker.UI.MVVM.View.Tooltip.PC.Bricks.CombatLog;
using Kingmaker.UI.MVVM.VM.Tooltip.Bricks;
using Kingmaker.UI.MVVM.VM.Tooltip.Bricks.CombatLog;
using Owlcat.Runtime.UI.Tooltips;
using Owlcat.Runtime.UI.Utility;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;

public static class TooltipEngine
{
	private static readonly List<Vector2> DefaultPivots = new List<Vector2>
	{
		new Vector2(0.5f, 1f),
		new Vector2(0.5f, 0f),
		new Vector2(0f, 0.5f),
		new Vector2(1f, 0.5f),
		new Vector2(0f, 0f),
		new Vector2(1f, 0f),
		new Vector2(0f, 1f),
		new Vector2(1f, 1f)
	};

	public static MonoBehaviour GetBrickView(TooltipBricksView config, TooltipBaseBrickVM vm)
	{
		if (!(vm is TooltipBrickTimerVM viewModel))
		{
			if (!(vm is TooltipBrickTextVM viewModel2))
			{
				if (!(vm is TooltipBrickSeparatorVM viewModel3))
				{
					if (!(vm is TooltipBrickSpaceVM viewModel4))
					{
						if (!(vm is TooltipBrickTitleVM viewModel5))
						{
							if (!(vm is TooltipBrickPictureVM viewModel6))
							{
								if (!(vm is TooltipBrickPortraitAndNameVM viewModel7))
								{
									if (!(vm is TooltipBrickItemIconAndNameVM viewModel8))
									{
										if (!(vm is TooltipBrickResourceIconAndNameVM viewModel9))
										{
											if (!(vm is TooltipBrickColonyProjectProgressVM viewModel10))
											{
												if (!(vm is TooltipBrickPFIconAndNameVM viewModel11))
												{
													if (!(vm is TooltipBrickIconAndNameVM viewModel12))
													{
														if (!(vm is TooltipBrickFactionStatusVM viewModel13))
														{
															if (!(vm is TooltipBrickItemFooterVM viewModel14))
															{
																if (!(vm is TooltipBrickTripleTextVM viewModel15))
																{
																	if (!(vm is TooltipBrickDoubleTextVM viewModel16))
																	{
																		if (!(vm is TooltipBrickIconValueStatVM viewModel17))
																		{
																			if (!(vm is TooltipBrickIconStatValueVM viewModel18))
																			{
																				if (!(vm is TooltipBrickTwoColumnsStatVM viewModel19))
																				{
																					if (!(vm is TooltipBrickValueStatFormulaVM viewModel20))
																					{
																						if (!(vm is TooltipBrickEntityHeaderVM viewModel21))
																						{
																							if (!(vm is TooltipBrickBuffVM viewModel22))
																							{
																								if (!(vm is TooltipBrickBuffDOTVM viewModel23))
																								{
																									if (!(vm is TooltipBrickWeaponDOTInitialDamageVM viewModel24))
																									{
																										if (!(vm is TooltipBrickFeatureVM tooltipBrickFeatureVM))
																										{
																											if (!(vm is TooltipBrickAbilityScoresBlockVM viewModel25))
																											{
																												if (!(vm is TooltipBrickAbilityScoresVM viewModel26))
																												{
																													if (!(vm is TooltipBrickEncumbranceVM viewModel27))
																													{
																														if (!(vm is TooltipBrickButtonVM viewModel28))
																														{
																															if (!(vm is TooltipBrickHistoryManagementVM viewModel29))
																															{
																																if (!(vm is TooltipBrickNonStackVm viewModel30))
																																{
																																	if (!(vm is TooltipBrickPrerequisiteVM viewModel31))
																																	{
																																		if (!(vm is TooltipBrickRateVM viewModel32))
																																		{
																																			if (!(vm is TooltipBrickFeatureDescriptionVM viewModel33))
																																			{
																																				if (!(vm is TooltipBrickSkillsVM viewModel34))
																																				{
																																					if (!(vm is TooltipBrickAbilityTargetVM viewModel35))
																																					{
																																						if (!(vm is TooltipBrickHintVM viewModel36))
																																						{
																																							if (!(vm is TooltipBrickPlanetInfoVM viewModel37))
																																							{
																																								if (!(vm is TooltipBrickOtherObjectsInfoVM viewModel38))
																																								{
																																									if (!(vm is TooltipBrickAnomalyInfoVM viewModel39))
																																									{
																																										if (!(vm is TooltipBrickResourceInfoVM viewModel40))
																																										{
																																											if (!(vm is TooltipBrickUnifiedStatusVM viewModel41))
																																											{
																																												if (!(vm is TooltipBrickProfitFactorVM viewModel42))
																																												{
																																													if (!(vm is TooltipBrickIconPatternVM viewModel43))
																																													{
																																														if (!(vm is TooltipBrickAbilitiesListVM viewModel44))
																																														{
																																															if (!(vm is TooltipBricksGroupVM tooltipBricksGroupVM))
																																															{
																																																if (!(vm is TooltipBrickCargoCapacityVM viewModel45))
																																																{
																																																	if (!(vm is TooltipBrickGlobalMapPositionVM viewModel46))
																																																	{
																																																		if (!(vm is TooltipBrickMomentumPortraitVM viewModel47))
																																																		{
																																																			if (!(vm is TooltipBricksMomentumPortraitsVM viewModel48))
																																																			{
																																																				if (!(vm is TooltipBrickPortraitFeaturesVM viewModel49))
																																																				{
																																																					if (!(vm is TooltipBrickSliderVM viewModel50))
																																																					{
																																																						if (!(vm is TooltipBrickWeaponSetVM viewModel51))
																																																						{
																																																							if (!(vm is TooltipBrickArmorStatsVM viewModel52))
																																																							{
																																																								if (!(vm is TooltipBrickEventVM viewModel53))
																																																								{
																																																									if (!(vm is TooltipBrickIconAndTextWithCustomColorsVM viewModel54))
																																																									{
																																																										if (!(vm is TooltipBrickChanceVM viewModel55))
																																																										{
																																																											if (!(vm is TooltipBrickShotDirectionVM viewModel56))
																																																											{
																																																												if (!(vm is TooltipBrickShotDirectionWithNameVM viewModel57))
																																																												{
																																																													if (!(vm is TooltipBrickIconTextVM viewModel58))
																																																													{
																																																														if (!(vm is TooltipBrickTextValueVM viewModel59))
																																																														{
																																																															if (!(vm is TooltipBrickTextSignatureValueVM viewModel60))
																																																															{
																																																																if (!(vm is TooltipBrickDamageRangeVM viewModel61))
																																																																{
																																																																	if (!(vm is TooltipBrickWidgetVM viewModel62))
																																																																	{
																																																																		if (!(vm is TooltipBrickIconTextValueVM viewModel63))
																																																																		{
																																																																			if (!(vm is TooltipBrickTriggeredAutoVM viewModel64))
																																																																			{
																																																																				if (!(vm is TooltipBrickMinimalAdmissibleDamageVM viewModel65))
																																																																				{
																																																																					if (!(vm is TooltipBrickCalculatedFormulaVM viewModel66))
																																																																					{
																																																																						if (!(vm is TooltipBrickDamageNullifierVM viewModel67))
																																																																						{
																																																																							if (!(vm is TooltipBrickTitleWithIconVM viewModel68))
																																																																							{
																																																																								if (!(vm is TooltipBrickRankEntrySelectionVM viewModel69))
																																																																								{
																																																																									if (!(vm is TooltipBrickTextBackgroundVM viewModel70))
																																																																									{
																																																																										if (!(vm is TooltipBrickDangerLevelVM viewModel71))
																																																																										{
																																																																											if (!(vm is TooltipBrickNestedMessageVM viewModel72))
																																																																											{
																																																																												if (!(vm is TooltipBrickAttributeVM viewModel73))
																																																																												{
																																																																													if (!(vm is TooltipBrickItemHeaderVM viewModel74))
																																																																													{
																																																																														if (!(vm is TooltipBrickLastUsedAbilityPaperVM viewModel75))
																																																																														{
																																																																															if (!(vm is TooltipBrickPetInfoVM viewModel76))
																																																																															{
																																																																																if (!(vm is TooltipBrickShortLabelVM viewModel77))
																																																																																{
																																																																																	if (!(vm is TooltipBrickOverseerPaperVM viewModel78))
																																																																																	{
																																																																																		if (!(vm is TooltipBrickProtocolPetVM viewModel79))
																																																																																		{
																																																																																			if (!(vm is TooltipBrickRecommendPaperVM viewModel80))
																																																																																			{
																																																																																				if (!(vm is TooltipBrickCantUsePaperVM viewModel81))
																																																																																				{
																																																																																					if (!(vm is TooltipBrickAttackOfOpportunityPaperVM viewModel82))
																																																																																					{
																																																																																						if (vm is TooltipBrickShipInspectSchemeVM viewModel83)
																																																																																						{
																																																																																							TooltipBrickShipInspectSchemeView widget = WidgetFactory.GetWidget(config.BrickShipInspectSchemeView, activate: true, strictMatching: true);
																																																																																							widget.Bind(viewModel83);
																																																																																							return widget;
																																																																																						}
																																																																																						return null;
																																																																																					}
																																																																																					TooltipBrickAttackOfOpportunityPaperView widget2 = WidgetFactory.GetWidget(config.BrickAttackOfOpportunityPaperView, activate: true, strictMatching: true);
																																																																																					widget2.Bind(viewModel82);
																																																																																					return widget2;
																																																																																				}
																																																																																				TooltipBrickCantUsePaperView widget3 = WidgetFactory.GetWidget(config.BrickCantUsePaperView, activate: true, strictMatching: true);
																																																																																				widget3.Bind(viewModel81);
																																																																																				return widget3;
																																																																																			}
																																																																																			TooltipBrickRecommendPaperView widget4 = WidgetFactory.GetWidget(config.BrickRecommendPaperView, activate: true, strictMatching: true);
																																																																																			widget4.Bind(viewModel80);
																																																																																			return widget4;
																																																																																		}
																																																																																		TooltipBrickProtocolPetView widget5 = WidgetFactory.GetWidget(config.BrickProtocolPetView, activate: true, strictMatching: true);
																																																																																		widget5.Bind(viewModel79);
																																																																																		return widget5;
																																																																																	}
																																																																																	TooltipBrickOverseerPaperView widget6 = WidgetFactory.GetWidget(config.BrickOverseerPaperView, activate: true, strictMatching: true);
																																																																																	widget6.Bind(viewModel78);
																																																																																	return widget6;
																																																																																}
																																																																																TooltipBrickShortLabelView widget7 = WidgetFactory.GetWidget(config.BrickShortLabelView, activate: true, strictMatching: true);
																																																																																widget7.Bind(viewModel77);
																																																																																return widget7;
																																																																															}
																																																																															TooltipBrickPetInfoView widget8 = WidgetFactory.GetWidget(config.BrickPetInfoView, activate: true, strictMatching: true);
																																																																															widget8.Bind(viewModel76);
																																																																															return widget8;
																																																																														}
																																																																														TooltipBrickLastUsedAbilityPaperView widget9 = WidgetFactory.GetWidget(config.BrickLastUsedAbilityPaperView, activate: true, strictMatching: true);
																																																																														widget9.Bind(viewModel75);
																																																																														return widget9;
																																																																													}
																																																																													TooltipBrickItemHeaderView widget10 = WidgetFactory.GetWidget(config.BrickItemHeaderView, activate: true, strictMatching: true);
																																																																													widget10.Bind(viewModel74);
																																																																													return widget10;
																																																																												}
																																																																												TooltipBrickAttributeView widget11 = WidgetFactory.GetWidget(config.BrickAttributeView, activate: true, strictMatching: true);
																																																																												widget11.Bind(viewModel73);
																																																																												return widget11;
																																																																											}
																																																																											TooltipBrickNestedMessageView widget12 = WidgetFactory.GetWidget(config.BrickNestedMessageView, activate: true, strictMatching: true);
																																																																											widget12.Bind(viewModel72);
																																																																											return widget12;
																																																																										}
																																																																										TooltipBrickDangerLevelView widget13 = WidgetFactory.GetWidget(config.DangerLevelView, activate: true, strictMatching: true);
																																																																										widget13.Bind(viewModel71);
																																																																										return widget13;
																																																																									}
																																																																									TooltipBrickTextBackgroundView widget14 = WidgetFactory.GetWidget(config.BrickTextBackgroundView, activate: true, strictMatching: true);
																																																																									widget14.Bind(viewModel70);
																																																																									return widget14;
																																																																								}
																																																																								TooltipBrickRankEntrySelectionView widget15 = WidgetFactory.GetWidget(config.BrickRankEntrySelectionView, activate: true, strictMatching: true);
																																																																								widget15.Bind(viewModel69);
																																																																								return widget15;
																																																																							}
																																																																							TooltipBrickTitleWithIconView widget16 = WidgetFactory.GetWidget(config.BrickTitleWithIconView, activate: true, strictMatching: true);
																																																																							widget16.Bind(viewModel68);
																																																																							return widget16;
																																																																						}
																																																																						TooltipBrickDamageNullifierView widget17 = WidgetFactory.GetWidget(config.BrickDamageNullifierView, activate: true, strictMatching: true);
																																																																						widget17.Bind(viewModel67);
																																																																						return widget17;
																																																																					}
																																																																					TooltipBrickCalculatedFormulaView widget18 = WidgetFactory.GetWidget(config.CalculatedFormulaView, activate: true, strictMatching: true);
																																																																					widget18.Bind(viewModel66);
																																																																					return widget18;
																																																																				}
																																																																				TooltipBrickMinimalAdmissibleDamageView widget19 = WidgetFactory.GetWidget(config.BrickMinimalAdmissibleDamageView, activate: true, strictMatching: true);
																																																																				widget19.Bind(viewModel65);
																																																																				return widget19;
																																																																			}
																																																																			TooltipBrickTriggeredAutoView widget20 = WidgetFactory.GetWidget(config.BrickTriggeredAutoView, activate: true, strictMatching: true);
																																																																			widget20.Bind(viewModel64);
																																																																			return widget20;
																																																																		}
																																																																		TooltipBrickIconTextValueView widget21 = WidgetFactory.GetWidget(config.BrickIconTextValueView, activate: true, strictMatching: true);
																																																																		widget21.Bind(viewModel63);
																																																																		return widget21;
																																																																	}
																																																																	TooltipBrickWidgetView widget22 = WidgetFactory.GetWidget(config.BrickWidgetView, activate: true, strictMatching: true);
																																																																	widget22.Bind(viewModel62);
																																																																	return widget22;
																																																																}
																																																																TooltipBrickDamageRangeView widget23 = WidgetFactory.GetWidget(config.BrickDamageRangeView, activate: true, strictMatching: true);
																																																																widget23.Bind(viewModel61);
																																																																return widget23;
																																																															}
																																																															TooltipBrickTextSignatureValueView widget24 = WidgetFactory.GetWidget(config.BrickTextSignatureValueView, activate: true, strictMatching: true);
																																																															widget24.Bind(viewModel60);
																																																															return widget24;
																																																														}
																																																														TooltipBrickTextValueView widget25 = WidgetFactory.GetWidget(config.BrickTextValueView, activate: true, strictMatching: true);
																																																														widget25.Bind(viewModel59);
																																																														return widget25;
																																																													}
																																																													TooltipBrickIconTextView widget26 = WidgetFactory.GetWidget(config.BrickIconTextView, activate: true, strictMatching: true);
																																																													widget26.Bind(viewModel58);
																																																													return widget26;
																																																												}
																																																												TooltipBrickShotDeviationWithNameView widget27 = WidgetFactory.GetWidget(config.BrickShotDeviationWithNameView, activate: true, strictMatching: true);
																																																												widget27.Bind(viewModel57);
																																																												return widget27;
																																																											}
																																																											TooltipBrickShotDeviationView widget28 = WidgetFactory.GetWidget(config.BrickShotDeviationView, activate: true, strictMatching: true);
																																																											widget28.Bind(viewModel56);
																																																											return widget28;
																																																										}
																																																										TooltipBrickChanceView widget29 = WidgetFactory.GetWidget(config.BrickChanceView, activate: true, strictMatching: true);
																																																										widget29.Bind(viewModel55);
																																																										return widget29;
																																																									}
																																																									TooltipBrickIconAndTextWithCustomColorsView widget30 = WidgetFactory.GetWidget(config.IconAndTextWithCustomColorsView, activate: true, strictMatching: true);
																																																									widget30.Bind(viewModel54);
																																																									return widget30;
																																																								}
																																																								TooltipBrickEventsView widget31 = WidgetFactory.GetWidget(config.EventsView, activate: true, strictMatching: true);
																																																								widget31.Bind(viewModel53);
																																																								return widget31;
																																																							}
																																																							TooltipBrickArmorStatsView widget32 = WidgetFactory.GetWidget(config.ArmorStatsView, activate: true, strictMatching: true);
																																																							widget32.Bind(viewModel52);
																																																							return widget32;
																																																						}
																																																						TooltipBrickWeaponSetView widget33 = WidgetFactory.GetWidget(config.WeaponSetView, activate: true, strictMatching: true);
																																																						widget33.Bind(viewModel51);
																																																						return widget33;
																																																					}
																																																					TooltipBrickSliderView widget34 = WidgetFactory.GetWidget(config.SliderView, activate: true, strictMatching: true);
																																																					widget34.Bind(viewModel50);
																																																					return widget34;
																																																				}
																																																				TooltipBrickPortraitFeaturesView widget35 = WidgetFactory.GetWidget(config.PortraitFeaturesView, activate: true, strictMatching: true);
																																																				widget35.Bind(viewModel49);
																																																				return widget35;
																																																			}
																																																			TooltipBricksMomentumPortraitsView widget36 = WidgetFactory.GetWidget(config.MomentumPortraitsView, activate: true, strictMatching: true);
																																																			widget36.Bind(viewModel48);
																																																			return widget36;
																																																		}
																																																		TooltipBrickMomentumPortraitView widget37 = WidgetFactory.GetWidget(config.MomentumPortraitView, activate: true, strictMatching: true);
																																																		widget37.Bind(viewModel47);
																																																		return widget37;
																																																	}
																																																	TooltipBrickGlobalMapPositionView widget38 = WidgetFactory.GetWidget(config.GlobalMapPositionView, activate: true, strictMatching: true);
																																																	widget38.Bind(viewModel46);
																																																	return widget38;
																																																}
																																																TooltipBrickCargoCapacityView widget39 = WidgetFactory.GetWidget(config.CargoCapacityView, activate: true, strictMatching: true);
																																																widget39.Bind(viewModel45);
																																																return widget39;
																																															}
																																															if (tooltipBricksGroupVM.Type == TooltipBricksGroupType.Start)
																																															{
																																																TooltipBricksGroupView widget40 = WidgetFactory.GetWidget(config.BricksGroupView, activate: true, strictMatching: true);
																																																widget40.Bind(tooltipBricksGroupVM);
																																																return widget40;
																																															}
																																															return null;
																																														}
																																														TooltipBrickAbilitiesListView widget41 = WidgetFactory.GetWidget(config.AbilitiesListView, activate: true, strictMatching: true);
																																														widget41.Bind(viewModel44);
																																														return widget41;
																																													}
																																													TooltipBrickIconPatternView widget42 = WidgetFactory.GetWidget(config.IconPatternView, activate: true, strictMatching: true);
																																													widget42.Bind(viewModel43);
																																													return widget42;
																																												}
																																												TooltipBrickProfitFactorView widget43 = WidgetFactory.GetWidget(config.ProfitFactorView, activate: true, strictMatching: true);
																																												widget43.Bind(viewModel42);
																																												return widget43;
																																											}
																																											TooltipBrickUnifiedStatusView widget44 = WidgetFactory.GetWidget(config.UnifiedStatusView, activate: true, strictMatching: true);
																																											widget44.Bind(viewModel41);
																																											return widget44;
																																										}
																																										TooltipBrickResourceInfoView widget45 = WidgetFactory.GetWidget(config.ResourceInfoView, activate: true, strictMatching: true);
																																										widget45.Bind(viewModel40);
																																										return widget45;
																																									}
																																									TooltipBrickAnomalyInfoView widget46 = WidgetFactory.GetWidget(config.AnomalyInfoView, activate: true, strictMatching: true);
																																									widget46.Bind(viewModel39);
																																									return widget46;
																																								}
																																								TooltipBrickOtherObjectsInfoView widget47 = WidgetFactory.GetWidget(config.OtherObjectsInfoView, activate: true, strictMatching: true);
																																								widget47.Bind(viewModel38);
																																								return widget47;
																																							}
																																							TooltipBrickPlanetInfoView widget48 = WidgetFactory.GetWidget(config.PlanetInfoView, activate: true, strictMatching: true);
																																							widget48.Bind(viewModel37);
																																							return widget48;
																																						}
																																						TooltipBrickHintView widget49 = WidgetFactory.GetWidget(config.BrickHintView, activate: true, strictMatching: true);
																																						widget49.Bind(viewModel36);
																																						return widget49;
																																					}
																																					TooltipBrickAbilityTargetView widget50 = WidgetFactory.GetWidget(config.BrickAbilityTargetView, activate: true, strictMatching: true);
																																					widget50.Bind(viewModel35);
																																					return widget50;
																																				}
																																				TooltipBrickSkillsView widget51 = WidgetFactory.GetWidget(config.BrickSkillsView, activate: true, strictMatching: true);
																																				widget51.Bind(viewModel34);
																																				return widget51;
																																			}
																																			TooltipBrickFeatureShortDescriptionView widget52 = WidgetFactory.GetWidget(config.BrickFeatureShortDescriptionView, activate: true, strictMatching: true);
																																			widget52.Bind(viewModel33);
																																			return widget52;
																																		}
																																		TooltipBrickRateView widget53 = WidgetFactory.GetWidget(config.BrickRateView, activate: true, strictMatching: true);
																																		widget53.Bind(viewModel32);
																																		return widget53;
																																	}
																																	TooltipBrickPrerequisiteView widget54 = WidgetFactory.GetWidget(config.BrickPrerequisiteView, activate: true, strictMatching: true);
																																	widget54.Bind(viewModel31);
																																	return widget54;
																																}
																																TooltipBrickNonStackView widget55 = WidgetFactory.GetWidget(config.BrickNonStackView, activate: true, strictMatching: true);
																																widget55.Bind(viewModel30);
																																return widget55;
																															}
																															TooltipBrickHistoryManagementView widget56 = WidgetFactory.GetWidget(config.BrickHistoryManagementView, activate: true, strictMatching: true);
																															widget56.Bind(viewModel29);
																															return widget56;
																														}
																														TooltipBrickButtonView widget57 = WidgetFactory.GetWidget(config.BrickButtonView, activate: true, strictMatching: true);
																														widget57.Bind(viewModel28);
																														return widget57;
																													}
																													TooltipBrickEncumbranceView widget58 = WidgetFactory.GetWidget(config.BrickEncumbranceView, activate: true, strictMatching: true);
																													widget58.Bind(viewModel27);
																													return widget58;
																												}
																												TooltipBrickAbilityScoresView widget59 = WidgetFactory.GetWidget(config.BrickAbilityScoresView, activate: true, strictMatching: true);
																												widget59.Bind(viewModel26);
																												return widget59;
																											}
																											TooltipBrickAbilityScoresBlockView widget60 = WidgetFactory.GetWidget(config.BrickAbilityScoresBlockView, activate: true, strictMatching: true);
																											widget60.Bind(viewModel25);
																											return widget60;
																										}
																										if (tooltipBrickFeatureVM.IsHeader)
																										{
																											TooltipBrickFeatureHeaderView widget61 = WidgetFactory.GetWidget(config.BrickFeatureHeaderView, activate: true, strictMatching: true);
																											widget61.Bind(tooltipBrickFeatureVM);
																											return widget61;
																										}
																										TooltipBrickFeatureView widget62 = WidgetFactory.GetWidget(config.BrickFeatureView, activate: true, strictMatching: true);
																										widget62.Bind(tooltipBrickFeatureVM);
																										return widget62;
																									}
																									TooltipBrickWeaponDOTInitialDamageView widget63 = WidgetFactory.GetWidget(config.BrickWeaponDOTInitialDamageView, activate: true, strictMatching: true);
																									widget63.Bind(viewModel24);
																									return widget63;
																								}
																								TooltipBrickBuffDOTView widget64 = WidgetFactory.GetWidget(config.BrickBuffDOTView, activate: true, strictMatching: true);
																								widget64.Bind(viewModel23);
																								return widget64;
																							}
																							TooltipBrickBuffView widget65 = WidgetFactory.GetWidget(config.BrickBuffView, activate: true, strictMatching: true);
																							widget65.Bind(viewModel22);
																							return widget65;
																						}
																						TooltipBrickEntityHeaderView widget66 = WidgetFactory.GetWidget(config.BrickEntityHeaderView, activate: true, strictMatching: true);
																						widget66.Bind(viewModel21);
																						return widget66;
																					}
																					TooltipBrickValueStatFormulaView widget67 = WidgetFactory.GetWidget(config.BrickValueStatFormulaView, activate: true, strictMatching: true);
																					widget67.Bind(viewModel20);
																					return widget67;
																				}
																				TooltipBrickTwoColumnsStatView widget68 = WidgetFactory.GetWidget(config.BrickTwoColumnsStatView, activate: true, strictMatching: true);
																				widget68.Bind(viewModel19);
																				return widget68;
																			}
																			TooltipBrickIconStatValueView widget69 = WidgetFactory.GetWidget(config.BrickIconStatValueView, activate: true, strictMatching: true);
																			widget69.Bind(viewModel18);
																			return widget69;
																		}
																		TooltipBrickIconValueStatView widget70 = WidgetFactory.GetWidget(config.BrickIconValueStatView, activate: true, strictMatching: true);
																		widget70.Bind(viewModel17);
																		return widget70;
																	}
																	TooltipBrickDoubleTextView widget71 = WidgetFactory.GetWidget(config.BrickDoubleTextView, activate: true, strictMatching: true);
																	widget71.Bind(viewModel16);
																	return widget71;
																}
																TooltipBrickTripleTextView widget72 = WidgetFactory.GetWidget(config.BrickTripleTextView, activate: true, strictMatching: true);
																widget72.Bind(viewModel15);
																return widget72;
															}
															TooltipBrickItemFooterView widget73 = WidgetFactory.GetWidget(config.BrickItemFooterView, activate: true, strictMatching: true);
															widget73.Bind(viewModel14);
															return widget73;
														}
														TooltipBrickFactionStatusView widget74 = WidgetFactory.GetWidget(config.FactionStatusView, activate: true, strictMatching: true);
														widget74.Bind(viewModel13);
														return widget74;
													}
													TooltipBrickIconAndNameView widget75 = WidgetFactory.GetWidget(config.BrickIconAndNameView, activate: true, strictMatching: true);
													widget75.Bind(viewModel12);
													return widget75;
												}
												TooltipBrickPFIconAndNameView widget76 = WidgetFactory.GetWidget(config.BrickPFIconAndNameView, activate: true, strictMatching: true);
												widget76.Bind(viewModel11);
												return widget76;
											}
											TooltipBrickColonyProjectProgressView widget77 = WidgetFactory.GetWidget(config.BrickColonyProjectProgressView, activate: true, strictMatching: true);
											widget77.Bind(viewModel10);
											return widget77;
										}
										TooltipBrickResourceIconAndNameView widget78 = WidgetFactory.GetWidget(config.BrickResourceIconAndNameView, activate: true, strictMatching: true);
										widget78.Bind(viewModel9);
										return widget78;
									}
									TooltipBrickItemIconAndNameView widget79 = WidgetFactory.GetWidget(config.BrickItemIconAndNameView, activate: true, strictMatching: true);
									widget79.Bind(viewModel8);
									return widget79;
								}
								TooltipBrickPortraitAndNameView widget80 = WidgetFactory.GetWidget(config.BrickPortraitAndNameView, activate: true, strictMatching: true);
								widget80.Bind(viewModel7);
								return widget80;
							}
							TooltipBrickPictureView widget81 = WidgetFactory.GetWidget(config.BrickPictureView, activate: true, strictMatching: true);
							widget81.Bind(viewModel6);
							return widget81;
						}
						TooltipBrickTitleView widget82 = WidgetFactory.GetWidget(config.BrickTitleView, activate: true, strictMatching: true);
						widget82.Bind(viewModel5);
						return widget82;
					}
					TooltipBrickSpaceView widget83 = WidgetFactory.GetWidget(config.BrickSpaceView, activate: true, strictMatching: true);
					widget83.Bind(viewModel4);
					return widget83;
				}
				TooltipBrickSeparatorView widget84 = WidgetFactory.GetWidget(config.BrickSeparatorView, activate: true, strictMatching: true);
				widget84.Bind(viewModel3);
				return widget84;
			}
			TooltipBrickTextView widget85 = WidgetFactory.GetWidget(config.BrickTextView, activate: true, strictMatching: true);
			widget85.Bind(viewModel2);
			return widget85;
		}
		TooltipBrickTimerView widget86 = WidgetFactory.GetWidget(config.BrickTimerView, activate: true, strictMatching: true);
		widget86.Bind(viewModel);
		return widget86;
	}

	public static void DestroyBrickView(MonoBehaviour view)
	{
		WidgetFactory.DisposeWidget(view);
	}

	public static void SetPivots(List<Vector2> pivots, List<Vector2> priorityPivots)
	{
		if (priorityPivots != null && priorityPivots.Count >= 0)
		{
			pivots.AddRange(priorityPivots);
		}
		if (pivots.Count <= 0)
		{
			pivots.AddRange(DefaultPivots);
		}
		float num = 10f;
		for (float num2 = 0f; num2 <= 1f; num2 += 1f)
		{
			for (float num3 = 0f; num3 <= num; num3 += 1f)
			{
				Vector2 item = new Vector2(num2, num3 / num);
				if (!pivots.Contains(item))
				{
					pivots.Add(new Vector2(num2, num3 / num));
				}
			}
		}
		for (float num4 = 0f; num4 <= 1f; num4 += 1f)
		{
			for (float num5 = 0f; num5 <= num; num5 += 1f)
			{
				Vector2 item2 = new Vector2(num5 / num, num4);
				if (!pivots.Contains(item2))
				{
					pivots.Add(new Vector2(num5 / num, num4));
				}
			}
		}
	}
}
