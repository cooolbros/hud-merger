using System;
using System.Collections.Generic;
using VDF.Models;

namespace HUDAnimations.Models;

public class HUDAnimationsFile : List<HUDAnimationsEvent>
{
	public HUDAnimationsFile() { }
	public HUDAnimationsFile(List<HUDAnimationsEvent> collection) : base(collection) { }
}
