using Dreamteck.Splines;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI.Sound;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(ProcessionalMapRouteView))]
[RequireComponent(typeof(LineRenderer))]
public class ProcessionalMapRouteLine : MonoBehaviour
{
	private enum DrawPhase
	{
		None,
		Waiting,
		Scheduled,
		Drawing
	}

	private const int MinSamples = 2;

	private const float DefaultSamplesPerUnit = 4f;

	private const float DefaultWidth = 0.12f;

	private const float PositionEpsilon = 0.001f;

	private const int LineSortingOrder = 1;

	private const float DefaultDashPeriodUnits = 0.2f;

	private const float MinDashPeriodUnits = 0.01f;

	private static readonly int FillId = Shader.PropertyToID("_Fill");

	private static readonly int FillFromEndId = Shader.PropertyToID("_FillFromEnd");

	private static readonly int RouteLengthId = Shader.PropertyToID("_RouteLength");

	private static readonly int DrawId = Shader.PropertyToID("_Draw");

	private static readonly int DrawFromEndId = Shader.PropertyToID("_DrawFromEnd");

	private const float DefaultDrawSpeed = 3f;

	private const float DefaultDrawDelay = 0.3f;

	private const float MinDrawLength = 0.01f;

	private const float MinDrawSoundInterval = 0.02f;

	private const string DrawSoundEmitterName = "DrawSoundEmitter";

	[Tooltip("How many line points to generate per world unit of spline length.")]
	public float SamplesPerUnit = 4f;

	public float Width = 0.12f;

	[Tooltip("Line material of a route the ship has flown. Empty: the material authored on the LineRenderer.")]
	public Material SolidMaterial;

	[Tooltip("Line material of a route not flown yet. Its texture is tiled along the line, one repeat per Dash Period: a texture half opaque, half transparent gives the dashes.")]
	public Material DashedMaterial;

	[Tooltip("World length of one dash plus one gap.")]
	public float DashPeriodUnits = 0.2f;

	[Tooltip("PGM/RouteLine material. When set, Solid/Dashed materials are unused: the line is dashed, and the solid part grows behind the ship during a flight. Dash look is set on the material.")]
	public Material RouteLineMaterial;

	[Header("Drawing in")]
	[Tooltip("World units per second the dashes are drawn at when the route appears during play.")]
	public float DrawSpeed = 3f;

	[Tooltip("Seconds between the map objects finishing to appear (and the ground under them being drawn) and the line starting to draw.")]
	public float DrawDelay = 0.3f;

	private DrawPhase _drawPhase;

	private float _drawStartTime;

	private float _draw = 1f;

	private bool _drawFromEnd;

	private float _drawSoundCountdown;

	private Transform _drawSoundEmitter;

	private static int _DrawingCount;

	private bool _isCountedAsDrawing;

	private ProcessionalMapRouteView _route;

	private MaterialPropertyBlock _block;

	private LineRenderer _line;

	private bool _subscribed;

	public static bool IsAnyDrawing => _DrawingCount > 0;

	private void OnEnable()
	{
		CountAsDrawing(_drawPhase != DrawPhase.None);
		Subscribe();
		if (_line != null && _line.sortingOrder != 1)
		{
			_line.sortingOrder = 1;
		}
		Rebuild();
	}

	private void OnDisable()
	{
		CountAsDrawing(drawing: false);
		Unsubscribe();
	}

	private void SetDrawPhase(DrawPhase phase)
	{
		_drawPhase = phase;
		CountAsDrawing(base.isActiveAndEnabled && phase != DrawPhase.None);
	}

	private void CountAsDrawing(bool drawing)
	{
		if (drawing != _isCountedAsDrawing)
		{
			_isCountedAsDrawing = drawing;
			_DrawingCount += (drawing ? 1 : (-1));
		}
	}

	private void OnValidate()
	{
		Rebuild();
	}

	private void Subscribe()
	{
		SplineComputer splineComputer = Resolve();
		if (!(splineComputer == null) && !_subscribed)
		{
			splineComputer.onRebuild += Rebuild;
			_subscribed = true;
		}
	}

	private void Unsubscribe()
	{
		if (_subscribed)
		{
			SplineComputer splineComputer = ((_route != null) ? _route.Spline : null);
			if (splineComputer != null)
			{
				splineComputer.onRebuild -= Rebuild;
			}
			_subscribed = false;
		}
	}

	private SplineComputer Resolve()
	{
		if (_route == null)
		{
			_route = GetComponent<ProcessionalMapRouteView>();
		}
		if (_line == null)
		{
			_line = GetComponent<LineRenderer>();
		}
		if (!(_route == null))
		{
			return _route.Spline;
		}
		return null;
	}

	public void SetTraversed(bool traversed)
	{
		Resolve();
		if (_line == null || !Application.isPlaying)
		{
			return;
		}
		if (RouteLineMaterial != null)
		{
			ApplyFill(traversed ? 1f : 0f, fromEnd: false);
			return;
		}
		if (SolidMaterial == null)
		{
			SolidMaterial = _line.sharedMaterial;
		}
		bool flag = !traversed && DashedMaterial != null;
		_line.sharedMaterial = (flag ? DashedMaterial : SolidMaterial);
		_line.textureMode = (flag ? LineTextureMode.Tile : LineTextureMode.Stretch);
		_line.textureScale = (flag ? new Vector2(1f / Mathf.Max(DashPeriodUnits, 0.01f), 1f) : Vector2.one);
	}

	public void SetFlightProgress(double percent, bool reverse)
	{
		Resolve();
		if (!(_line == null) && !(RouteLineMaterial == null) && Application.isPlaying)
		{
			float value = (float)(reverse ? (1.0 - percent) : percent);
			ApplyFill(Mathf.Clamp01(value), reverse);
		}
	}

	public void PlayDraw(bool fromEnd)
	{
		Resolve();
		if (!(_line == null) && !(RouteLineMaterial == null) && Application.isPlaying)
		{
			_drawFromEnd = fromEnd;
			SetDrawPhase(DrawPhase.Waiting);
			ApplyDraw(0f);
		}
	}

	private void Update()
	{
		if (_drawPhase == DrawPhase.None || _line == null)
		{
			return;
		}
		if (_drawPhase == DrawPhase.Waiting)
		{
			if (!LoadingProcess.Instance.IsLoadingInProcess)
			{
				float num = Mathf.Max(ProcessionalMapRegionRevealAnimator.RemainingDrawSeconds, ProcessionalMapRevealAnimation.RemainingAppearSeconds);
				_drawStartTime = Time.time + num + DrawDelay;
				SetDrawPhase(DrawPhase.Scheduled);
			}
			return;
		}
		if (_drawPhase == DrawPhase.Scheduled)
		{
			if (Time.time < _drawStartTime)
			{
				return;
			}
			SetDrawPhase(DrawPhase.Drawing);
			_drawSoundCountdown = 0f;
		}
		_draw += Time.deltaTime * DrawSpeed / Mathf.Max(LineLength(), 0.01f);
		if (_draw >= 1f)
		{
			SetDrawPhase(DrawPhase.None);
		}
		ApplyDraw(_draw);
		TickDrawSound();
	}

	private void TickDrawSound()
	{
		if (_drawSoundEmitter == null)
		{
			_drawSoundEmitter = new GameObject("DrawSoundEmitter").transform;
			_drawSoundEmitter.SetParent(base.transform, worldPositionStays: false);
		}
		_drawSoundEmitter.position = DrawFrontPosition();
		_drawSoundCountdown -= Time.deltaTime;
		if (!(_drawSoundCountdown > 0f))
		{
			BlueprintUISound.UISoundProcessionalMap processionalMap = UISounds.Instance.Sounds.ProcessionalMap;
			float num = Mathf.Max(processionalMap.RouteDrawInterval, 0.02f);
			_drawSoundCountdown = Mathf.Max(0f, _drawSoundCountdown + num);
			UISounds.Instance.Play(processionalMap.RouteDraw, _drawSoundEmitter.gameObject);
		}
	}

	private Vector3 DrawFrontPosition()
	{
		int num = _line.positionCount - 1;
		if (num < 0)
		{
			return base.transform.position;
		}
		float num2 = (_drawFromEnd ? (1f - _draw) : _draw) * LineLength();
		Vector3 vector = _line.GetPosition(0);
		for (int i = 1; i <= num; i++)
		{
			Vector3 position = _line.GetPosition(i);
			float num3 = Vector3.Distance(vector, position);
			if (num2 <= num3)
			{
				if (!(num3 > 0f))
				{
					return position;
				}
				return Vector3.Lerp(vector, position, num2 / num3);
			}
			num2 -= num3;
			vector = position;
		}
		return vector;
	}

	private void ApplyDraw(float draw)
	{
		_draw = Mathf.Clamp01(draw);
		if (_block == null)
		{
			_block = new MaterialPropertyBlock();
		}
		_line.GetPropertyBlock(_block);
		_block.SetFloat(DrawId, _draw);
		_block.SetFloat(DrawFromEndId, _drawFromEnd ? 1f : 0f);
		_block.SetFloat(RouteLengthId, LineLength());
		_line.SetPropertyBlock(_block);
	}

	private void ApplyFill(float fill, bool fromEnd)
	{
		if (_line.sharedMaterial != RouteLineMaterial)
		{
			_line.sharedMaterial = RouteLineMaterial;
		}
		_line.textureMode = LineTextureMode.Stretch;
		if (_block == null)
		{
			_block = new MaterialPropertyBlock();
		}
		_line.GetPropertyBlock(_block);
		_block.SetFloat(FillId, fill);
		_block.SetFloat(FillFromEndId, fromEnd ? 1f : 0f);
		_block.SetFloat(RouteLengthId, LineLength());
		_line.SetPropertyBlock(_block);
	}

	private float LineLength()
	{
		float num = 0f;
		for (int i = 1; i < _line.positionCount; i++)
		{
			num += Vector3.Distance(_line.GetPosition(i - 1), _line.GetPosition(i));
		}
		return num;
	}

	[ContextMenu("Rebuild Line")]
	public void Rebuild()
	{
		SplineComputer splineComputer = Resolve();
		if (splineComputer == null || _line == null || splineComputer.pointCount < 2)
		{
			return;
		}
		float num = splineComputer.CalculateLength();
		int num2 = Mathf.Max(2, Mathf.CeilToInt(num * SamplesPerUnit));
		if (NeedsRebuild(splineComputer, num2))
		{
			_line.useWorldSpace = true;
			_line.widthMultiplier = Width;
			_line.positionCount = num2;
			for (int i = 0; i < num2; i++)
			{
				_line.SetPosition(i, splineComputer.EvaluatePosition((double)i / (double)(num2 - 1)));
			}
		}
	}

	private bool NeedsRebuild(SplineComputer spline, int count)
	{
		if (_line.positionCount != count || !Mathf.Approximately(_line.widthMultiplier, Width))
		{
			return true;
		}
		for (int i = 0; i < count; i += Mathf.Max(1, count / 4))
		{
			Vector3 b = spline.EvaluatePosition((double)i / (double)(count - 1));
			if (Vector3.Distance(_line.GetPosition(i), b) > 0.001f)
			{
				return true;
			}
		}
		return Vector3.Distance(_line.GetPosition(count - 1), spline.EvaluatePosition(1.0)) > 0.001f;
	}
}
