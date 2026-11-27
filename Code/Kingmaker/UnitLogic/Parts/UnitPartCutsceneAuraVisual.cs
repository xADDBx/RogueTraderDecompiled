using JetBrains.Annotations;
using Kingmaker.StateHasher.Hashers;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.View;
using Kingmaker.Visual.CutsceneAura;
using Newtonsoft.Json;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartCutsceneAuraVisual : BaseUnitPart, IHashable
{
	private CutsceneAuraVisualController _controller;

	[JsonProperty]
	[CanBeNull]
	public BlueprintCutsceneAuraVisual Config { get; private set; }

	[JsonProperty]
	public int Level { get; private set; }

	[JsonProperty]
	public float Duration { get; private set; }

	[JsonProperty]
	public int TransitionId { get; private set; }

	public void SetLevel([CanBeNull] BlueprintCutsceneAuraVisual config, int level, float duration)
	{
		EnsureController();
		Config = config;
		Level = ((config != null) ? Mathf.Clamp(level, 0, 4) : 0);
		Duration = ((!(duration < 0f)) ? duration : (config?.DefaultDuration ?? 0f));
		TransitionId++;
	}

	protected override void OnViewDidAttach()
	{
		EnsureController();
	}

	protected override void OnViewWillDetach()
	{
		DestroyController();
	}

	protected override void OnDetach()
	{
		DestroyController();
	}

	private void EnsureController()
	{
		if (!(_controller != null))
		{
			UnitEntityView view = base.Owner.View;
			if (!(view == null))
			{
				_controller = view.gameObject.AddComponent<CutsceneAuraVisualController>();
				_controller.hideFlags |= HideFlags.DontSave;
				_controller.Setup(this);
			}
		}
	}

	private void DestroyController()
	{
		if (_controller != null)
		{
			_controller.Teardown();
			Object.Destroy(_controller);
		}
		_controller = null;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		Hash128 val2 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(Config);
		result.Append(ref val2);
		int val3 = Level;
		result.Append(ref val3);
		float val4 = Duration;
		result.Append(ref val4);
		int val5 = TransitionId;
		result.Append(ref val5);
		return result;
	}
}
