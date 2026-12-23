using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using SourcemapTools.CallstackDeminifier.Internal;

namespace SourcemapToolkit.SourcemapParser;

/// <summary>Source map object.</summary>
// :-/ unsealed just for test mocks to work
public class SourceMap
{
	/// <summary>Cache the comparer to save the allocation.</summary>
	[JsonIgnore]
	private static readonly Comparer<MappingEntry> _comparer = Comparer<MappingEntry>.Create(static (a, b) => a.GeneratedSourcePosition.CompareTo(b.GeneratedSourcePosition));

	/// <summary>The version of the source map specification being used.</summary>
	[JsonPropertyName("version")]
	public int Version { get; set; }

	/// <summary>The name of the generated file to which this source map corresponds.</summary>
	[JsonPropertyName("file")]
	public string? File { get; set; }

	/// <summary>The raw, unparsed mappings entry of the source map.</summary>
	[JsonPropertyName("mappings")]
	public string? Mappings { get; set; }

	/// <summary>The list of source files that were the inputs used to generate this output file.</summary>
	[JsonPropertyName("sources")]
	public IReadOnlyList<string>? Sources { get; set; }

	/// <summary>A list of known original names for entries in this file.</summary>
	[JsonPropertyName("names")]
	public IReadOnlyList<string>? Names { get; set; }

	/// <summary>Parsed version of the mappings string that is used for getting original names and source positions.</summary>
	[JsonIgnore]
	public IReadOnlyList<MappingEntry>? ParsedMappings { get; set; }

	/// <summary>A list of content source files. Contains <see langword="null"/> for sources without known content.</summary>
	[JsonPropertyName("sourcesContent")]
	public IReadOnlyList<string?>? SourcesContent { get; set; }

	/// <summary>Prefixes, which were added by the parser to relative names in <see cref="Sources"/>. Merged and combined maps could have several.</summary>
	internal IReadOnlyList<string> SourceRoots { get; init; } = [];

	/// <summary>Json deserialization constructor.</summary>
	public SourceMap()
	{
	}

	/// <summary>
	/// Creates new instance of source map object.
	/// See <a href="https://sourcemaps.info/spec.html"></a> for more details.
	/// </summary>
	public SourceMap(
		int version,
		string? file,
		string? mappings,
		IReadOnlyList<string>? sources,
		IReadOnlyList<string>? names,
		IReadOnlyList<MappingEntry> parsedMappings,
		IReadOnlyList<string?>? sourcesContent)
	{
		Version = version;
		File = file;
		Mappings = mappings;
		Sources = sources;
		Names = names;
		ParsedMappings = parsedMappings;
		SourcesContent = sourcesContent;
	}

	/// <summary>Creates copy fo source map.</summary>
	/// <returns>Returns copy of current source map object.</returns>
	public SourceMap Clone() => new(Version, File, Mappings, Sources, Names, ParsedMappings ?? [], SourcesContent) { SourceRoots = SourceRoots };

	/// <summary>
	/// Applies the mappings of a sub source map to the current source map
	/// Each mapping to the supplied source file is rewritten using the supplied source map
	/// This is useful in situations where we have a to b to c, with mappings ba.map and cb.map
	/// Calling cb.ApplySourceMap(ba) will return mappings from c to a (ca).
	/// <param name="submap">The submap to apply.</param>
	/// <param name="sourceFile">The filename of the source file. If not specified, submap's File property will be used.</param>
	/// <returns>A new source map.</returns>
	/// </summary>
	public SourceMap ApplySourceMap(SourceMap submap, string? sourceFile = null)
	{
		ArgumentNullException.ThrowIfNull(submap);

		if (sourceFile is null)
		{
			if (submap.File is null)
			{
				throw new InvalidOperationException($"{nameof(ApplySourceMap)} expects either the explicit source file to the map, or submap's 'file' property");
			}

			sourceFile = submap.File;
		}

		sourceFile = AddSourceRoot(sourceFile);

		var sources = new HashSet<string>(StringComparer.Ordinal);
		var names = new HashSet<string>(StringComparer.Ordinal);
		var parsedMappings = RemapMappings(submap, sourceFile, sources, names);

		return new SourceMap(
			Version,
			File,
			mappings: null,
			[.. sources],
			[.. names],
			parsedMappings ?? [],
			MergeSourcesContent(submap, sourceFile, sources))
		{
			SourceRoots = [.. SourceRoots.Union(submap.SourceRoots, StringComparer.Ordinal)],
		};
	}

	// caller and submap don't know about the prefix, added by the parser
	private string AddSourceRoot(string sourceFile)
	{
		if (Sources is null || Sources.Contains(sourceFile, StringComparer.Ordinal))
		{
			return sourceFile;
		}

		foreach (var sourceRoot in SourceRoots)
		{
			if (Sources.Contains(sourceRoot + sourceFile, StringComparer.Ordinal))
			{
				return sourceRoot + sourceFile;
			}
		}

		return sourceFile;
	}

	// collect content for sources of the combined map
	private List<string?>? MergeSourcesContent(SourceMap submap, string sourceFile, HashSet<string> sources)
	{
		var contents = new Dictionary<string, string>(StringComparer.Ordinal);

		// intermediate file could have the same name as the original one, but its content is different
		var skipSourceFile = submap.Sources?.Contains(sourceFile, StringComparer.Ordinal) is true;

		foreach (var map in new[] { this, submap })
		{
			for (var i = 0; i < map.Sources?.Count && i < map.SourcesContent?.Count; i++)
			{
				if (map.Sources[i] is { } source
					&& map.SourcesContent[i] is { } content
					&& !(skipSourceFile && map == this && string.Equals(source, sourceFile, StringComparison.Ordinal)))
				{
					contents[source] = content;
				}
			}
		}

		var result = new List<string?>(sources.Count);
		var hasContent = false;
		foreach (var source in sources)
		{
			hasContent |= contents.TryGetValue(source, out var content);
			result.Add(content);
		}

		return hasContent ? result : null;
	}

	// transform mappings in this source map against the supplied submap
	private IReadOnlyList<MappingEntry>? RemapMappings(SourceMap submap, string sourceFile, HashSet<string> sources, HashSet<string> names)
	{
		if (ParsedMappings is null || ParsedMappings.Count is 0)
		{
			return null;
		}

		var parsedMappingsArray = new MappingEntry[ParsedMappings.Count];
		var idx = 0;

		foreach (var mappingEntry in ParsedMappings)
		{
			var newMappingEntry = RemapEntry(mappingEntry, submap, sourceFile);

			// Copy into "Sources" and "Names"
			if (newMappingEntry.OriginalFileName is not null)
			{
				sources.Add(newMappingEntry.OriginalFileName);
			}

			if (newMappingEntry.OriginalName is not null)
			{
				names.Add(newMappingEntry.OriginalName);
			}

			parsedMappingsArray[idx] = newMappingEntry;
			idx++;
		}

		return parsedMappingsArray;
	}

	// rewrite a single mapping entry through the supplied submap
	private static MappingEntry RemapEntry(MappingEntry mappingEntry, SourceMap submap, string sourceFile)
	{
		if (string.Equals(mappingEntry.OriginalFileName, sourceFile, StringComparison.Ordinal) && mappingEntry.OriginalSourcePosition != SourcePosition.NotFound)
		{
			var correspondingSubMapMappingEntry = submap.GetMappingEntryForGeneratedSourcePosition(mappingEntry.OriginalSourcePosition);

			if (correspondingSubMapMappingEntry is { HasSource: true } subMapEntry)
			{
				// Copy the mapping
				return new MappingEntry(
					mappingEntry.GeneratedSourcePosition,
					subMapEntry.OriginalSourcePosition,
					subMapEntry.OriginalName ?? mappingEntry.OriginalName,
					subMapEntry.OriginalFileName ?? mappingEntry.OriginalFileName);
			}
		}

		return mappingEntry;
	}

	/// <summary>
	/// Finds the mapping entry for the generated source position. If no exact match is found, returns the nearest preceding
	/// mapping on the same line, as it covers the code up to the next mapping. If there is no such mapping, it will attempt to return
	/// a mapping from the end of the previous line.
	/// <para>
	/// The original name is returned only when the mapping starts at (or next to) the requested position. More distant mapping
	/// gives a valid position, but its name could belong to another symbol.
	/// </para>
	/// </summary>
	/// <param name="generatedSourcePosition">The location in generated code for which we want to discover a mapping entry.</param>
	/// <returns>A mapping entry that is a close match for the desired generated code location.</returns>
	// :-/ virtual just for test mocks to work
	public virtual MappingEntry? GetMappingEntryForGeneratedSourcePosition(SourcePosition generatedSourcePosition)
	{
		if (ParsedMappings is null)
		{
			return null;
		}

		var mappingEntryToFind = new MappingEntry(generatedSourcePosition);

		var index = ParsedMappings.BinarySearch(mappingEntryToFind, _comparer);

		// If we didn't get an exact match, let's try to return the closest piece of code to the given line
		if (index < 0)
		{
			// The BinarySearch method returns the bitwise complement of the nearest element that is larger than the desired element when there isn't a match.
			// Based on tests with source maps generated with the Closure Compiler, we should consider the closest source position that is smaller than the target value when we don't have a match.
			var correctIndex = ~index - 1;

			if (correctIndex >= 0)
			{
				var entry = ParsedMappings[correctIndex];
				if (entry.GeneratedSourcePosition.IsEqualish(generatedSourcePosition))
				{
					return entry;
				}

				if (entry.GeneratedSourcePosition.Line == generatedSourcePosition.Line)
				{
					return new MappingEntry(entry.GeneratedSourcePosition, entry.OriginalSourcePosition, originalName: null, entry.OriginalFileName);
				}
			}
		}

		return index >= 0 ? ParsedMappings[index] : null;
	}
}
