using System;
using System.Collections.Generic;
using System.Linq;
using VDF;
using VDF.Models;

namespace HUDMerger.Core.Extensions;

public static class KeyValuesExtensions
{
	public static IEnumerable<string> BaseFiles(this KeyValues source)
	{
		return source
			.Where((kv) => StringComparer.OrdinalIgnoreCase.Equals(kv.Key, "#base"))
			.Select((kv) => kv.Value.String())
			.OfType<string>()
			.Select((value) => App.PathSeparatorRegex().Replace(value, "\\"));
	}

	public static KeyValues Header(this KeyValues source, string? name = null)
	{
		// File header does not respect conditional
		KeyValue? keyValue = source.FirstOrDefault((kv) => !StringComparer.OrdinalIgnoreCase.Equals(kv.Key, "#base"));

		switch (keyValue.Value.Value)
		{
			case KeyValues existing:
				return existing;
			case string str:
				// TF2 fails the file parse if file contained string header (hudlayout.res or hudanimations_manifest.txt)
				// Since header should not be a string just replace it with a new one
				KeyValues keyValues = [];
				source[source.IndexOf(keyValue.Value)] = new KeyValue
				{
					Key = keyValue.Value.Key,
					Value = keyValues,
					Conditional = keyValue.Value.Conditional // Preserve conditional even though it's ignored
				};
				return keyValues;
			case null when name is not null:
				// If the default header name is provided, create the header and append it to the root node
				KeyValues value = [];
				source.Add(new KeyValue { Key = name, Value = value, Conditional = null });
				return value;
			default:
				// Entry file only contains #base files or is empty
				// If name is not provided the value cannot be set in the root
				return [];
		}
	}

	public static void ForAll(this IEnumerable<KeyValue> source, Action<KeyValue> action)
	{
		foreach (KeyValue keyValue in source)
		{
			if (keyValue.Value is IEnumerable<KeyValue> keyValues)
			{
				keyValues.ForAll(action);
			}
			action(keyValue);
		}
	}

	public static KeyValues DedupeRecursive(this KeyValues source)
	{
		return new KeyValues(
			source
				.Where((keyValue, index) => source.FindIndex((kv) => KeyValueComparer.KeyComparer.Equals(kv, keyValue)) == index)
				.Select((keyValue) => new KeyValue
				{
					Key = keyValue.Key,
					Value = keyValue.Value switch
					{
						string value => value,
						KeyValues keyValues => DedupeRecursive(keyValues),
					},
					Conditional = keyValue.Conditional,
				})
				.ToList()
		);
	}

	public static void UnionWithRecursive(this KeyValues source, KeyValues other)
	{
		foreach (KeyValue keyValue in other)
		{
			int index = source.FindIndex((kv) => KeyValueComparer.KeyComparer.Equals(kv, keyValue));

			if (index != -1)
			{
				if (source[index].Value is KeyValues existing && keyValue.Value is KeyValues keyValues)
				{
					existing.UnionWithRecursive(keyValues);
				}
			}
			else
			{
				source.Add(new KeyValue
				{
					Key = keyValue.Key,
					Value = keyValue.Value switch
					{
						string value => value,
						KeyValues keyValues => keyValues.DedupeRecursive(),
					},
					Conditional = keyValue.Conditional,
				});
			}
		}
	}
}
