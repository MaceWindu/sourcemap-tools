using System.IO;
using NUnit.Framework;

namespace SourcemapToolkit.SourcemapParser.UnitTests;

public class SourceMapParserUnitTests
{
	[Test]
	public void ParseSourceMap_NullInputStream_ReturnsNull()
	{
		// Arrange
		Stream? input = null;

		// Act
		var output = SourceMapParser.ParseSourceMap(input);

		// Assert
		Assert.That(output, Is.Null);
	}

	[Test]
	public void ParseSourceMap_SimpleSourceMap_CorrectlyParsed()
	{
		// Arrange
		var input = /*lang=json,strict*/ "{ \"version\":3, \"file\":\"CommonIntl\", \"lineCount\":65, \"mappings\":\"AACAA,aAAA,CAAc\", \"sources\":[\"input/CommonIntl.js\"], \"names\":[\"CommonStrings\",\"afrikaans\"]}";
		using var stream = UnitTestUtils.StreamFromString(input);

		// Act
		var output = SourceMapParser.ParseSourceMap(stream);

		// Assert
		Assert.That(output, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.Version, Is.EqualTo(3));
			Assert.That(output.File, Is.EqualTo("CommonIntl"));
			Assert.That(output.Mappings, Is.EqualTo("AACAA,aAAA,CAAc"));
			Assert.That(output.Sources, Is.Not.Null);
		}
		Assert.That(output.Sources, Has.Count.EqualTo(1));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.Sources[0], Is.EqualTo("input/CommonIntl.js"));
			Assert.That(output.Names, Is.Not.Null);
		}
		Assert.That(output.Names, Has.Count.EqualTo(2));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.Names[0], Is.EqualTo("CommonStrings"));
			Assert.That(output.Names[1], Is.EqualTo("afrikaans"));
		}
	}

	[Test]
	public void ParseSourceMap_SourcesContent_IsPreserved()
	{
		// Act
		var output = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ "{\"version\":3,\"sources\":[\"a.js\",\"b.js\"],\"sourcesContent\":[\"var a;\",null],\"names\":[],\"mappings\":\"AAAA\"}");

		// Assert
		string?[] expected = ["var a;", null];
		Assert.That(output.SourcesContent, Is.EqualTo(expected));
	}

	[Test]
	public void ParseSourceMap_UnorderedSegments_AreSorted()
	{
		// Act: the first segment maps column 10, the second one maps column 0
		var output = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ "{\"version\":3,\"sources\":[\"a.js\"],\"names\":[],\"mappings\":\"UAAA,VAAC\"}");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.GetMappingEntryForGeneratedSourcePosition(new SourcePosition(0, 0))?.OriginalSourcePosition, Is.EqualTo(new SourcePosition(0, 1)));
			Assert.That(output.GetMappingEntryForGeneratedSourcePosition(new SourcePosition(0, 10))?.OriginalSourcePosition, Is.EqualTo(new SourcePosition(0, 0)));
		}
	}

	[TestCase("src", "src/a.js")]
	[TestCase("src/", "src/a.js")]
	[TestCase("", "a.js")]
	[TestCase("src", "webpack:///./a.js", "webpack:///./a.js")]
	[TestCase("src", "https://cdn/a.js", "https://cdn/a.js")]
	[TestCase("src", "/lib/a.js", "/lib/a.js")]
	[TestCase("src", "src/lib/a:b.js", "lib/a:b.js")]
	public void ParseSourceMap_SourceRoot_IsAddedToSources(string sourceRoot, string expected, string source = "a.js")
	{
		// Act
		var output = UnitTestUtils.ParseSourceMap("{\"version\":3,\"sourceRoot\":\"" + sourceRoot + "\",\"sources\":[\"" + source + "\"],\"names\":[],\"mappings\":\"AAAA\"}");

		// Assert
		Assert.That(output.Sources, Has.Count.EqualTo(1));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.Sources[0], Is.EqualTo(expected));
			Assert.That(output.ParsedMappings?[0].OriginalFileName, Is.EqualTo(expected));
		}
	}

	[Test]
	public void ParseSourceMap_IndexedMap_IsFlattened()
	{
		// Act
		var output = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ """
			{
				"version": 3,
				"file": "bundle.js",
				"sections": [
					{ "offset": { "line": 0, "column": 0 }, "map": { "version": 3, "sources": ["a.js"], "names": [], "mappings": "AAAA" } },
					{ "offset": { "line": 1, "column": 5 }, "map": { "version": 3, "sourceRoot": "lib", "sources": ["b.js"], "sourcesContent": ["var b;"], "names": ["x"], "mappings": "CAAAA;CAAA" } }
				]
			}
			""");

		// Assert
		MappingEntry[] expected =
		[
			new(new SourcePosition(0, 0), new SourcePosition(0, 0), originalName: null, "a.js"),
			// column offset is applied to the first line of the section only
			new(new SourcePosition(1, 6), new SourcePosition(0, 0), "x", "lib/b.js"),
			new(new SourcePosition(2, 1), new SourcePosition(0, 0), originalName: null, "lib/b.js"),
		];
		string[] expectedSources = ["a.js", "lib/b.js"];
		string?[] expectedContent = [null, "var b;"];
		string[] expectedNames = ["x"];
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.File, Is.EqualTo("bundle.js"));
			Assert.That(output.Sources, Is.EqualTo(expectedSources));
			Assert.That(output.SourcesContent, Is.EqualTo(expectedContent));
			Assert.That(output.Names, Is.EqualTo(expectedNames));
			Assert.That(output.ParsedMappings, Is.EqualTo(expected));
		}

		// flattened map could be saved as a regular one
		Assert.That(UnitTestUtils.ParseSourceMap(SourceMapGenerator.SerializeMapping(output)).ParsedMappings, Is.EqualTo(expected));
	}

	[Test]
	public void ParseSourceMap_IndexedMap_SectionsDoNotShareMappings()
	{
		// Act: a.js is mapped at column 50, the second section starts at column 100, but b.js is mapped only from column 105
		var output = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ """
			{
				"version": 3,
				"sections": [
					{ "offset": { "line": 0, "column": 0 }, "map": { "version": 3, "sources": ["a.js"], "names": [], "mappings": "kDAAA" } },
					{ "offset": { "line": 0, "column": 100 }, "map": { "version": 3, "sources": ["b.js"], "names": [], "mappings": "KAAA" } }
				]
			}
			""");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.GetMappingEntryForGeneratedSourcePosition(new SourcePosition(0, 90))?.OriginalFileName, Is.EqualTo("a.js"));
			Assert.That(output.GetMappingEntryForGeneratedSourcePosition(new SourcePosition(0, 102))?.OriginalFileName, Is.Null);
			Assert.That(output.GetMappingEntryForGeneratedSourcePosition(new SourcePosition(0, 110))?.OriginalFileName, Is.EqualTo("b.js"));
		}
	}

	[TestCase("bundle.js")]
	[TestCase("dist/bundle.js")]
	[TestCase(null)]
	public void ApplySourceMap_ParentHasSourceRoot_SourceFileIsFound(string? sourceFile)
	{
		// Arrange
		var parentMap = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ "{\"version\":3,\"sourceRoot\":\"dist\",\"sources\":[\"bundle.js\"],\"names\":[],\"mappings\":\"AAAA\"}");
		var childMap = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ "{\"version\":3,\"file\":\"bundle.js\",\"sources\":[\"original.js\"],\"names\":[],\"mappings\":\"AAAA\"}");

		// Act
		var combinedMap = parentMap.ApplySourceMap(childMap, sourceFile);

		// Assert
		string[] expected = ["original.js"];
		Assert.That(combinedMap.Sources, Is.EqualTo(expected));
	}

	[Test]
	public void ParseSourceMap_SectionWithoutMap_EndsPreviousSection()
	{
		// Act
		var output = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ """
			{
				"version": 3,
				"sections": [
					{ "offset": { "line": 0, "column": 0 }, "map": { "version": 3, "sources": ["a.js"], "names": [], "mappings": "AAAA" } },
					{ "offset": { "line": 0, "column": 100 }, "url": "b.js.map" }
				]
			}
			""");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(output.GetMappingEntryForGeneratedSourcePosition(new SourcePosition(0, 90))?.OriginalFileName, Is.EqualTo("a.js"));
			Assert.That(output.GetMappingEntryForGeneratedSourcePosition(new SourcePosition(0, 150))?.OriginalFileName, Is.Null);
		}
	}

	[TestCase(/*lang=json,strict*/ """{"version":3,"file":"b.js","sourceRoot":"src","sources":["a.js"],"names":[],"mappings":"AAAA"}""")]
	[TestCase(/*lang=json,strict*/ """{"version":3,"file":"b.js","sections":[{"offset":{"line":0,"column":0},"map":{"version":3,"sourceRoot":"src","sources":["a.js"],"names":[],"mappings":"AAAA"}}]}""")]
	public void ApplySourceMap_IntermediateMapHasSourceRoot_NextMapIsApplied(string intermediateMap)
	{
		// Arrange
		var parentMap = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ """{"version":3,"file":"c.js","sources":["b.js"],"names":[],"mappings":"AAAA"}""");
		var lastMap = UnitTestUtils.ParseSourceMap(/*lang=json,strict*/ """{"version":3,"file":"a.js","sources":["original.ts"],"names":[],"mappings":"AAAA"}""");

		// Act
		var combinedMap = parentMap.ApplySourceMap(UnitTestUtils.ParseSourceMap(intermediateMap)).ApplySourceMap(lastMap);

		// Assert
		string[] expected = ["original.ts"];
		Assert.That(combinedMap.Sources, Is.EqualTo(expected));
	}
}
