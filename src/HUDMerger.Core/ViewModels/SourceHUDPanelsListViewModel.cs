using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace HUDMerger.Core.ViewModels;

public partial class SourceHUDPanelsListViewModel(List<HUDPanelViewModel> hudPanelViewModels) : ViewModelBase
{
	private readonly List<HUDPanelViewModel> HUDPanelViewModels = hudPanelViewModels;

	public ObservableCollection<HUDPanelViewModel> HUDPanelsCollectionView => new ObservableCollection<HUDPanelViewModel>(
		HUDPanelViewModels.Where((hudPanelViewModel) =>
		{
			return hudPanelViewModel.HUDPanel.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
				|| hudPanelViewModel.HUDPanel.Main.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
		})
	);

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HUDPanelsCollectionView))]
	public partial string SearchText { get; set; } = "";
}
