using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using HUDAnimations;
using HUDAnimations.Models;
using HUDMerger.Core.Exceptions;
using HUDMerger.Core.Extensions;
using HUDMerger.Core.Models;
using VDF;
using VDF.Exceptions;
using VDF.Models;

namespace HUDMerger.Core.Services;

public readonly union FileType(KeyValues, HUDAnimationsFile);

public partial class HUDFileReaderService : IHUDFileReaderService
{
	private readonly ISettingsService SettingsService;

	private readonly Lazy<VPK> TF2MiscDirVPK;
	private readonly Lazy<VPK> PlatformMiscDirVPK;

	private readonly Dictionary<string, FileType?> Files = [];

	public HUDFileReaderService(ISettingsService settingsService)
	{
		SettingsService = settingsService;
		TF2MiscDirVPK = new Lazy<VPK>(() => new VPK(Path.Join(SettingsService.Settings.TeamFortress2Folder, "tf\\tf2_misc_dir.vpk")));
		PlatformMiscDirVPK = new Lazy<VPK>(() => new VPK(Path.Join(SettingsService.Settings.TeamFortress2Folder, "platform\\platform_misc_dir.vpk")));
	}

	private string? ReadText(string absolutePath, string relativePath)
	{
		if (File.Exists(absolutePath))
		{
			return File.ReadAllText(absolutePath);
		}

		if (TF2MiscDirVPK.Value.Exists(relativePath))
		{
			return Encoding.UTF8.GetString(TF2MiscDirVPK.Value.Read(relativePath));
		}

		// resource/sourceschemebase.res
		if (PlatformMiscDirVPK.Value.Exists(relativePath))
		{
			return Encoding.UTF8.GetString(PlatformMiscDirVPK.Value.Read(relativePath));
		}

		string tfPath = Path.Join(SettingsService.Settings.TeamFortress2Folder, "tf", relativePath);
		if (File.Exists(tfPath))
		{
			return File.ReadAllText(tfPath);
		}

		string hl2Path = Path.Join(SettingsService.Settings.TeamFortress2Folder, "hl2", relativePath);
		if (File.Exists(hl2Path))
		{
			return File.ReadAllText(hl2Path);
		}

		return null;
	}

	public void Require(IEnumerable<(HUD hud, string relativePath)> filePaths)
	{
		HashSet<string> seen = [];
		List<Exception> exceptions = [];

		void Add(HUD hud, string relativePath)
		{
			try
			{
				string absolutePath = App.PathSeparatorRegex().Replace(Path.GetFullPath(Path.Join(hud.FolderPath, relativePath)), "\\");
				if (!seen.Add(absolutePath)) return;

#if DEBUG
				if (absolutePath.Contains(".."))
				{
					throw new Exception("absolutePath Contains \"..\"");
				}
#endif

				string? text = ReadText(absolutePath, relativePath);
				if (text == null)
				{
					Files[absolutePath] = null;
					return;
				}

				KeyValues keyValues = VDFSerializer.Deserialize(text);
				Files[absolutePath] = keyValues;
				string? directoryName = Path.GetDirectoryName(relativePath);
				foreach (string baseFile in keyValues.BaseFiles())
				{
					Add(hud, Path.GetRelativePath(".", Path.Join(directoryName, baseFile)));
				}
			}
			catch (VDFSyntaxException exception)
			{
				exceptions.Add(new FileException(hud, relativePath, exception));
			}
		}

		foreach ((HUD hud, string relativePath) in filePaths)
		{
			Add(hud, relativePath);
		}

		if (exceptions.Count != 0)
		{
			throw new AggregateException(exceptions);
		}
	}

	public void RequireHUDAnimations(IEnumerable<(HUD hud, string relativePath)> filePaths)
	{
		List<Exception> exceptions = [];

		foreach ((HUD hud, string relativePath) in filePaths)
		{
			string absolutePath = App.PathSeparatorRegex().Replace(Path.GetFullPath(Path.Join(hud.FolderPath, relativePath)), "\\");
			string? text = ReadText(absolutePath, relativePath);
			if (text == null)
			{
				Files[absolutePath] = null;
				return;
			}

			Files[absolutePath] = HUDAnimationsSerializer.Deserialize(text);
		}

		if (exceptions.Count != 0)
		{
			throw new AggregateException(exceptions);
		}
	}

	private FileType? Read(HUD hud, string relativePath)
	{
		string absolutePath = Path.GetFullPath(Path.Join(hud.FolderPath, relativePath));

		if (Files.TryGetValue(absolutePath, out FileType? value))
		{
			return value;
		}
		else
		{
#if DEBUG
			throw new ArgumentException($"The requested file {hud.Name} - \"{relativePath}\" was not previously read with {nameof(HUDFileReaderService)}.{nameof(Require)}()");
#endif
			throw new UnreachableException();
		}
	}

	public KeyValues ReadKeyValues(HUD hud, string relativePath)
	{
		return Read(hud, relativePath) switch
		{
			KeyValues keyValues => keyValues,
			HUDAnimationsFile => throw new ArgumentException($"The requested file {hud.Name} - \"{relativePath}\" was previously read with Require() as HUD Animations"),
			null => throw new ArgumentException($"The requested file {hud.Name} - \"{relativePath}\" was previously read with Require() but the file does not exist"),
		};
	}

	public KeyValues? TryReadKeyValues(HUD hud, string relativePath)
	{
		return Read(hud, relativePath) switch
		{
			KeyValues keyValues => keyValues,
			_ => null
		};
	}

	public HUDAnimationsFile ReadHUDAnimations(HUD hud, string relativePath)
	{
		return Read(hud, relativePath) switch
		{
			HUDAnimationsFile hudAnimations => hudAnimations,
			KeyValues => throw new ArgumentException($"The requested file {hud.Name} - \"{relativePath}\" was previously read with Require() as VDF"),
			null => throw new ArgumentException($"The requested file {hud.Name} - \"{relativePath}\" was previously read with Require() but the file does not exist"),
		};
	}

	public HUDAnimationsFile? TryReadHUDAnimations(HUD hud, string relativePath)
	{
		return Read(hud, relativePath) switch
		{
			HUDAnimationsFile hudAnimations => hudAnimations,
			_ => null
		};
	}
}
