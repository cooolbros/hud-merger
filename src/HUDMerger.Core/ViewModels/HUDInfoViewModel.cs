using System;
using CommunityToolkit.Mvvm.ComponentModel;
using HUDMerger.Core.Models;

namespace HUDMerger.Core.ViewModels;

public partial class HUDInfoViewModel(string locationType, HUD? hud) : ViewModelBase
{
	private readonly string _locationType = locationType;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Name))]
	[NotifyPropertyChangedFor(nameof(FolderPath))]
	public partial HUD? HUD { get; set; } = hud;

	public string? Name => HUD?.Name.Replace("_", "__");
	public string? FolderPath => HUD?.FolderPath ?? $"HUD to copy files {_locationType}";
}
