using System.Collections.Generic;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Sound.Base;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility.UnityExtensions;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Controllers;

public class DopplerSoundController : IControllerTick, IController, IProjectileLaunchedHandler, ISubscriber, IProjectileHitHandler
{
	private Dictionary<Projectile, uint> m_Projectiles = new Dictionary<Projectile, uint>();

	public void HandleProjectileLaunched(Projectile projectile)
	{
		if (!m_Projectiles.ContainsKey(projectile))
		{
			string text = projectile.Ability?.SoundFXSettings?.DopplerStart;
			if (!text.IsNullOrEmpty())
			{
				uint value = SoundEventsManager.PostEvent(text, projectile.View);
				m_Projectiles.Add(projectile, value);
			}
		}
	}

	public TickType GetTickType()
	{
		return TickType.Simulation;
	}

	public void Tick()
	{
		List<Projectile> list = TempList.Get<Projectile>();
		foreach (KeyValuePair<Projectile, uint> projectile2 in m_Projectiles)
		{
			if (projectile2.Key == null || projectile2.Key.View == null || !projectile2.Key.View.activeSelf)
			{
				list.Add(projectile2.Key);
			}
		}
		foreach (Projectile item in list)
		{
			m_Projectiles.Remove(item);
		}
		list.Clear();
		foreach (KeyValuePair<Projectile, uint> projectile3 in m_Projectiles)
		{
			projectile3.Deconstruct(out var key, out var value);
			Projectile projectile = key;
			uint in_playingID = value;
			float in_value = Mathf.Clamp(projectile.PassedDistance / 30f, 0f, 1f);
			BlueprintAbilitySoundFXSettings blueprintAbilitySoundFXSettings = projectile.Ability?.SoundFXSettings;
			if (blueprintAbilitySoundFXSettings != null && blueprintAbilitySoundFXSettings.DopplerRTPC != "" && AkSoundEngine.SetRTPCValueByPlayingID(blueprintAbilitySoundFXSettings.DopplerRTPC, in_value, in_playingID) == AKRESULT.AK_PlayingIDNotFound)
			{
				list.Add(projectile);
			}
		}
		foreach (Projectile item2 in list)
		{
			m_Projectiles.Remove(item2);
		}
		list.Clear();
	}

	public void HandleProjectileHit(Projectile projectile)
	{
		BlueprintAbilitySoundFXSettings blueprintAbilitySoundFXSettings = projectile.Ability?.SoundFXSettings;
		if (projectile.Ability?.FXSettings == null || (m_Projectiles.ContainsKey(projectile) && blueprintAbilitySoundFXSettings != null && blueprintAbilitySoundFXSettings.DopplerStart != null))
		{
			if (blueprintAbilitySoundFXSettings != null)
			{
				SoundEventsManager.PostEvent(blueprintAbilitySoundFXSettings.DopplerFinish, projectile.View);
			}
			m_Projectiles.Remove(projectile);
		}
	}
}
