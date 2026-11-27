using System.Collections.Generic;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI.Sound;
using Owlcat.Runtime.Visual.FogOfWar;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapRegionRevealAnimator : MonoBehaviour
{
	private struct Entry
	{
		public ProcessionalMapRevealRegion Region;

		public bool WasActive;

		public bool Staging;
	}

	private const float MinDuration = 0.01f;

	private const string FogMaskProperty = "_FogOfWarMask";

	private const float DefaultAppearAfterStage = 0.4f;

	private static readonly int _StageId = Shader.PropertyToID("_PGM_Stage");

	private static readonly int _PrevMaskId = Shader.PropertyToID("_PGM_PrevMask");

	private static readonly int _ArrivalPosId = Shader.PropertyToID("_PGM_ArrivalPos");

	private static readonly int _WaveEnabledId = Shader.PropertyToID("_PGM_WaveEnabled");

	[Tooltip("Regions that open within this many seconds of the map starting are snapped open instead of drawn. That is entering the zone or a loaded save restoring what was already explored, not the ship arriving.")]
	public float SnapWindowSeconds = 1f;

	[Header("Drawing stages")]
	[Tooltip("Seconds a freshly opened patch takes to draw itself in — the _PGM_Stage clock the cover shader reads. WHICH pixel appears at which point of the clock comes from the baked draw-order atlas, not from here.")]
	public float StageDuration = 3f;

	[Tooltip("Map objects opened by the same arrival wait until the drawing clock reaches this share before they appear; their routes are drawn after them. 0: together with the drawing, 1: after the whole patch is drawn.")]
	[Range(0f, 1f)]
	public float AppearAfterStage = 0.4f;

	private static ProcessionalMapRegionRevealAnimator _Current;

	private readonly List<Entry> _entries = new List<Entry>();

	private readonly HashSet<ProcessionalMapRevealRegion> _pendingArrivals = new HashSet<ProcessionalMapRevealRegion>();

	private float _stage = 1f;

	private bool _staging;

	private bool _stageResetRequested;

	private float _elapsed;

	private bool _collected;

	private bool _maskRebuilt;

	private RenderTexture _prevMask;

	public static float RemainingDrawSeconds
	{
		get
		{
			ProcessionalMapRegionRevealAnimator current = _Current;
			if (current == null)
			{
				return 0f;
			}
			float num = Mathf.Max(0.01f, current.StageDuration);
			if (current._pendingArrivals.Count > 0 || current._stageResetRequested)
			{
				return current.AppearAfterStage * num;
			}
			if (!current._staging)
			{
				return 0f;
			}
			return Mathf.Max(0f, current.AppearAfterStage - current._stage) * num;
		}
	}

	private void OnEnable()
	{
		_Current = this;
		ProcessionalMapRevealRegion.Activated += HandleRegionActivated;
		Collect();
		Shader.SetGlobalTexture(_PrevMaskId, Texture2D.blackTexture);
	}

	private void OnDisable()
	{
		if (_Current == this)
		{
			_Current = null;
		}
		ProcessionalMapRevealRegion.Activated -= HandleRegionActivated;
		_entries.Clear();
		_pendingArrivals.Clear();
		_collected = false;
		_maskRebuilt = false;
		_elapsed = 0f;
		_staging = false;
		_stage = 1f;
		Shader.SetGlobalFloat(_StageId, 1f);
		Shader.SetGlobalTexture(_PrevMaskId, Texture2D.blackTexture);
		Shader.SetGlobalFloat(_WaveEnabledId, 0f);
		if (_prevMask != null)
		{
			_prevMask.Release();
			Object.Destroy(_prevMask);
			_prevMask = null;
		}
	}

	private void Collect()
	{
		_entries.Clear();
		ProcessionalMapRevealRegion[] array = Object.FindObjectsByType<ProcessionalMapRevealRegion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (ProcessionalMapRevealRegion processionalMapRevealRegion in array)
		{
			if (processionalMapRevealRegion != null)
			{
				_entries.Add(new Entry
				{
					Region = processionalMapRevealRegion,
					WasActive = processionalMapRevealRegion.gameObject.activeInHierarchy
				});
			}
		}
		_collected = true;
	}

	private void HandleRegionActivated(ProcessionalMapRevealRegion region)
	{
		if (_collected && !(region == null) && !(_elapsed <= SnapWindowSeconds))
		{
			if (_pendingArrivals.Count == 0)
			{
				UpdatePrevMaskSnapshot();
				SetArrivalPoint();
				UISounds.Instance.Sounds.ProcessionalMap.MapReveal.Play();
			}
			_pendingArrivals.Add(region);
			Shader.SetGlobalFloat(_StageId, 0f);
		}
	}

	private void Update()
	{
		if (!_collected)
		{
			return;
		}
		RebuildMaskOnce();
		_elapsed += Time.deltaTime;
		bool flag = false;
		for (int i = 0; i < _entries.Count; i++)
		{
			Entry value = _entries[i];
			if (!(value.Region == null))
			{
				bool activeInHierarchy = value.Region.gameObject.activeInHierarchy;
				if (activeInHierarchy && !value.WasActive && _pendingArrivals.Contains(value.Region))
				{
					value.Staging = true;
					flag = true;
				}
				else if (!activeInHierarchy && value.WasActive)
				{
					value.Staging = false;
				}
				value.WasActive = activeInHierarchy;
				_entries[i] = value;
			}
		}
		_pendingArrivals.Clear();
		if (flag)
		{
			_staging = false;
			_stageResetRequested = true;
		}
		else if (!_staging && !_stageResetRequested)
		{
			UpdatePrevMaskSnapshot();
		}
		DriveStage();
	}

	private void RebuildMaskOnce()
	{
		if (!_maskRebuilt && Game.HasInstance && !LoadingProcess.Instance.IsLoadingInProcess)
		{
			FogOfWarArea active = FogOfWarArea.Active;
			if (!(active == null) && !(active.gameObject.scene != base.gameObject.scene))
			{
				active.RestoreFogOfWarMask(Texture2D.blackTexture);
				_maskRebuilt = true;
			}
		}
	}

	private static void SetArrivalPoint()
	{
		ProcessionalMapShipMover processionalMapShipMover = ((!Game.HasInstance) ? null : Game.Instance.ProcessionalMapController?.Mover);
		if (processionalMapShipMover == null)
		{
			Shader.SetGlobalFloat(_WaveEnabledId, 0f);
			return;
		}
		Vector3 position = processionalMapShipMover.Target.position;
		Shader.SetGlobalVector(_ArrivalPosId, new Vector4(position.x, position.z, 0f, 0f));
		Shader.SetGlobalFloat(_WaveEnabledId, 1f);
	}

	private void UpdatePrevMaskSnapshot()
	{
		if (!(Shader.GetGlobalTexture("_FogOfWarMask") is RenderTexture renderTexture))
		{
			return;
		}
		if (_prevMask == null || _prevMask.width != renderTexture.width || _prevMask.height != renderTexture.height)
		{
			if (_prevMask != null)
			{
				_prevMask.Release();
				Object.Destroy(_prevMask);
			}
			_prevMask = new RenderTexture(renderTexture.width, renderTexture.height, 0, RenderTextureFormat.ARGB32)
			{
				name = "PGM_PrevMask"
			};
		}
		Graphics.Blit(renderTexture, _prevMask);
		Shader.SetGlobalTexture(_PrevMaskId, _prevMask);
	}

	private void DriveStage()
	{
		if (_stageResetRequested)
		{
			_stageResetRequested = false;
			_staging = true;
			_stage = 0f;
		}
		if (_staging)
		{
			_stage = Mathf.Min(1f, _stage + Time.deltaTime / Mathf.Max(0.01f, StageDuration));
			if (_stage >= 1f)
			{
				_staging = false;
				ClearStaging();
			}
		}
		Shader.SetGlobalFloat(_StageId, _stage);
	}

	private void ClearStaging()
	{
		for (int i = 0; i < _entries.Count; i++)
		{
			Entry value = _entries[i];
			if (value.Staging)
			{
				value.Staging = false;
				_entries[i] = value;
			}
		}
	}
}
