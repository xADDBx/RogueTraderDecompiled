using Kingmaker.AreaLogic.Etudes;
using Kingmaker.Blueprints;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.AreaLogic.Cutscenes.Commands.Timeline;

[RequireComponent(typeof(Image))]
public class EtudeImageSwitch : MonoBehaviour
{
	[SerializeField]
	private BlueprintEtudeReference _etude;

	[SerializeField]
	private Sprite _spriteWhileEtudePlaying;

	private Image _image;

	private Sprite _defaultSprite;

	private void Awake()
	{
		_image = GetComponent<Image>();
		_defaultSprite = _image.sprite;
	}

	private void OnEnable()
	{
		_image.sprite = (((bool)_spriteWhileEtudePlaying && IsEtudePlaying()) ? _spriteWhileEtudePlaying : _defaultSprite);
	}

	private bool IsEtudePlaying()
	{
		BlueprintEtude blueprintEtude = _etude?.Get();
		EtudesSystem etudesSystem = ((!Game.HasInstance) ? null : Game.Instance.Player?.EtudesSystem);
		if (blueprintEtude != null && etudesSystem != null)
		{
			return etudesSystem.Etudes.Get(blueprintEtude)?.IsPlaying ?? false;
		}
		return false;
	}
}
