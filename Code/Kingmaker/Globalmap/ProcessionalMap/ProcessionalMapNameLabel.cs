using System.Collections.Generic;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.TMPExtention.CurvedTextMeshPro;
using Owlcat.Runtime.Core.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapNameLabel : MonoBehaviour, ILocalizationHandler, ISubscriber
{
	[SerializeField]
	private TextMeshPro m_Text;

	[SerializeField]
	private SpriteRenderer m_Backing;

	[Tooltip("Show the backing ribbon only under the names of Story map objects (WH-511786).")]
	[SerializeField]
	private bool m_BackingOnlyForStory = true;

	[Tooltip("Optional marker in the middle of the backing ribbon. The curved text is moved so that the middle of its lines lands on it, whatever the number of lines and the font.")]
	[SerializeField]
	private Transform m_TextCenter;

	[Tooltip("Optional. Grows the label out of the map object's centre when the label appears during play.")]
	[SerializeField]
	private ProcessionalMapRevealAnimation m_RevealAnimation;

	private ProcessionalMapObject _owner;

	private TextProOnACurve _curve;

	private readonly ProcessionalMapRevealTrigger _revealTrigger = new ProcessionalMapRevealTrigger();

	public void Initialize(ProcessionalMapObject owner)
	{
		_owner = owner;
		base.name = owner.name + "_Name";
		_curve = m_Text.Or(null)?.GetComponent<TextProOnACurve>();
		EventBus.Subscribe(this);
	}

	public void SetText(string text)
	{
		if (m_Text != null)
		{
			m_Text.text = text;
		}
		AlignTextToCenter();
		ForceUpdate();
	}

	public void SetVisibility(bool visible)
	{
		_revealTrigger.Update(_owner.Or(null)?.Data != null, visible, m_RevealAnimation);
		if (m_Text != null)
		{
			m_Text.renderer.enabled = visible;
		}
		if (m_Backing != null)
		{
			SpriteRenderer backing = m_Backing;
			int num;
			if (visible)
			{
				if (m_BackingOnlyForStory)
				{
					ProcessionalMapObject processionalMapObject = _owner.Or(null);
					num = (((object)processionalMapObject != null && processionalMapObject.Blueprint?.Rarity == ProcessionalMapObjectRarity.Story) ? 1 : 0);
				}
				else
				{
					num = 1;
				}
			}
			else
			{
				num = 0;
			}
			backing.enabled = (byte)num != 0;
		}
		ForceUpdate();
	}

	private void ForceUpdate()
	{
		_curve.Or(null)?.ForceUpdate();
	}

	private void AlignTextToCenter()
	{
		if (!(m_TextCenter == null) && !(m_Text == null) && !(_curve == null) && !string.IsNullOrEmpty(m_Text.text))
		{
			m_Text.ForceMeshUpdate();
			TMP_TextInfo textInfo = m_Text.textInfo;
			if (textInfo.characterCount != 0 && textInfo.lineCount != 0 && TryGetCurvedLineMiddle(textInfo, 0, out var point) && TryGetCurvedLineMiddle(textInfo, textInfo.lineCount - 1, out var point2))
			{
				Vector3 vector = m_Text.transform.TransformPoint((point + point2) * 0.5f);
				m_Text.transform.position += Vector3.ProjectOnPlane(m_TextCenter.position - vector, base.transform.up);
			}
		}
	}

	private bool TryGetCurvedLineMiddle(TMP_TextInfo info, int lineIndex, out Vector3 point)
	{
		TMP_LineInfo tMP_LineInfo = info.lineInfo[lineIndex];
		List<float> value;
		using (CollectionPool<List<float>, float>.Get(out value))
		{
			int num = -1;
			for (int i = tMP_LineInfo.firstCharacterIndex; i <= tMP_LineInfo.lastCharacterIndex; i++)
			{
				TMP_CharacterInfo tMP_CharacterInfo = info.characterInfo[i];
				if (tMP_CharacterInfo.isVisible)
				{
					if (num < 0)
					{
						num = i;
					}
					value.Add((tMP_CharacterInfo.topLeft.y + tMP_CharacterInfo.bottomLeft.y) * 0.5f);
				}
			}
			if (num < 0)
			{
				point = default(Vector3);
				return false;
			}
			value.Sort();
			float y = value[value.Count / 2];
			float x = (tMP_LineInfo.lineExtents.min.x + tMP_LineInfo.lineExtents.max.x) * 0.5f;
			point = _curve.CurvePoint(new Vector2(x, y), num);
			return true;
		}
	}

	public void HandleLanguageChanged()
	{
		_owner.Or(null)?.RefreshNameLabel();
	}

	private void OnDestroy()
	{
		EventBus.Unsubscribe(this);
	}
}
