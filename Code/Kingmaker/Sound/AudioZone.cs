using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.Core.Registry;
using UnityEngine;

namespace Kingmaker.Sound;

public class AudioZone : RegisteredBehaviour
{
	[SerializeField]
	[Tooltip("Box uses Bounds. Polygon traces the footprint with an AudioZonePolygon on this object, so a chain of corridors is one zone with one set of triggerables instead of several boxes.")]
	private AudioZoneShape m_Shape;

	[ShowIf("IsBoxShape")]
	public Bounds Bounds;

	[SerializeField]
	[ShowIf("IsPolygonShape")]
	[Tooltip("When off, the zone is an infinitely tall prism.")]
	private bool m_LimitByHeight = true;

	[SerializeField]
	[ShowIf("IsPolygonHeightLimited")]
	[Tooltip("Distance below this object's pivot that still counts as inside.")]
	private float m_HeightBelow = 1f;

	[SerializeField]
	[ShowIf("IsPolygonHeightLimited")]
	[Tooltip("Distance above this object's pivot that still counts as inside.")]
	private float m_HeightAbove = 5f;

	private AudioZonePolygon m_Polygon;

	private const float DefaultHeightBelow = 1f;

	private const float DefaultHeightAbove = 5f;

	private readonly List<AudioObject> m_ObjectsInside = new List<AudioObject>();

	private bool m_ListenerInside;

	private AudioEnvironment m_Environment;

	public IEnumerable<AudioObject> ObjectsInside => m_ObjectsInside;

	public bool ListenerInside => m_ListenerInside;

	public AudioZoneShape Shape
	{
		get
		{
			return m_Shape;
		}
		set
		{
			m_Shape = value;
		}
	}

	public bool LimitByHeight
	{
		get
		{
			return m_LimitByHeight;
		}
		set
		{
			m_LimitByHeight = value;
		}
	}

	public float HeightBelow
	{
		get
		{
			return m_HeightBelow;
		}
		set
		{
			m_HeightBelow = value;
		}
	}

	public float HeightAbove
	{
		get
		{
			return m_HeightAbove;
		}
		set
		{
			m_HeightAbove = value;
		}
	}

	[UsedImplicitly]
	private bool IsBoxShape => m_Shape == AudioZoneShape.Box;

	[UsedImplicitly]
	private bool IsPolygonShape => m_Shape == AudioZoneShape.Polygon;

	[UsedImplicitly]
	private bool IsPolygonHeightLimited
	{
		get
		{
			if (m_Shape == AudioZoneShape.Polygon)
			{
				return m_LimitByHeight;
			}
			return false;
		}
	}

	private AudioZonePolygon Polygon => m_Polygon;

	private Color GizmoColor
	{
		get
		{
			if (!IsPolygonShape || !(Polygon != null))
			{
				return new Color(0.81f, 1f, 0.19f);
			}
			return Polygon.GizmoColor;
		}
	}

	protected override void OnEnabled()
	{
		base.OnEnabled();
		m_Environment = GetComponent<AudioEnvironment>();
		m_Polygon = GetComponent<AudioZonePolygon>();
		foreach (AudioObject item in ObjectRegistry<AudioObject>.Instance.EmptyIfNull())
		{
			if (item.ShouldUpdateZones)
			{
				UpdateGameObj(item);
			}
		}
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		foreach (AudioObject item in m_ObjectsInside)
		{
			if ((bool)item)
			{
				item.RemoveAuxSend(m_Environment);
			}
		}
		m_ObjectsInside.Clear();
		if (m_ListenerInside)
		{
			RaiseListenerEvent(isInside: false);
			m_ListenerInside = false;
		}
	}

	public bool Contains(Vector3 worldPoint)
	{
		if (m_Shape == AudioZoneShape.Polygon)
		{
			return ContainsPolygon(worldPoint);
		}
		return Bounds.Contains(base.transform.InverseTransformPoint(worldPoint));
	}

	private bool ContainsPolygon(Vector3 worldPoint)
	{
		AudioZonePolygon polygon = Polygon;
		if (!polygon)
		{
			return false;
		}
		Vector3 localPoint = base.transform.InverseTransformPoint(worldPoint);
		if (m_LimitByHeight && (localPoint.y < 0f - m_HeightBelow || localPoint.y > m_HeightAbove))
		{
			return false;
		}
		return polygon.ContainsLocalPointXZ(localPoint);
	}

	public void UpdateGameObj(AudioObject obj)
	{
		if ((bool)m_Environment)
		{
			bool flag = Contains(obj.transform.position);
			bool flag2 = m_ObjectsInside.Contains(obj);
			if (flag && !flag2)
			{
				Add(obj);
			}
			if (flag2 && !flag)
			{
				Remove(obj);
			}
		}
	}

	public void OnDisableObject(AudioObject obj)
	{
		if ((bool)m_Environment)
		{
			m_ObjectsInside.Remove(obj);
		}
	}

	private void Add(AudioObject akGameObj)
	{
		m_ObjectsInside.Add(akGameObj);
		akGameObj.AddAuxSend(m_Environment);
	}

	private void Remove(AudioObject akGameObj)
	{
		m_ObjectsInside.Remove(akGameObj);
		akGameObj.RemoveAuxSend(m_Environment);
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = GizmoColor;
		if (m_Shape == AudioZoneShape.Polygon)
		{
			DrawPolygonGizmo();
			return;
		}
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.DrawWireCube(Bounds.center, Bounds.size);
	}

	private void DrawPolygonGizmo()
	{
		AudioZonePolygon polygon = Polygon;
		if (!polygon)
		{
			return;
		}
		List<Vector3> points = polygon.Points;
		if (points.Count < 3)
		{
			return;
		}
		Matrix4x4 localToWorldMatrix = base.transform.localToWorldMatrix;
		Gizmos.matrix = Matrix4x4.identity;
		for (int i = 0; i < points.Count; i++)
		{
			Vector3 point = points[i];
			Vector3 point2 = points[(i + 1) % points.Count];
			if (!m_LimitByHeight)
			{
				Gizmos.DrawLine(localToWorldMatrix.MultiplyPoint(point), localToWorldMatrix.MultiplyPoint(point2));
				continue;
			}
			Vector3 from = localToWorldMatrix.MultiplyPoint(new Vector3(point.x, 0f - m_HeightBelow, point.z));
			Vector3 vector = localToWorldMatrix.MultiplyPoint(new Vector3(point.x, m_HeightAbove, point.z));
			Gizmos.DrawLine(from, localToWorldMatrix.MultiplyPoint(new Vector3(point2.x, 0f - m_HeightBelow, point2.z)));
			Gizmos.DrawLine(vector, localToWorldMatrix.MultiplyPoint(new Vector3(point2.x, m_HeightAbove, point2.z)));
			Gizmos.DrawLine(from, vector);
		}
	}

	public static void UpdateListenerPosition(Transform akAudioListener)
	{
		if (LoadingProcess.Instance.IsLoadingInProcess)
		{
			return;
		}
		foreach (AudioZone item in ObjectRegistry<AudioZone>.Instance.EmptyIfNull())
		{
			UpdateListenerPosition(akAudioListener, item);
		}
	}

	internal static void RemoveListenerFromAllZones()
	{
		foreach (AudioZone item in ObjectRegistry<AudioZone>.Instance.EmptyIfNull())
		{
			if (item.m_ListenerInside)
			{
				item.m_ListenerInside = false;
				item.RaiseListenerEvent(isInside: false);
			}
		}
	}

	private static void UpdateListenerPosition(Transform akAudioListener, AudioZone z)
	{
		bool flag = z.Contains(akAudioListener.position);
		if (flag != z.m_ListenerInside)
		{
			z.m_ListenerInside = flag;
			z.RaiseListenerEvent(flag);
		}
	}

	private void RaiseListenerEvent(bool isInside)
	{
		EventBus.RaiseEvent(delegate(IAudioZoneHandler h)
		{
			h.HandleListenerZone(this, isInside);
		});
	}
}
