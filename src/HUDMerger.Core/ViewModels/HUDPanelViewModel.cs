using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HUDMerger.Core.Models;

namespace HUDMerger.Core.ViewModels;

public partial class HUDPanelViewModel(HUDPanel hudPanel) : ViewModelBase
{
	public readonly HUDPanel HUDPanel = hudPanel;

	public string Name => HUDPanel.Name;

	[ObservableProperty]
	public partial bool Selected { get; private set; } = false;

	[RelayCommand]
	public void ToggleSelected()
	{
		Selected = !Selected;
	}
}
