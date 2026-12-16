using System;
using VDF.Models;

namespace VDF.Exceptions;

public class VDFSyntaxException(VDFToken? unexpected, string[] expected, int index, int line, int character) : Exception($"Unexpected {(unexpected is not null ? unexpected.Value.Name() : "EOF")} at position {index} (line {line + 1}, character {character + 1}). Expected '{string.Join("'' | ''", expected)}'.")
{
}
