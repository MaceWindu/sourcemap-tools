using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;

namespace SourcemapTools.SourcemapParser.Internal;

/// <summary>Part of an indexed source map.</summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Created by the JSON deserializer")]
internal sealed class SourceMapJsonSection
{
	/// <summary>Position in the generated code where the section starts.</summary>
	[JsonPropertyName("offset")]
	public SectionOffset Offset { get; set; }

	[JsonPropertyName("map")]
	public SourceMapJson? Map { get; set; }

	[StructLayout(LayoutKind.Auto)]
	internal readonly record struct SectionOffset(
		[property: JsonPropertyName("line")] int Line = 0,
		[property: JsonPropertyName("column")] int Column = 0);
}
