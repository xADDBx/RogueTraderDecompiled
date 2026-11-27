using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Encyclopedia;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Settings;
using Kingmaker.Tutorial;
using Kingmaker.UI.Common;
using Kingmaker.Utility;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.UI.MVVM.VM.Tutorial;

public abstract class TutorialWindowVM : VMBase, IGameModeHandler, ISubscriber
{
	public readonly TutorialData Data;

	private readonly Action m_CallbackHide;

	public readonly BoolReactiveProperty EncyclopediaLinkExist = new BoolReactiveProperty();

	[CanBeNull]
	public readonly MechanicEntity FormulaUnit;

	private static readonly Regex LinkIdRegex = new Regex("<link=\"([^\"]+)\"|\\{g\\|([^}]+)\\}");

	public List<TutorialData.Page> Pages => Data?.Pages;

	public TutorialTag? TutorialTag => Data?.Blueprint.Tag;

	public bool BanTutorInsteadOfTag => Data?.Trigger != null;

	public bool CanBeBanned
	{
		get
		{
			if (Data?.Trigger == null)
			{
				return TutorialTag != Kingmaker.Tutorial.TutorialTag.NoTag;
			}
			return true;
		}
	}

	private INode EncyclopediaReference => Data.Blueprint.EncyclopediaReference.Get();

	public float FontSizeMultiplier => SettingsRoot.Accessiability.FontSizeMultiplier;

	protected TutorialWindowVM(TutorialData data, Action callbackHide)
	{
		Data = data;
		m_CallbackHide = callbackHide;
		EncyclopediaLinkExist.Value = data.Blueprint.EncyclopediaReference.Get() != null;
		FormulaUnit = ResolveFormulaUnit(data);
		AddDisposable(EventBus.Subscribe(this));
	}

	private static MechanicEntity ResolveFormulaUnit(TutorialData data)
	{
		BaseUnitEntity baseUnitEntity = data.SolutionUnit ?? data.SourceUnit;
		if (baseUnitEntity != null)
		{
			return baseUnitEntity;
		}
		HashSet<BlueprintUnitFact> hashSet = new HashSet<BlueprintUnitFact>();
		foreach (TutorialData.Page page in data.Pages)
		{
			CollectLinkedFacts(page.Description, hashSet);
			CollectLinkedFacts(page.TriggerText, hashSet);
			CollectLinkedFacts(page.SolutionText, hashSet);
		}
		BaseUnitEntity baseUnitEntity2 = null;
		int num = 0;
		if (hashSet.Count > 0)
		{
			foreach (BaseUnitEntity unit in Game.Instance.Player.Party)
			{
				int num2 = hashSet.Count((BlueprintUnitFact fact) => unit.Facts.Contains(fact));
				if (num2 > num)
				{
					baseUnitEntity2 = unit;
					num = num2;
				}
			}
		}
		return baseUnitEntity2 ?? UIUtility.GetCurrentSelectedUnit();
	}

	private static void CollectLinkedFacts(string text, HashSet<BlueprintUnitFact> facts)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		foreach (Match item in LinkIdRegex.Matches(text))
		{
			string[] keysFromLink = UIUtility.GetKeysFromLink(item.Groups[1].Success ? item.Groups[1].Value : item.Groups[2].Value);
			if (keysFromLink.Length >= 2 && EntityLink.GetEntityType(keysFromLink[0]) == EntityLink.Type.UnitFact)
			{
				BlueprintUnitFact unitFact = LinksHelper.GetUnitFact(keysFromLink[1]);
				if (unitFact != null)
				{
					facts.Add(unitFact);
				}
			}
		}
	}

	protected override void DisposeImplementation()
	{
		Hide(userInitiated: false);
	}

	public void BanTutor()
	{
		if (BanTutorInsteadOfTag)
		{
			Game.Instance.Player.Tutorial.Ban(Data.Blueprint);
		}
		else
		{
			Game.Instance.Player.Tutorial.BanTag(Data.Blueprint.Tag);
		}
	}

	public void Hide(bool userInitiated = true)
	{
		TutorialData data = Game.Instance.Player.Tutorial.ShowingData;
		if (data != null)
		{
			if (userInitiated)
			{
				EventBus.RaiseEvent(delegate(ITutorialWindowClosedHandler i)
				{
					i.HandleHideTutorial(data);
				});
			}
			Game.Instance.Player.Tutorial.Ensure(data.Blueprint).UpdateIsEnabled();
		}
		Game.Instance.Player.Tutorial.ShowingData = null;
		m_CallbackHide?.Invoke();
	}

	public void TemporarilyHide()
	{
		m_CallbackHide?.Invoke();
	}

	public void GoToEncyclopedia()
	{
		TemporarilyHide();
		UIUtility.EntityLinkActions.ShowEncyclopediaPage(EncyclopediaReference);
	}

	public void OnGameModeStart(GameModeType gameMode)
	{
		if (!(gameMode != GameModeType.GameOver))
		{
			Hide(userInitiated: false);
		}
	}

	public void OnGameModeStop(GameModeType gameMode)
	{
	}
}
