using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.Interaction;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapObjectVisual : MonoBehaviour
{
	private const float UnvisitedSeedScaleX = 0.7319f;

	private const float UnvisitedSeedScaleZ = 0.4537f;

	[Header("Renderers")]
	[Tooltip("Optional soft radial glow under the frame, so the frame reads against the busy map art. Shown together with the frame.")]
	[SerializeField]
	private SpriteRenderer m_Glow;

	[SerializeField]
	private SpriteRenderer m_Frame;

	[SerializeField]
	private SpriteRenderer m_Icon;

	[Header("Frame by rarity")]
	[SerializeField]
	private Sprite m_CommonFrame;

	[SerializeField]
	private Sprite m_ContentFrame;

	[SerializeField]
	private Sprite m_StoryFrame;

	[Header("Icon by content")]
	[SerializeField]
	private Sprite m_LootIcon;

	[SerializeField]
	private Sprite m_DialogueIcon;

	[SerializeField]
	private Sprite m_DangerousIcon;

	[Tooltip("Shown on a map object until it is scanned, unless it is Dangerous content above Safe.")]
	[SerializeField]
	private Sprite m_UnknownIcon;

	[Tooltip("A visited map object with nothing (left) in it: scanned and done, or Empty content once visited.")]
	[SerializeField]
	private Sprite m_EmptyIcon;

	[Header("Not visited")]
	[Tooltip("Optional. Glow under a map object the ship has not been to yet; goes out when the ship arrives.")]
	[SerializeField]
	private SpriteRenderer m_UnvisitedGlow;

	[Tooltip("Seconds the glow takes to go out on arrival.")]
	[SerializeField]
	[Min(0f)]
	private float m_UnvisitedFadeOut = 0.6f;

	[Tooltip("Scale the glow reaches by the end of going out, relative to its own — it spreads while it fades.")]
	[SerializeField]
	[Min(0f)]
	private float m_UnvisitedFadeOutScale = 1.25f;

	[Tooltip("Share of the glow kept while the map object is highlighted (mouse hover or gamepad focus), so the highlight reads over it.")]
	[SerializeField]
	[Range(0f, 1f)]
	private float m_UnvisitedHighlightedShare;

	[Tooltip("Seconds the glow takes to dim under the highlight and to come back.")]
	[SerializeField]
	[Min(0f)]
	private float m_UnvisitedDimTime = 0.15f;

	[Tooltip("Optional. Grows the look out of its centre when the map object appears on the map during play.")]
	[SerializeField]
	private ProcessionalMapRevealAnimation m_RevealAnimation;

	private ProcessionalMapObject _owner;

	private readonly ProcessionalMapRevealTrigger _revealTrigger = new ProcessionalMapRevealTrigger();

	private bool? _unvisitedShown;

	private float _unvisitedLevel;

	private float _unvisitedDim = 1f;

	private bool _isHighlighted;

	private float _unvisitedBaseAlpha;

	private float _unvisitedSeed;

	private Vector3 _unvisitedBaseScale;

	public float SecondsUntilAppear
	{
		get
		{
			if (!(m_RevealAnimation != null))
			{
				return 0f;
			}
			return m_RevealAnimation.SecondsUntilGrowth;
		}
	}

	public void Initialize(ProcessionalMapObject owner)
	{
		_owner = owner;
		base.name = owner.name + "_Visual";
		if (m_UnvisitedGlow != null)
		{
			_unvisitedBaseAlpha = m_UnvisitedGlow.color.a;
			_unvisitedBaseScale = m_UnvisitedGlow.transform.localScale;
			Vector3 position = owner.Position;
			_unvisitedSeed = Mathf.Repeat(position.x * 0.7319f + position.z * 0.4537f, 1f);
			m_UnvisitedGlow.enabled = false;
		}
	}

	public void SetHighlighted(bool highlighted)
	{
		_isHighlighted = highlighted;
	}

	private void Update()
	{
		if (m_UnvisitedGlow == null || !m_UnvisitedGlow.enabled)
		{
			return;
		}
		float num = (_isHighlighted ? m_UnvisitedHighlightedShare : 1f);
		bool flag = _unvisitedShown == false;
		if (flag || !Mathf.Approximately(_unvisitedDim, num))
		{
			_unvisitedDim = ((m_UnvisitedDimTime > 0f) ? Mathf.MoveTowards(_unvisitedDim, num, Time.unscaledDeltaTime / m_UnvisitedDimTime) : num);
			if (flag)
			{
				_unvisitedLevel = ((m_UnvisitedFadeOut > 0f) ? Mathf.MoveTowards(_unvisitedLevel, 0f, Time.unscaledDeltaTime / m_UnvisitedFadeOut) : 0f);
			}
			ApplyUnvisitedGlow();
		}
	}

	public void Refresh()
	{
		ProcessionalMapObjectEntity processionalMapObjectEntity = _owner.Or(null)?.Data;
		BlueprintProcessionalMapObject blueprintProcessionalMapObject = processionalMapObjectEntity?.Blueprint;
		bool flag = processionalMapObjectEntity?.IsVisibleOnMap ?? false;
		_revealTrigger.Update(processionalMapObjectEntity != null, flag, m_RevealAnimation);
		Sprite sprite = ((blueprintProcessionalMapObject != null) ? GetFrame(blueprintProcessionalMapObject.Rarity) : null);
		Apply(m_Frame, flag, sprite);
		if (m_Glow != null)
		{
			m_Glow.enabled = flag && sprite != null;
		}
		Apply(m_Icon, flag, (processionalMapObjectEntity != null && blueprintProcessionalMapObject != null) ? GetIcon(processionalMapObjectEntity, blueprintProcessionalMapObject.Content) : null);
		RefreshUnvisitedGlow(processionalMapObjectEntity, flag);
	}

	private void RefreshUnvisitedGlow(ProcessionalMapObjectEntity entity, bool visible)
	{
		if (!(m_UnvisitedGlow == null))
		{
			bool flag = visible && !entity.IsVisited;
			if (flag)
			{
				_unvisitedLevel = 1f;
			}
			else if (!visible || !_unvisitedShown.HasValue)
			{
				_unvisitedLevel = 0f;
			}
			_unvisitedShown = flag;
			ApplyUnvisitedGlow();
		}
	}

	private void ApplyUnvisitedGlow()
	{
		bool flag = _unvisitedLevel > 0f;
		m_UnvisitedGlow.enabled = flag;
		if (flag)
		{
			float a = _unvisitedBaseAlpha * _unvisitedLevel * _unvisitedDim;
			m_UnvisitedGlow.color = new Color(_unvisitedSeed, 1f, 1f, a);
			float num = Mathf.Lerp(m_UnvisitedFadeOutScale, 1f, _unvisitedLevel);
			m_UnvisitedGlow.transform.localScale = _unvisitedBaseScale * num;
		}
	}

	private static void Apply(SpriteRenderer target, bool visible, Sprite sprite)
	{
		if (!(target == null))
		{
			target.sprite = sprite;
			target.enabled = visible && sprite != null;
		}
	}

	private Sprite GetFrame(ProcessionalMapObjectRarity rarity)
	{
		return rarity switch
		{
			ProcessionalMapObjectRarity.Content => m_ContentFrame, 
			ProcessionalMapObjectRarity.Story => m_StoryFrame, 
			_ => m_CommonFrame, 
		};
	}

	private Sprite GetIcon(ProcessionalMapObjectEntity entity, ProcessionalMapObjectContent content)
	{
		bool flag = entity.DangerLevel > ProcessionalMapDangerLevel.Safe;
		if (content == ProcessionalMapObjectContent.Dangerous && flag)
		{
			return m_DangerousIcon;
		}
		if (!entity.IsVisited)
		{
			return m_UnknownIcon;
		}
		if (entity.PointOfInterests.Count == 0)
		{
			if (!flag)
			{
				return m_EmptyIcon;
			}
			return m_DangerousIcon;
		}
		if (!entity.IsScanned)
		{
			return m_UnknownIcon;
		}
		if (HasLootLeft(entity))
		{
			return m_LootIcon;
		}
		Sprite sprite = content switch
		{
			ProcessionalMapObjectContent.Loot => HasWorkLeft(entity) ? m_LootIcon : null, 
			ProcessionalMapObjectContent.Dialogue => HasWorkLeft(entity) ? m_DialogueIcon : null, 
			_ => null, 
		};
		if (!(sprite != null))
		{
			return m_EmptyIcon;
		}
		return sprite;
	}

	private static bool HasLootLeft(ProcessionalMapObjectEntity entity)
	{
		foreach (BasePointOfInterest pointOfInterest in entity.PointOfInterests)
		{
			if ((pointOfInterest is PointOfInterestLoot || pointOfInterest is PointOfInterestCargo || pointOfInterest is PointOfInterestStatCheckLoot || pointOfInterest is PointOfInterestResources || pointOfInterest is PointOfInterestActions) && pointOfInterest.Status != BasePointOfInterest.ExplorationStatus.Explored && pointOfInterest.IsVisible())
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasWorkLeft(ProcessionalMapObjectEntity entity)
	{
		foreach (BasePointOfInterest pointOfInterest in entity.PointOfInterests)
		{
			if (pointOfInterest.Status != BasePointOfInterest.ExplorationStatus.Explored && pointOfInterest.IsVisible())
			{
				return true;
			}
		}
		return false;
	}
}
