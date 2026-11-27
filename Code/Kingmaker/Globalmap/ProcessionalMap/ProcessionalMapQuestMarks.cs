using System.Collections.Generic;
using Kingmaker.AreaLogic.QuestSystem;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapQuestMarks : MonoBehaviour, IQuestHandler, ISubscriber, IQuestObjectiveHandler
{
	[SerializeField]
	private ProcessionalMapQuestMark m_MarkPrefab;

	[Tooltip("World-space shift of the quest mark from the map object it belongs to.")]
	[SerializeField]
	private Vector3 m_MarkOffset = new Vector3(0f, 0.1f, 0.6f);

	private readonly List<ProcessionalMapObject> _owners = new List<ProcessionalMapObject>();

	private bool _isDirty;

	private void Start()
	{
		if (m_MarkPrefab == null)
		{
			Debug.LogWarning("[ProcessionalMapQuestMarks] " + base.name + ": quest mark prefab is not set up.", this);
			return;
		}
		ProcessionalMapObject[] componentsInChildren = GetComponentsInChildren<ProcessionalMapObject>(includeInactive: true);
		foreach (ProcessionalMapObject processionalMapObject in componentsInChildren)
		{
			if (!(processionalMapObject.QuestMark != null))
			{
				ProcessionalMapQuestMark processionalMapQuestMark = Object.Instantiate(m_MarkPrefab, base.transform);
				processionalMapQuestMark.transform.position = processionalMapObject.Position + m_MarkOffset;
				processionalMapQuestMark.Initialize(processionalMapObject);
				processionalMapObject.QuestMark = processionalMapQuestMark;
				_owners.Add(processionalMapObject);
				processionalMapObject.RefreshQuestMark();
			}
		}
		EventBus.Subscribe(this);
	}

	private void LateUpdate()
	{
		if (!_isDirty)
		{
			return;
		}
		_isDirty = false;
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (owner != null)
			{
				owner.RefreshQuestMark();
			}
		}
	}

	private void OnDestroy()
	{
		EventBus.Unsubscribe(this);
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (owner != null)
			{
				owner.QuestMark = null;
			}
		}
		_owners.Clear();
	}

	public void HandleQuestStarted(Quest quest)
	{
		_isDirty = true;
	}

	public void HandleQuestCompleted(Quest objective)
	{
		_isDirty = true;
	}

	public void HandleQuestFailed(Quest objective)
	{
		_isDirty = true;
	}

	public void HandleQuestUpdated(Quest objective)
	{
		_isDirty = true;
	}

	public void HandleQuestObjectiveStarted(QuestBookEntityEntry objective, bool silentStart = false)
	{
		_isDirty = true;
	}

	public void HandleQuestObjectiveBecameVisible(QuestBookEntityEntry objective, bool silentStart = false)
	{
		_isDirty = true;
	}

	public void HandleQuestObjectiveCompleted(QuestBookEntityEntry objective)
	{
		_isDirty = true;
	}

	public void HandleQuestObjectiveFailed(QuestBookEntityEntry objective)
	{
		_isDirty = true;
	}
}
