using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using SourcemapToolkit.CallstackDeminifier;
using SourcemapToolkit.SourcemapParser;

namespace SourcemapTools.AotSmokeTest;

/// <summary>Runs main library scenarios in an application published with NativeAOT. Returns the number of failed checks.</summary>
internal static class Program
{
	// names are mapped at column 9 of both files, bar() call: from column 15 to column 22
	private const string Script = "function foo(){bar()}";
	private const string Map = """{"version":3,"file":"a.min.js","sourceRoot":"src","sources":["a.js"],"sourcesContent":["function original() { bar(); }"],"names":["original"],"mappings":"SAASA,MAAa"}""";
	private const string IndexedMap = """{"version":3,"sections":[{"offset":{"line":1,"column":2},"map":{"version":3,"sources":["b.js"],"names":[],"mappings":"AAAA"}}]}""";
	private const string StackTrace = "Error: test\n    at foo (http://localhost/a.min.js:1:16)";

	private static int _failed;

	private static int Main()
	{
		var map = Parse(Map);
		Check("source root", "src/a.js", map.Sources?[0]);
		Check("section offset", bool.TrueString, (Parse(IndexedMap).ParsedMappings?[0].GeneratedSourcePosition == new SourcePosition(1, 2)).ToString());

		Check("default options", "src/a.js", Parse(SourceMapGenerator.SerializeMapping(map)).Sources?[0]);

		var options = new JsonSerializerOptions { WriteIndented = true, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true };
		Check("custom options", bool.TrueString, SourceMapGenerator.SerializeMapping(map, options).Contains('\n').ToString());

		var full = StackTraceDeminifierFactory.GetStackTraceDeminifier(new Provider(), new Provider());
		Check("full mode", "at original in src/a.js:1:23", GetFrame(full));

		var mapOnly = StackTraceDeminifierFactory.GetMapOnlyStackTraceDeminifier(new Provider());
		Check("map-only mode", "at foo in src/a.js:1:23", GetFrame(mapOnly));

		Console.WriteLine("Failed checks: " + _failed.ToString(CultureInfo.InvariantCulture));
		return _failed;
	}

	private static SourceMap Parse(string json) => SourceMapParser.ParseSourceMap(ToStream(json)) ?? throw new InvalidOperationException("Source map is empty");

	private static string GetFrame(StackTraceDeminifier deminifier)
		=> deminifier.DeminifyStackTrace(StackTrace, preferSourceMapsSymbols: false).ToString().Split('\n')[^1].Trim();

	private static MemoryStream ToStream(string text) => new(Encoding.UTF8.GetBytes(text));

	private static void Check(string name, string? expected, string? actual)
	{
		if (!string.Equals(expected, actual, StringComparison.Ordinal))
		{
			_failed++;
			Console.WriteLine($"{name}: expected '{expected}', got '{actual}'");
		}
	}

	private sealed class Provider : ISourceMapProvider, ISourceCodeProvider
	{
		public Stream GetSourceMapContentsForCallstackUrl(string correspondingCallStackFileUrl) => ToStream(Map);

		public Stream GetSourceCode(string sourceCodeUrl) => ToStream(Script);
	}
}
