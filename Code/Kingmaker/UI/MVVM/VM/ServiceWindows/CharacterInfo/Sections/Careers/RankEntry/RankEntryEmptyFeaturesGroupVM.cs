using System.Collections.Generic;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry.Feature;
using Owlcat.Runtime.UI.MVVM;

namespace Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry;

public class RankEntryEmptyFeaturesGroupVM : RankEntryFeatureGroupVM
{
	private readonly string m_Description;

	private RankEntryDescriptionVM m_DescriptionVM;

	public RankEntryEmptyFeaturesGroupVM(string description)
		: base(new List<BaseRankEntryFeatureVM>())
	{
		m_Description = description;
	}

	public override List<VirtualListElementVMBase> GetAll()
	{
		List<VirtualListElementVMBase> list = new List<VirtualListElementVMBase>();
		if (string.IsNullOrEmpty(m_Description))
		{
			return list;
		}
		if (m_DescriptionVM == null)
		{
			m_DescriptionVM = AddDisposableAndReturn(new RankEntryDescriptionVM(m_Description));
		}
		list.Add(m_DescriptionVM);
		return list;
	}
}
