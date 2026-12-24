using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Channels;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Discord;
using HUDMerger.Core.Models;
using HUDMerger.Core.Services;

namespace HUDMerger.Core.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
	private readonly ISettingsService SettingsService;
	private readonly IFolderPickerService FolderPickerService;
	private readonly ISettingsWindowService SettingsWindowService;
	private readonly IQuitService QuitService;
	private readonly IAboutWindowService AboutWindowService;
	private readonly IMessageBoxService MessageBoxService;

	private static readonly Channel<(string? sourceName, string? targetName)> DiscordChannel = Channel.CreateBounded<(string? sourceName, string? targetName)>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });

	public readonly List<HUDPanelViewModel> HUDPanelViewModels = [];

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(MergeCommand))]
	public partial HUD? SourceHUD { get; private set; }

	partial void OnSourceHUDChanged(HUD? value)
	{
		DiscordChannel.Writer.TryWrite((SourceHUD?.Name, TargetHUD?.Name));
	}

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(MergeCommand))]
	public partial HUD? TargetHUD { get; private set; }

	partial void OnTargetHUDChanged(HUD? value)
	{
		DiscordChannel.Writer.TryWrite((SourceHUD?.Name, TargetHUD?.Name));
	}

	public HUDInfoViewModel SourceHUDInfoViewModel { get; }
	public HUDInfoViewModel TargetHUDInfoViewModel { get; }

	[ObservableProperty]
	public partial ViewModelBase SourceHUDPanelsListViewModel { get; private set; }

	[ObservableProperty]
	public partial ViewModelBase TargetHUDPanelsListViewModel { get; private set; }

	public MainWindowViewModel(ISettingsService settingsService, IFolderPickerService folderPickerService, ISettingsWindowService settingsWindowService, IAboutWindowService aboutWindowService, IQuitService quitService, IMessageBoxService messageBoxService)
	{
		SettingsService = settingsService;
		FolderPickerService = folderPickerService;
		SettingsWindowService = settingsWindowService;
		QuitService = quitService;
		AboutWindowService = aboutWindowService;
		MessageBoxService = messageBoxService;

		SourceHUDInfoViewModel = new HUDInfoViewModel("from", SourceHUD);
		TargetHUDInfoViewModel = new HUDInfoViewModel("to", TargetHUD);

		SourceHUDPanelsListViewModel = new SelectHUDViewModel(LoadSourceHUDCommand);
		TargetHUDPanelsListViewModel = new SelectHUDViewModel(LoadTargetHUDCommand);

		ChannelReader<(string? sourceName, string? targetName)> reader = DiscordChannel.Reader;
		Task.Run(async () => await DiscordRichPresence(reader));
	}

	[RelayCommand]
	private void ShowSettingsWindow()
	{
		SettingsWindowService.Show(new SettingsWindowViewModel(SettingsService));
	}

	[RelayCommand]
	private void Quit()
	{
		QuitService.Quit();
	}

	[RelayCommand]
	private void ShowAboutWindow()
	{
		AboutWindowService.Show(new AboutWindowViewModel());
	}

	[RelayCommand]
	private async Task LoadSourceHUD()
	{
		string? folderName = await FolderPickerService.PickFolderAsync();
		if (folderName == null)
		{
			return;
		}

		SourceHUD = new HUD(folderName);
		SourceHUDInfoViewModel.HUD = SourceHUD;

		HUDPanelViewModels.Clear();

		foreach (HUDPanel hudPanel in SourceHUD.Panels)
		{
			HUDPanelViewModel hudPanelViewModel = new(hudPanel);
			hudPanelViewModel.PropertyChanged += HudPanelViewModel_PropertyChanged;
			HUDPanelViewModels.Add(hudPanelViewModel);
		}

		SourceHUDPanelsListViewModel?.Dispose();
		SourceHUDPanelsListViewModel = new SourceHUDPanelsListViewModel(HUDPanelViewModels);

		if (TargetHUDPanelsListViewModel is TargetHUDPanelsListViewModel targetHUDPanelsListViewModel)
		{
			targetHUDPanelsListViewModel.Refresh();
		}
	}

	[RelayCommand]
	private async Task LoadTargetHUD()
	{
		string? folderName = await FolderPickerService.PickFolderAsync();
		if (folderName == null)
		{
			return;
		}

		TargetHUD = new HUD(folderName);
		TargetHUDInfoViewModel.HUD = TargetHUD;

		TargetHUDPanelsListViewModel?.Dispose();
		TargetHUDPanelsListViewModel = new TargetHUDPanelsListViewModel(HUDPanelViewModels);
	}

	private void HudPanelViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(HUDPanelViewModel.Selected) && TargetHUDPanelsListViewModel is TargetHUDPanelsListViewModel targetHUDPanelsListViewModel)
		{
			targetHUDPanelsListViewModel.Refresh();
		}
	}

	[RelayCommand(CanExecute = nameof(CanMerge))]
	private void Merge()
	{
		try
		{
#if !DEBUG
			static bool PathContainsPath(string parentDir, string subDir)
			{
				string relativeDirectory = System.IO.Path.GetRelativePath(parentDir, subDir);
				return !relativeDirectory.StartsWith("..") && !System.IO.Path.IsPathRooted(relativeDirectory);
			}

			bool teamFortress2FolderContainsTarget = PathContainsPath(System.IO.Path.Join(SettingsService.Settings.TeamFortress2Folder, "tf\\custom"), TargetHUD!.FolderPath);

			System.Diagnostics.Process[] processes;

			if (teamFortress2FolderContainsTarget)
			{
				processes = [
					..System.Diagnostics.Process.GetProcessesByName("hl2"),
					..System.Diagnostics.Process.GetProcessesByName("tf"),
					..System.Diagnostics.Process.GetProcessesByName("tf_win64"),
				];
			}
			else
			{
				processes = [];
			}

			if (teamFortress2FolderContainsTarget && processes.Length != 0)
			{
				MessageBoxService.ShowException(new Exception("TF2 process open, cannot merge!"), "TF2 Open Error");
				return;
			}
#endif

			HUD.Merge(
				SourceHUD!,
				TargetHUD!,
				HUDPanelViewModels
					.Where((hudPanelViewModel) => hudPanelViewModel.Selected)
					.Select((hudPanelViewModel) => hudPanelViewModel.HUDPanel)
					.ToArray(),
				SettingsService
			);

			MessageBoxService.Show("Done!");
		}
		catch (Exception e)
		{
			MessageBoxService.ShowException(e, "Error");
		}
	}

	private bool CanMerge()
	{
		return SourceHUD is not null && TargetHUD is not null;
	}

	private static async Task DiscordRichPresence(ChannelReader<(string? sourceName, string? targetName)> reader)
	{
		Discord.Discord discord = new(1188809773664190524, (ulong)CreateFlags.Default);

		try
		{
			Activity activity = new()
			{
				Type = ActivityType.Streaming,
				Details = "Merging HUDs",
				Timestamps = new ActivityTimestamps
				{
					Start = DateTimeOffset.Now.ToUnixTimeSeconds()
				},
				Assets = new()
				{
					LargeImage = "hud-merger"
				},
			};

			while (true)
			{
				if (reader.TryRead(out var item))
				{
					activity.Details = item switch
					{
						(null, null) => "Merging HUDs",
						(string sourceName, null) => $"Merging from {sourceName}",
						(null, string targetName) => $"Merging into {targetName}",
						(string sourceName, string targetName) => $"Merging from {sourceName} into {targetName}"
					};
				}

				discord.GetActivityManager().UpdateActivity(activity, (result) => Console.WriteLine(result));
				discord.RunCallbacks();
				await Task.Delay(1000 / 60);
			}
		}
		finally
		{
			discord.Dispose();
		}
	}
}
