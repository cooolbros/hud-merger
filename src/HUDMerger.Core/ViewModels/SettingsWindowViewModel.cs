using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HUDMerger.Core.Services;

namespace HUDMerger.Core.ViewModels;

public partial class SettingsWindowViewModel : ViewModelBase
{
	private readonly ISettingsService SettingsService;

	[ObservableProperty]
	public partial string TeamFortress2Folder { get; set; }

	[ObservableProperty]
	public partial string Language { get; set; }

	public event EventHandler? Close;

	public SettingsWindowViewModel(ISettingsService settingsService)
	{
		SettingsService = settingsService;
		TeamFortress2Folder = SettingsService.Settings.TeamFortress2Folder;
		Language = SettingsService.Settings.Language;
	}

	[RelayCommand]
	private void Cancel()
	{
		Close?.Invoke(this, new EventArgs());
	}

	[RelayCommand]
	private void Apply()
	{
		SettingsService.Settings.TeamFortress2Folder = TeamFortress2Folder;
		SettingsService.Settings.Language = Language;
		SettingsService.Save();

		Close?.Invoke(this, new EventArgs());
	}
}
