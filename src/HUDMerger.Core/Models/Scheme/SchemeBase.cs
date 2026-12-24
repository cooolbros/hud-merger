using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUDMerger.Core.Extensions;
using HUDMerger.Core.Services;
using VDF;
using VDF.Models;

namespace HUDMerger.Core.Models.Scheme;

public abstract class SchemeBase : IScheme
{
	private readonly Dictionary<KeyValue, string?> Colours = new(KeyValueComparer.KeyComparer);
	private readonly Dictionary<KeyValue, StringOrKeyValues> Borders = new(KeyValueComparer.KeyComparer);
	private readonly Dictionary<KeyValue, KeyValues?> Fonts = new(KeyValueComparer.KeyComparer);

	public List<KeyValue> CustomFontFiles { get; } = [];

	private record class SchemeFile
	{
		public readonly Dictionary<KeyValue, string?> Colours = new(KeyValueComparer.KeyComparer);
		public readonly Dictionary<KeyValue, StringOrKeyValues> Borders = new(KeyValueComparer.KeyComparer);
		public readonly Dictionary<KeyValue, KeyValues?> Fonts = new(KeyValueComparer.KeyComparer);
		public readonly List<KeyValue> CustomFontFiles = [];
	}

	public SchemeBase()
	{
	}

	public SchemeBase(IHUDFileReaderService reader, HUD hud, string relativePath) : this(reader, hud, relativePath, reader.ReadKeyValues(hud, relativePath))
	{
	}

	public SchemeBase(IHUDFileReaderService reader, HUD hud, string relativePath, KeyValues keyValues)
	{
		static SchemeFile? ReadBaseFile(IHUDFileReaderService reader, HUD hud, string relativePath)
		{
			KeyValues? keyValues = reader.TryReadKeyValues(hud, relativePath);
			if (keyValues == null) return null;

			KeyValues header = keyValues.Header();

			SchemeFile scheme = new();

			IEnumerable<KeyValue> colours = header
				.Where((kv) => StringComparer.OrdinalIgnoreCase.Equals(kv.Key, "Colors"))
				.Select((kv) => kv.Value.KeyValues())
				.OfType<KeyValues>()
				.SelectMany((kvs) => kvs);
			foreach (KeyValue colour in colours)
			{
				scheme.Colours.TryAdd(colour, colour.Value is string value ? value : null);
			}

			IEnumerable<KeyValue> borders = header
				.Where((kv) => StringComparer.OrdinalIgnoreCase.Equals(kv.Key, "Borders"))
				.Select((kv) => kv.Value.KeyValues())
				.OfType<KeyValues>()
				.SelectMany((kvs) => kvs);
			foreach (KeyValue border in borders)
			{
				if (scheme.Borders.TryGetValue(border, out StringOrKeyValues value))
				{
					if (value is KeyValues existingBorder && border.Value is KeyValues borderValues)
					{
						existingBorder.UnionWithRecursive(borderValues);
					}
				}
				else
				{
					scheme.Borders[border] = border.Value switch
					{
						string borderReference => borderReference,
						KeyValues borderValues => borderValues.DedupeRecursive(),
					};
				}
			}

			IEnumerable<KeyValue> fonts = header
				.Where((kv) => StringComparer.OrdinalIgnoreCase.Equals(kv.Key, "Fonts"))
				.Select((kv) => kv.Value.KeyValues())
				.OfType<KeyValues>()
				.SelectMany((kvs) => kvs);
			foreach (KeyValue font in fonts)
			{
				if (scheme.Fonts.TryGetValue(font, out KeyValues? value))
				{
					if (value is KeyValues existingFont && font.Value is KeyValues fontValues)
					{
						existingFont.UnionWithRecursive(fontValues);
					}
				}
				else
				{
					scheme.Fonts[font] = font.Value switch
					{
						KeyValues values => values.DedupeRecursive(),
						string => null,
					};
				}
			}

			IEnumerable<KeyValue> customFontFiles = header
				.Where((kv) => StringComparer.OrdinalIgnoreCase.Equals(kv.Key, "CustomFontFiles"))
				.Select((kv) => kv.Value.KeyValues())
				.OfType<KeyValues>()
				.SelectMany((kvs) => kvs);
			foreach (KeyValue customFontFile in customFontFiles)
			{
				scheme.CustomFontFiles.Add(customFontFile);
			}

			foreach (string baseFile in keyValues.BaseFiles())
			{
				SchemeFile? baseScheme = ReadBaseFile(reader, hud, Path.GetRelativePath(".", Path.Join(Path.GetDirectoryName(relativePath), baseFile)));
				if (baseScheme == null) continue;

				foreach (KeyValuePair<KeyValue, string?> colour in baseScheme.Colours)
				{
					scheme.Colours.TryAdd(colour.Key, colour.Value);
				}

				foreach (KeyValuePair<KeyValue, StringOrKeyValues> border in baseScheme.Borders)
				{
					if (scheme.Borders.TryGetValue(border.Key, out StringOrKeyValues value))
					{
						if (value is KeyValues existingBorder && border.Value is KeyValues borderValues)
						{
							existingBorder.UnionWithRecursive(borderValues);
						}
					}
					else
					{
						scheme.Borders[border.Key] = border.Value;
					}
				}

				foreach (KeyValuePair<KeyValue, KeyValues?> font in baseScheme.Fonts)
				{
					if (scheme.Fonts.TryGetValue(font.Key, out KeyValues? value))
					{
						if (value is KeyValues existingFont && font.Value is KeyValues fontValues)
						{
							existingFont.UnionWithRecursive(fontValues);
						}
					}
					else
					{
						scheme.Fonts[font.Key] = font.Value;
					}
				}

				foreach (KeyValue customFontFile in baseScheme.CustomFontFiles)
				{
					scheme.CustomFontFiles.Add(customFontFile);
				}
			}

			return scheme;
		}

		static KeyValues GetValueOrDefault(KeyValues keyValues, string key) =>
			keyValues.FirstOrDefault((kv) => StringComparer.OrdinalIgnoreCase.Equals(kv.Key, key)).Value is KeyValues v ? v : [];

		KeyValues header = keyValues.Header();

		foreach (KeyValue colour in GetValueOrDefault(header, "Colors"))
		{
			Colours.TryAdd(
				colour,
				colour.Value switch
				{
					string fontValue => fontValue,
					KeyValues => null,
				}
			);
		}

		foreach (KeyValue border in GetValueOrDefault(header, "Borders"))
		{
			Borders.TryAdd(
				border,
				border.Value switch
				{
					string borderReference => borderReference,
					KeyValues borderValues => borderValues.DedupeRecursive(),
				}
			);
		}

		foreach (KeyValue font in GetValueOrDefault(header, "Fonts"))
		{
			Fonts.TryAdd(
				font,
				font.Value switch
				{
					KeyValues fontValues => fontValues.DedupeRecursive(),
					string => null,
				}
			);
		}

		foreach (KeyValue customFontFile in GetValueOrDefault(header, "CustomFontFiles"))
		{
			CustomFontFiles.Add(customFontFile);
		}

		foreach (string baseFile in keyValues.BaseFiles())
		{
			SchemeFile? baseScheme = ReadBaseFile(reader, hud, Path.GetRelativePath(".", Path.Join(Path.GetDirectoryName(relativePath), baseFile)));
			if (baseScheme == null) continue;

			foreach (KeyValuePair<KeyValue, string?> colour in baseScheme.Colours)
			{
				Colours.TryAdd(colour.Key, colour.Value);
			}

			foreach (KeyValuePair<KeyValue, StringOrKeyValues> border in baseScheme.Borders)
			{
				if (Borders.TryGetValue(border.Key, out StringOrKeyValues value))
				{
					if (value is KeyValues existingBorder && border.Value is KeyValues baseBorder)
					{
						existingBorder.UnionWithRecursive(baseBorder);
					}
				}
				else
				{
					Borders[border.Key] = border.Value;
				}
			}

			foreach (KeyValuePair<KeyValue, KeyValues?> font in baseScheme.Fonts)
			{
				if (Fonts.TryGetValue(font.Key, out KeyValues? value))
				{
					if (value is KeyValues existingFont && font.Value is KeyValues baseFont)
					{
						existingFont.UnionWithRecursive(baseFont);
					}
				}
				else
				{
					Fonts[font.Key] = font.Value;
				}
			}

			foreach (KeyValue customFontFile in baseScheme.CustomFontFiles)
			{
				CustomFontFiles.Add(customFontFile);
			}
		}
	}

	public IEnumerable<KeyValuePair<KeyValue, string>> GetColour(string colourName)
	{
#pragma warning disable CS8619
		return Colours
			.Where((colour) => colour.Key.Key.Equals(colourName, StringComparison.OrdinalIgnoreCase) && colour.Value is not null);
#pragma warning restore CS8619
	}

	public void SetColour(IEnumerable<KeyValuePair<KeyValue, string>> colourValue)
	{
		foreach (KeyValuePair<KeyValue, string> colour in colourValue)
		{
			Colours[colour.Key] = colour.Value;
		}
	}

	public IEnumerable<KeyValuePair<KeyValue, StringOrKeyValues>> GetBorder(string borderName)
	{
		return Borders
			.Where((border) => border.Key.Key.Equals(borderName, StringComparison.OrdinalIgnoreCase));
	}

	public void SetBorder(IEnumerable<KeyValuePair<KeyValue, StringOrKeyValues>> borderValue)
	{
		foreach (KeyValuePair<KeyValue, StringOrKeyValues> border in borderValue)
		{
			Borders[border.Key] = border.Value;
		}
	}

	public IEnumerable<KeyValuePair<KeyValue, KeyValues>> GetFont(string fontName)
	{
#pragma warning disable CS8619
		return Fonts
			.Where((font) => font.Key.Key.Equals(fontName, StringComparison.OrdinalIgnoreCase) && font.Value is not null);
#pragma warning restore CS8619
	}

	public void SetFont(IEnumerable<KeyValuePair<KeyValue, KeyValues>> fontValue)
	{
		foreach (KeyValuePair<KeyValue, KeyValues> font in fontValue)
		{
			Fonts[font.Key] = font.Value;
		}
	}

	public KeyValues ToKeyValues()
	{
		static KeyValues ConvertSchemeToKeyValues<T>(Dictionary<KeyValue, T?> dictionary, Func<T, StringOrKeyValues> f)
		{
			return new(
				dictionary
					.Where((kv) => kv.Value is not null)
					.Select((kv) => new KeyValue { Key = kv.Key.Key, Value = f(kv.Value!), Conditional = kv.Key.Conditional })
					.ToList()
			);
		}

		KeyValues keyValues = [];

		if (Colours.Count != 0)
		{
			keyValues.Add(new KeyValue
			{
				Key = "Colors",
				Value = ConvertSchemeToKeyValues(Colours, (colour) => colour),
				Conditional = null
			});
		}

		if (Borders.Count != 0)
		{
			keyValues.Add(new KeyValue
			{
				Key = "Borders",
				Value = ConvertSchemeToKeyValues(Borders, (border) => border),
				Conditional = null
			});
		}

		if (Fonts.Count != 0)
		{
			keyValues.Add(new KeyValue
			{
				Key = "Fonts",
				Value = ConvertSchemeToKeyValues(Fonts, (font) => font),
				Conditional = null
			});
		}

		if (CustomFontFiles.Count != 0)
		{
			List<KeyValue> customFontFilesList = CustomFontFiles.ToList();
			customFontFilesList.Sort((a, b) =>
			{
				if (int.TryParse(a.Key, out int first) && int.TryParse(b.Key, out int second))
				{
					return first - second;
				}
				else
				{
					return (b.Conditional?.Length ?? 0) - (a.Conditional?.Length ?? 0);
				}
			});

			keyValues.Add(new KeyValue
			{
				Key = "CustomFontFiles",
				Value = new KeyValues(customFontFilesList),
				Conditional = null
			});
		}

		return new KeyValues([
			new KeyValue {
				Key = "Scheme",
				Value = keyValues,
				Conditional = null
			}
		]);
	}
}
