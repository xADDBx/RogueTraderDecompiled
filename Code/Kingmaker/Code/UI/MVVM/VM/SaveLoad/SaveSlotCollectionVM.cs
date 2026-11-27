using System;
using System.Linq;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.SaveLoad;

public class SaveSlotCollectionVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable
{
	public readonly IReactiveProperty<SaveLoadMode> Mode;

	public readonly IReadOnlyReactiveProperty<SaveSlotVM> SelectedSaveSlot;

	private readonly ReactiveCollection<SaveSlotVM> m_AllSlots = new ReactiveCollection<SaveSlotVM>();

	public readonly ReactiveCollection<VirtualListElementVMBase> AllTitlesAndSlots = new ReactiveCollection<VirtualListElementVMBase>();

	private readonly Action m_BackButtonAction;

	private readonly Action<SaveSlotVM> m_OnSlotRemoved;

	private ReactiveCollection<SaveSlotGroupVM> SaveSlotGroups { get; } = new ReactiveCollection<SaveSlotGroupVM>();


	public SaveSlotCollectionVM(IReactiveProperty<SaveLoadMode> mode, IReadOnlyReactiveProperty<SaveSlotVM> selectedSaveSlot = null, Action backButtonAction = null, Action<SaveSlotVM> onSlotRemoved = null)
	{
		Mode = mode;
		SelectedSaveSlot = selectedSaveSlot;
		m_BackButtonAction = backButtonAction;
		m_OnSlotRemoved = onSlotRemoved;
	}

	protected override void DisposeImplementation()
	{
	}

	public void HandleNewSave(SaveSlotVM slot)
	{
		SaveSlotGroupVM saveSlotGroupVM = SaveSlotGroups.FirstOrDefault((SaveSlotGroupVM group) => group.GameId == slot.GameId.Value && group.CharacterName == slot.Reference.PlayerCharacterName);
		if (saveSlotGroupVM != null)
		{
			int index = AllTitlesAndSlots.IndexOf(saveSlotGroupVM.LastElement) + 1;
			AllTitlesAndSlots.Insert(index, slot);
			saveSlotGroupVM.HandleNewSave(slot);
		}
		else
		{
			saveSlotGroupVM = new SaveSlotGroupVM(slot, DeleteAllSlotsInGroup);
			AddDisposable(saveSlotGroupVM);
			if (SaveSlotGroups.Empty())
			{
				saveSlotGroupVM.IsFirst = true;
			}
			SaveSlotGroups.Add(saveSlotGroupVM);
			saveSlotGroupVM.HandleNewSave(slot);
			AllTitlesAndSlots.Add(saveSlotGroupVM.ExpandableTitleVM);
			AllTitlesAndSlots.Add(slot);
		}
		m_AllSlots.Add(slot);
	}

	public void HandleDeleteSave(SaveSlotVM slot)
	{
		SaveSlotGroups.FirstOrDefault((SaveSlotGroupVM group) => group.Contains(slot))?.HandleDeleteSave(slot);
		AllTitlesAndSlots.Remove(slot);
		m_AllSlots.Remove(slot);
		m_OnSlotRemoved?.Invoke(slot);
		slot.Dispose();
		RemoveEmptyGroups();
	}

	private void DeleteAllSlotsInGroup(SaveSlotGroupVM group)
	{
		if (group.SaveLoadSlots == null)
		{
			return;
		}
		foreach (SaveSlotVM item in group.SaveLoadSlots.ToList())
		{
			item.DeleteWithoutBox();
			HandleDeleteSave(item);
		}
		Game.Instance.SaveManager.UpdateSaveListAsync();
	}

	private void RemoveEmptyGroups()
	{
		for (int num = SaveSlotGroups.Count - 1; num >= 0; num--)
		{
			SaveSlotGroupVM saveSlotGroupVM = SaveSlotGroups[num];
			if (saveSlotGroupVM.IsEmpty)
			{
				RemoveGroup(saveSlotGroupVM);
			}
		}
	}

	private void RemoveGroup(SaveSlotGroupVM group)
	{
		bool isFirst = group.IsFirst;
		AllTitlesAndSlots.Remove(group.ExpandableTitleVM);
		SaveSlotGroups.Remove(group);
		group.Dispose();
		if (isFirst && SaveSlotGroups.Any())
		{
			SaveSlotGroups.First().IsFirst = true;
		}
	}

	public void OnBack()
	{
		m_BackButtonAction?.Invoke();
	}

	public void RefreshDLC()
	{
		foreach (SaveSlotVM allSlot in m_AllSlots)
		{
			allSlot.CheckDLC();
		}
	}
}
