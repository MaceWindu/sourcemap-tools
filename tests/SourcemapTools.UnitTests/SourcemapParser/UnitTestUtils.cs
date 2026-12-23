using System.IO;
using System.Text;
using NUnit.Framework;

namespace SourcemapToolkit.SourcemapParser.UnitTests;

public static class UnitTestUtils
{
	public static Stream StreamFromString(string streamContents)
	{
		var byteArray = Encoding.UTF8.GetBytes(streamContents);
		return new MemoryStream(byteArray);
	}

	public static SourceMap ParseSourceMap(string json)
	{
		using var stream = StreamFromString(json);
		var map = SourceMapParser.ParseSourceMap(stream);
		Assert.That(map, Is.Not.Null);
		return map;
	}

	public static MappingEntry GetSimpleEntry(SourcePosition generatedSourcePosition, SourcePosition originalSourcePosition, string originalFileName) => new(
		generatedSourcePosition,
		originalSourcePosition,
		originalName: null,
		originalFileName);

	public static SourcePosition GenerateSourcePosition(int lineNumber, int colNumber = 0) => new(lineNumber, colNumber);
}