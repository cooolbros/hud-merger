using System;
using System.Linq;
using HUDMerger.Core.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VDF.Models;

namespace HUDMerger.Core.Tests.Extensions;

[TestClass()]
public class KeyValuesExtensionsTests
{
	[TestMethod()]
	public void HeaderTest()
	{
		// Header
		Assert.IsTrue(Enumerable.SequenceEqual([], new KeyValues([new KeyValue { Key = "Resource/HudLayout.res", Value = new KeyValues(), Conditional = null }]).Header()));

		// Ignore conditional
		Assert.IsTrue(Enumerable.SequenceEqual([], new KeyValues([new KeyValue { Key = "Resource/HudLayout.res", Value = new KeyValues(), Conditional = "[$WIN32]" }]).Header()));

		// Replace string
		Assert.IsTrue(Enumerable.SequenceEqual([], new KeyValues([new KeyValue { Key = "Resource/HudLayout.res", Value = "", Conditional = null }]).Header()));

		// Return KeyValues
		Assert.IsTrue(Enumerable.SequenceEqual([], new KeyValues().Header()));

		// Append Header
		KeyValues keyValues = [];
		Assert.IsTrue(Enumerable.SequenceEqual([], keyValues.Header("Resource/HudLayout.res")));
		Assert.IsTrue(keyValues.Any((kv) => kv.Key == "Resource/HudLayout.res" && kv.Value is KeyValues));

		// hudanimations_manifest (https://github.com/cooolbros/hud-merger/issues/3)
		Assert.IsTrue(Enumerable.SequenceEqual([], new KeyValues().Header("hudanimations_manifest")));
	}
}
