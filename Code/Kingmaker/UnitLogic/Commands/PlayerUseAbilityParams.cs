using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Code.Visual.Animation;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Persistence.JsonUtility;
using Kingmaker.Pathfinding;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.UnitLogic.Commands;

[MemoryPackable(GenerateType.Object)]
public sealed class PlayerUseAbilityParams : UnitUseAbilityParams, IMemoryPackable<PlayerUseAbilityParams>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class PlayerUseAbilityParamsFormatter : MemoryPackFormatter<PlayerUseAbilityParams>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref PlayerUseAbilityParams value)
		{
			PlayerUseAbilityParams.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref PlayerUseAbilityParams value)
		{
			PlayerUseAbilityParams.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private string m_AbilityId;

	[JsonProperty]
	[MemoryPackInclude]
	private string m_VariantId;

	[JsonProperty]
	[MemoryPackInclude]
	private UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates m_FlipPattern;

	protected override bool DefaultIsOneFrameCommand
	{
		get
		{
			bool flag = base.Ability?.AbilityGroups != null && base.Ability.AbilityGroups.Any((BlueprintAbilityGroup g) => g?.IsWeaponAttackGroup ?? false);
			if (Game.Instance.Player.UISettings.FastPartyCast && Game.Instance.Player.IsInCombat)
			{
				return !flag;
			}
			return false;
		}
	}

	[MemoryPackConstructor]
	private PlayerUseAbilityParams()
	{
	}

	[JsonConstructor]
	public PlayerUseAbilityParams(JsonConstructorMark _)
		: base(_)
	{
	}

	public PlayerUseAbilityParams([NotNull] AbilityData ability, [NotNull] TargetWrapper target)
		: base(target)
	{
		if (ability.ConvertedFrom != null)
		{
			m_AbilityId = ability.ConvertedFrom.UniqueId;
			m_VariantId = ability.UniqueId;
		}
		else
		{
			m_AbilityId = ability.UniqueId;
			m_VariantId = null;
		}
		m_FlipPattern = UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates.FlipNone;
		if (ability.Blueprint.HasLogic<IsFlipZoneAbility>() && ability.Caster != null)
		{
			UnitPartStrategistKeystoneRearAbilityFlipPattern optional = ability.Caster.GetOptional<UnitPartStrategistKeystoneRearAbilityFlipPattern>();
			if (optional != null)
			{
				m_FlipPattern = optional.FlipPattern;
			}
		}
		base.DisableCameraReturn = ability.Blueprint.GetComponent<AbilityMultiTarget>() != null;
	}

	public void Prepare()
	{
		AbilityData abilityData = LinksHelper.GetPartyAbility(m_AbilityId);
		if (abilityData == null)
		{
			throw new Exception("Can't find ability by id " + m_AbilityId);
		}
		if (m_VariantId != null)
		{
			abilityData = abilityData.GetConversions().FirstOrDefault((AbilityData a) => a.UniqueId.Equals(m_VariantId, StringComparison.Ordinal));
			if (abilityData == null)
			{
				throw new Exception("Can't find ability variants by AbilityId=" + m_AbilityId + " VariantId=" + m_VariantId);
			}
		}
		if (m_FlipPattern != 0 && abilityData.Caster != null)
		{
			UnitPartStrategistKeystoneRearAbilityFlipPattern optional = abilityData.Caster.GetOptional<UnitPartStrategistKeystoneRearAbilityFlipPattern>();
			if (optional != null)
			{
				optional.FlipPattern = m_FlipPattern;
			}
		}
		base.Ability = abilityData;
	}

	protected override AbstractUnitCommand CreateCommandInternal()
	{
		return new PlayerUseAbility(this);
	}

	static PlayerUseAbilityParams()
	{
		RegisterFormatter();
	}

	[Preserve]
	public new static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<PlayerUseAbilityParams>())
		{
			MemoryPackFormatterProvider.Register(new PlayerUseAbilityParamsFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<PlayerUseAbilityParams[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<PlayerUseAbilityParams>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<CommandType>())
		{
			MemoryPackFormatterProvider.Register(new UnmanagedFormatter<CommandType>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<float?>())
		{
			MemoryPackFormatterProvider.Register(new NullableFormatter<float>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<bool?>())
		{
			MemoryPackFormatterProvider.Register(new NullableFormatter<bool>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<int?>())
		{
			MemoryPackFormatterProvider.Register(new NullableFormatter<int>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<WalkSpeedType?>())
		{
			MemoryPackFormatterProvider.Register(new NullableFormatter<WalkSpeedType>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<WalkSpeedType>())
		{
			MemoryPackFormatterProvider.Register(new UnmanagedFormatter<WalkSpeedType>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<AttackHitPolicyType>())
		{
			MemoryPackFormatterProvider.Register(new UnmanagedFormatter<AttackHitPolicyType>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<DamagePolicyType>())
		{
			MemoryPackFormatterProvider.Register(new UnmanagedFormatter<DamagePolicyType>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<List<TargetWrapper>>())
		{
			MemoryPackFormatterProvider.Register(new ListFormatter<TargetWrapper>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates>())
		{
			MemoryPackFormatterProvider.Register(new UnmanagedFormatter<UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref PlayerUseAbilityParams? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteUnmanagedWithObjectHeader(26, in value.Type);
		writer.WritePackable(in value.OwnerRef);
		TargetWrapper value2 = value.Target;
		writer.WritePackable(in value2);
		bool value3 = value.FromCutscene;
		bool value4 = value.InterruptAsSoonAsPossible;
		float? value5 = value.OverrideSpeed;
		bool value6 = value.DoNotInterruptAfterFight;
		writer.DangerousWriteUnmanaged(in value3, in value4, in value5, in value6, in value.m_FreeAction, in value.m_NeedLoS, in value.m_ApproachRadius);
		writer.WritePackable(in value.m_ForcedPath);
		ref WalkSpeedType? movementType = ref value.m_MovementType;
		ref bool? isOneFrameCommand = ref value.m_IsOneFrameCommand;
		ref bool? slowMotionRequired = ref value.m_SlowMotionRequired;
		ref bool? ignoreCooldown = ref value.m_IgnoreCooldown;
		ref bool? ignoreAmmo = ref value.m_IgnoreAmmo;
		value3 = value.DisableLog;
		value4 = value.ForcedCast;
		AttackHitPolicyType value7 = value.HitPolicy;
		DamagePolicyType value8 = value.DamagePolicy;
		value6 = value.KillTarget;
		writer.DangerousWriteUnmanaged(in movementType, in isOneFrameCommand, in slowMotionRequired, in ignoreCooldown, in ignoreAmmo, in value3, in value4, in value7, in value8, in value6);
		List<TargetWrapper> source = value.AllTargets;
		ListFormatter.SerializePackable(ref writer, ref Unsafe.AsRef(in source));
		value3 = value.DoNotClearMovementPoints;
		writer.WriteUnmanaged(in value3);
		writer.WriteString(value.m_AbilityId);
		writer.WriteString(value.m_VariantId);
		writer.WriteUnmanaged(in value.m_FlipPattern);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref PlayerUseAbilityParams? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		CommandType value2;
		EntityRef<BaseUnitEntity> value3;
		TargetWrapper value4;
		bool value5;
		bool value6;
		float? value7;
		bool value8;
		bool? value9;
		bool? value10;
		int? value11;
		ForcedPath value12;
		WalkSpeedType? value13;
		bool? value14;
		bool? value15;
		bool? value16;
		bool? value17;
		bool value18;
		bool value19;
		AttackHitPolicyType value20;
		DamagePolicyType value21;
		bool value22;
		List<TargetWrapper> value23;
		bool value24;
		UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates value25;
		string abilityId;
		string variantId;
		if (memberCount == 26)
		{
			if (value != null)
			{
				value2 = value.Type;
				value3 = value.OwnerRef;
				value4 = value.Target;
				value5 = value.FromCutscene;
				value6 = value.InterruptAsSoonAsPossible;
				value7 = value.OverrideSpeed;
				value8 = value.DoNotInterruptAfterFight;
				value9 = value.m_FreeAction;
				value10 = value.m_NeedLoS;
				value11 = value.m_ApproachRadius;
				value12 = value.m_ForcedPath;
				value13 = value.m_MovementType;
				value14 = value.m_IsOneFrameCommand;
				value15 = value.m_SlowMotionRequired;
				value16 = value.m_IgnoreCooldown;
				value17 = value.m_IgnoreAmmo;
				value18 = value.DisableLog;
				value19 = value.ForcedCast;
				value20 = value.HitPolicy;
				value21 = value.DamagePolicy;
				value22 = value.KillTarget;
				value23 = value.AllTargets;
				value24 = value.DoNotClearMovementPoints;
				abilityId = value.m_AbilityId;
				variantId = value.m_VariantId;
				value25 = value.m_FlipPattern;
				reader.ReadUnmanaged<CommandType>(out value2);
				reader.ReadPackable(ref value3);
				reader.ReadPackable(ref value4);
				reader.ReadUnmanaged<bool>(out value5);
				reader.ReadUnmanaged<bool>(out value6);
				reader.DangerousReadUnmanaged<float?>(out value7);
				reader.ReadUnmanaged<bool>(out value8);
				reader.DangerousReadUnmanaged<bool?>(out value9);
				reader.DangerousReadUnmanaged<bool?>(out value10);
				reader.DangerousReadUnmanaged<int?>(out value11);
				reader.ReadPackable(ref value12);
				reader.DangerousReadUnmanaged<WalkSpeedType?>(out value13);
				reader.DangerousReadUnmanaged<bool?>(out value14);
				reader.DangerousReadUnmanaged<bool?>(out value15);
				reader.DangerousReadUnmanaged<bool?>(out value16);
				reader.DangerousReadUnmanaged<bool?>(out value17);
				reader.ReadUnmanaged<bool>(out value18);
				reader.ReadUnmanaged<bool>(out value19);
				reader.ReadUnmanaged<AttackHitPolicyType>(out value20);
				reader.ReadUnmanaged<DamagePolicyType>(out value21);
				reader.ReadUnmanaged<bool>(out value22);
				ListFormatter.DeserializePackable(ref reader, ref value23);
				reader.ReadUnmanaged<bool>(out value24);
				abilityId = reader.ReadString();
				variantId = reader.ReadString();
				reader.ReadUnmanaged<UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates>(out value25);
				goto IL_055f;
			}
			reader.ReadUnmanaged<CommandType>(out value2);
			value3 = reader.ReadPackable<EntityRef<BaseUnitEntity>>();
			value4 = reader.ReadPackable<TargetWrapper>();
			reader.DangerousReadUnmanaged<bool, bool, float?, bool, bool?, bool?, int?>(out value5, out value6, out value7, out value8, out value9, out value10, out value11);
			value12 = reader.ReadPackable<ForcedPath>();
			reader.DangerousReadUnmanaged<WalkSpeedType?, bool?, bool?, bool?, bool?, bool, bool, AttackHitPolicyType, DamagePolicyType, bool>(out value13, out value14, out value15, out value16, out value17, out value18, out value19, out value20, out value21, out value22);
			value23 = ListFormatter.DeserializePackable<TargetWrapper>(ref reader);
			reader.ReadUnmanaged<bool>(out value24);
			abilityId = reader.ReadString();
			variantId = reader.ReadString();
			reader.ReadUnmanaged<UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates>(out value25);
		}
		else
		{
			if (memberCount > 26)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(PlayerUseAbilityParams), 26, memberCount);
				return;
			}
			if (value == null)
			{
				value2 = CommandType.None;
				value3 = default(EntityRef<BaseUnitEntity>);
				value4 = null;
				value5 = false;
				value6 = false;
				value7 = null;
				value8 = false;
				value9 = null;
				value10 = null;
				value11 = null;
				value12 = null;
				value13 = null;
				value14 = null;
				value15 = null;
				value16 = null;
				value17 = null;
				value18 = false;
				value19 = false;
				value20 = AttackHitPolicyType.Default;
				value21 = DamagePolicyType.Default;
				value22 = false;
				value23 = null;
				value24 = false;
				abilityId = null;
				variantId = null;
				value25 = UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates.FlipNone;
			}
			else
			{
				value2 = value.Type;
				value3 = value.OwnerRef;
				value4 = value.Target;
				value5 = value.FromCutscene;
				value6 = value.InterruptAsSoonAsPossible;
				value7 = value.OverrideSpeed;
				value8 = value.DoNotInterruptAfterFight;
				value9 = value.m_FreeAction;
				value10 = value.m_NeedLoS;
				value11 = value.m_ApproachRadius;
				value12 = value.m_ForcedPath;
				value13 = value.m_MovementType;
				value14 = value.m_IsOneFrameCommand;
				value15 = value.m_SlowMotionRequired;
				value16 = value.m_IgnoreCooldown;
				value17 = value.m_IgnoreAmmo;
				value18 = value.DisableLog;
				value19 = value.ForcedCast;
				value20 = value.HitPolicy;
				value21 = value.DamagePolicy;
				value22 = value.KillTarget;
				value23 = value.AllTargets;
				value24 = value.DoNotClearMovementPoints;
				abilityId = value.m_AbilityId;
				variantId = value.m_VariantId;
				value25 = value.m_FlipPattern;
			}
			if (memberCount != 0)
			{
				reader.ReadUnmanaged<CommandType>(out value2);
				if (memberCount != 1)
				{
					reader.ReadPackable(ref value3);
					if (memberCount != 2)
					{
						reader.ReadPackable(ref value4);
						if (memberCount != 3)
						{
							reader.ReadUnmanaged<bool>(out value5);
							if (memberCount != 4)
							{
								reader.ReadUnmanaged<bool>(out value6);
								if (memberCount != 5)
								{
									reader.DangerousReadUnmanaged<float?>(out value7);
									if (memberCount != 6)
									{
										reader.ReadUnmanaged<bool>(out value8);
										if (memberCount != 7)
										{
											reader.DangerousReadUnmanaged<bool?>(out value9);
											if (memberCount != 8)
											{
												reader.DangerousReadUnmanaged<bool?>(out value10);
												if (memberCount != 9)
												{
													reader.DangerousReadUnmanaged<int?>(out value11);
													if (memberCount != 10)
													{
														reader.ReadPackable(ref value12);
														if (memberCount != 11)
														{
															reader.DangerousReadUnmanaged<WalkSpeedType?>(out value13);
															if (memberCount != 12)
															{
																reader.DangerousReadUnmanaged<bool?>(out value14);
																if (memberCount != 13)
																{
																	reader.DangerousReadUnmanaged<bool?>(out value15);
																	if (memberCount != 14)
																	{
																		reader.DangerousReadUnmanaged<bool?>(out value16);
																		if (memberCount != 15)
																		{
																			reader.DangerousReadUnmanaged<bool?>(out value17);
																			if (memberCount != 16)
																			{
																				reader.ReadUnmanaged<bool>(out value18);
																				if (memberCount != 17)
																				{
																					reader.ReadUnmanaged<bool>(out value19);
																					if (memberCount != 18)
																					{
																						reader.ReadUnmanaged<AttackHitPolicyType>(out value20);
																						if (memberCount != 19)
																						{
																							reader.ReadUnmanaged<DamagePolicyType>(out value21);
																							if (memberCount != 20)
																							{
																								reader.ReadUnmanaged<bool>(out value22);
																								if (memberCount != 21)
																								{
																									ListFormatter.DeserializePackable(ref reader, ref value23);
																									if (memberCount != 22)
																									{
																										reader.ReadUnmanaged<bool>(out value24);
																										if (memberCount != 23)
																										{
																											abilityId = reader.ReadString();
																											if (memberCount != 24)
																											{
																												variantId = reader.ReadString();
																												if (memberCount != 25)
																												{
																													reader.ReadUnmanaged<UnitPartStrategistKeystoneRearAbilityFlipPattern.FlipStates>(out value25);
																													_ = 26;
																												}
																											}
																										}
																									}
																								}
																							}
																						}
																					}
																				}
																			}
																		}
																	}
																}
															}
														}
													}
												}
											}
										}
									}
								}
							}
						}
					}
				}
			}
			if (value != null)
			{
				goto IL_055f;
			}
		}
		value = new PlayerUseAbilityParams
		{
			Type = value2,
			OwnerRef = value3,
			Target = value4,
			FromCutscene = value5,
			InterruptAsSoonAsPossible = value6,
			OverrideSpeed = value7,
			DoNotInterruptAfterFight = value8,
			m_FreeAction = value9,
			m_NeedLoS = value10,
			m_ApproachRadius = value11,
			m_ForcedPath = value12,
			m_MovementType = value13,
			m_IsOneFrameCommand = value14,
			m_SlowMotionRequired = value15,
			m_IgnoreCooldown = value16,
			m_IgnoreAmmo = value17,
			DisableLog = value18,
			ForcedCast = value19,
			HitPolicy = value20,
			DamagePolicy = value21,
			KillTarget = value22,
			AllTargets = value23,
			DoNotClearMovementPoints = value24,
			m_AbilityId = abilityId,
			m_VariantId = variantId,
			m_FlipPattern = value25
		};
		return;
		IL_055f:
		value.Type = value2;
		value.OwnerRef = value3;
		value.Target = value4;
		value.FromCutscene = value5;
		value.InterruptAsSoonAsPossible = value6;
		value.OverrideSpeed = value7;
		value.DoNotInterruptAfterFight = value8;
		value.m_FreeAction = value9;
		value.m_NeedLoS = value10;
		value.m_ApproachRadius = value11;
		value.m_ForcedPath = value12;
		value.m_MovementType = value13;
		value.m_IsOneFrameCommand = value14;
		value.m_SlowMotionRequired = value15;
		value.m_IgnoreCooldown = value16;
		value.m_IgnoreAmmo = value17;
		value.DisableLog = value18;
		value.ForcedCast = value19;
		value.HitPolicy = value20;
		value.DamagePolicy = value21;
		value.KillTarget = value22;
		value.AllTargets = value23;
		value.DoNotClearMovementPoints = value24;
		value.m_AbilityId = abilityId;
		value.m_VariantId = variantId;
		value.m_FlipPattern = value25;
	}
}
