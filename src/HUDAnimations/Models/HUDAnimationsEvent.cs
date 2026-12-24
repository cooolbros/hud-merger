using System;
using System.Collections.Generic;

namespace HUDAnimations.Models;

public class HUDAnimationsEvent
{
	public required string Key { get; init; }
	public required string? Conditional { get; init; }
	public required List<HUDAnimationBase> Animations { get; init; }
}
