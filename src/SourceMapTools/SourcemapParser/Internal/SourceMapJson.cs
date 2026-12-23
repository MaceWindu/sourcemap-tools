using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace SourcemapTools.SourcemapParser.Internal;

/// <summary>
/// Source map file content, including fields which are resolved during parsing and therefore are not a part of the public model.
/// See <a href="https://tc39.es/ecma426/">ECMA-426</a> for the format description.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Created by the JSON deserializer")]
internal sealed class SourceMapJson
{
	[JsonPropertyName("version")]
	public int Version { get; set; }

	[JsonPropertyName("file")]
	public string? File { get; set; }

	[JsonPropertyName("mappings")]
	public string? Mappings { get; set; }

	/// <summary>Prefix for all entries in <see cref="Sources"/>.</summary>
	[JsonPropertyName("sourceRoot")]
	public string? SourceRoot { get; set; }

	[JsonPropertyName("sources")]
	public IReadOnlyList<string>? Sources { get; set; }

	[JsonPropertyName("sourcesContent")]
	public IReadOnlyList<string?>? SourcesContent { get; set; }

	[JsonPropertyName("names")]
	public IReadOnlyList<string>? Names { get; set; }

	/// <summary>Parts of an indexed source map. When set, the map has no own mappings.</summary>
	[JsonPropertyName("sections")]
	public IReadOnlyList<SourceMapJsonSection>? Sections { get; set; }
}
