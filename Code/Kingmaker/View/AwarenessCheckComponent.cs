using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.Utility.Attributes;
using Kingmaker.View.MapObjects;
using UnityEngine;

namespace Kingmaker.View;

[RequireComponent(typeof(EntityViewBase))]
[DisallowMultipleComponent]
[KnowledgeDatabaseID("df652852c690a714e9d6119f9873ed7e")]
public class AwarenessCheckComponent : MonoBehaviour
{
	public SkillCheckDifficulty Difficulty;

	[SerializeField]
	[ShowIf("ShowDC")]
	private int DC;

	public float Radius = 7f;

	[KDB("Проверка бросается как обычно, но всегда проходит и выглядит в логе как обычный успех.")]
	public bool FakeSuccess;

	private bool ShowDC => Difficulty == SkillCheckDifficulty.Custom;

	public int GetDC()
	{
		if (Difficulty != 0)
		{
			return Difficulty.GetDC(StatType.SkillAwareness);
		}
		return DC;
	}

	public int GetCustomDC()
	{
		return DC;
	}

	public void SetCustomDC(int value)
	{
		DC = value;
	}
}
