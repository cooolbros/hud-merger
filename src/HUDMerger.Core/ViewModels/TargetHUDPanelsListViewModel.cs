using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace HUDMerger.Core.ViewModels;

public class TargetHUDPanelsListViewModel(List<HUDPanelViewModel> hudPanelViewModels) : ViewModelBase
{
	private readonly List<HUDPanelViewModel> HUDPanelViewModels = hudPanelViewModels;

	public ObservableCollection<HUDPanelViewModel> HUDPanelsCollectionView => new ObservableCollection<HUDPanelViewModel>(
		HUDPanelViewModels.Where((hudPanelViewModel) =>
		{
			return hudPanelViewModel.Selected;
		})
	);

	public void Refresh()
	{
		OnPropertyChanged(nameof(HUDPanelsCollectionView));
	}
}
