using System;

namespace VDF.Models;

public readonly record struct Text(string Value);
public readonly record struct OpenBrace;
public readonly record struct CloseBrace;
public readonly record struct Conditional(string Value);

public readonly union VDFToken(Text, OpenBrace, CloseBrace, Conditional)
{
	public string Name()
	{
		return this switch
		{
			Text(string Value) => $"string '{Value}'",
			OpenBrace => "opening brace",
			CloseBrace => "closing brace",
			Conditional(string Value) => $"conditional '{Value}'"
		};
	}
}

