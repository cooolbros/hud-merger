using System;
using System.Collections.Generic;

namespace VDF.Models;

public class KeyValues : List<KeyValue>
{
	public KeyValues() { }
	public KeyValues(List<KeyValue> collection) : base(collection) { }
}
