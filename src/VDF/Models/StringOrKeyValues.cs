using System;

namespace VDF.Models;

public readonly union StringOrKeyValues(string, KeyValues)
{
	public string? String()
	{
		return this switch
		{
			string value => value,
			KeyValues _ => null,
		};
	}

	public KeyValues? KeyValues()
	{
		return this switch
		{
			KeyValues value => value,
			string => null,
		};
	}
}
