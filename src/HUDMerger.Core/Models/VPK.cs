using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using HUDMerger.Core.Extensions;

namespace HUDMerger.Core.Models;

/// <summary>
/// https://developer.valvesoftware.com/wiki/VPK_(file_format)
/// </summary>
public partial class VPK
{
	[GeneratedRegex(@"_dir\.vpk$")]
	private static partial Regex VPKDirRegex();

	private readonly string _archivePath;

	/// <summary>
	/// VPK Files
	/// </summary>
	/// <remarks>
	/// Separated by '/'
	/// </remarks>
	private Dictionary<string, VPKFile> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

	public readonly record struct VPKFile
	{
		public readonly ushort ArchiveIndex { get; init; }
		public readonly uint EntryOffset { get; init; }
		public readonly uint EntryLength { get; init; }
	}

	public VPK(string path)
	{
		FileInfo file = new(path);
		_archivePath = Path.Join(file.DirectoryName, VPKDirRegex().Replace(file.Name, ""));

		using FileStream stream = File.Open(path, FileMode.Open);
		using BinaryReader reader = new(stream, Encoding.UTF8, false);

		uint signature = reader.ReadUInt32();
		if (signature != 1437209140)
		{
			throw new Exception($"Invalid VPK signature in {path}: Expected 1437209140, got {signature}. File is not a VPK");
		}

		uint version = reader.ReadUInt32();
		uint treeSize = reader.ReadUInt32();

		if (version == 2)
		{
			uint fileDataSectionSize = reader.ReadUInt32();
			if (fileDataSectionSize != 0)
			{
				throw new Exception("fileDataSectionSize != 0");
			}

			uint archiveMD5SectionSize = reader.ReadUInt32();

			uint otherMD5SectionSize = reader.ReadUInt32();
			if (otherMD5SectionSize != 48)
			{
				throw new Exception("otherMD5SectionSize != 48");
			}

			uint signatureSectionSize = reader.ReadUInt32();
			if (signatureSectionSize != 296)
			{
				throw new Exception("signatureSectionSize != 296");
			}
		}

		uint headerSize = (uint)reader.BaseStream.Position;

		while (true)
		{
			string extension = reader.ReadNullTerminatedString();
			if (extension == "")
			{
				break;
			}

			while (true)
			{
				string folderPath = reader.ReadNullTerminatedString();
				if (folderPath == "")
				{
					break;
				}

				while (true)
				{
					string fileName = reader.ReadNullTerminatedString();
					if (fileName == "")
					{
						break;
					}

					uint crc = reader.ReadUInt32();
					ushort preloadBytes = reader.ReadUInt16();
					ushort archiveIndex = reader.ReadUInt16();
					uint entryOffset = reader.ReadUInt32();
					uint entryLength = reader.ReadUInt32();

					ushort terminator = reader.ReadUInt16();
					if (terminator != ushort.MaxValue)
					{
						throw new Exception($"Invalid VPK terminator in {path}: Expected {ushort.MaxValue}, got {terminator}");
					}

					string folder = folderPath != " " ? $"{folderPath}/" : "";

					if (extension != " ")
					{
						fileName += $".{extension}";
					}

					string key = $"{folder}{fileName}";
					Files[key] = new VPKFile
					{
						ArchiveIndex = archiveIndex,
						EntryOffset = archiveIndex == short.MaxValue
							? headerSize + treeSize + entryOffset
							: entryOffset,
						EntryLength = entryLength
					};
				}
			}
		}
	}

	public bool Exists(string filePath)
	{
		return Files.ContainsKey(App.PathSeparatorRegex().Replace(filePath, "/"));
	}

	public byte[] Read(string filePath)
	{
		VPKFile entry = Files[App.PathSeparatorRegex().Replace(filePath, "/")];
		string vpkPath = $"{_archivePath}_{(entry.ArchiveIndex == short.MaxValue ? "dir" : entry.ArchiveIndex.ToString().PadLeft(3, '0'))}.vpk";
		using FileStream stream = File.Open(vpkPath, FileMode.Open);
		stream.Seek(entry.EntryOffset, SeekOrigin.Begin);
		byte[] bytes = new byte[entry.EntryLength];
		stream.ReadExactly(bytes, 0, (int)entry.EntryLength);
		return bytes;
	}
}
