using System;
using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;

namespace HUDMerger.Core.ViewModels;

public partial class AboutWindowViewModel : ViewModelBase
{
	[RelayCommand]
	private void OpenGithub()
	{
		Process.Start("explorer", "https://github.com/cooolbros/hud-merger");
	}

	[RelayCommand]
	private void OpenTeamFortressTV()
	{
		Process.Start("explorer", "https://www.teamfortress.tv/60220/hud-merger");
	}
}
