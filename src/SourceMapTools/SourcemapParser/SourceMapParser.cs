using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SourcemapTools.SourcemapParser.Internal;

namespace SourcemapToolkit.SourcemapParser;

/// <summary>Source map parser.</summary>
public static class SourceMapParser
{
	/// <summary>
	/// Parses a stream representing a source map into a SourceMap object.
	/// <para>The "sourceRoot" value is added to source names, except absolute ones. Sections of an indexed source map are merged into one map.</para>
	/// </summary>
	public static SourceMap? ParseSourceMap(Stream? sourceMapStream)
	{
		if (sourceMapStream is null)
		{
			return null;
		}

		using (sourceMapStream)
		{
			var json = JsonSerializer.Deserialize(sourceMapStream, SourceMapJsonContext.Default.SourceMapJson);

			return json is null ? null : CreateSourceMap(json);
		}
	}

	private static SourceMap CreateSourceMap(SourceMapJson json)
	{
		if (json.Sections is not null)
		{
			return MergeSections(json, json.Sections);
		}

		// generators often write an empty root when it is not configured
		var sourceRoot = json.SourceRoot is null or "" || json.SourceRoot[^1] is '/' ? json.SourceRoot : json.SourceRoot + "/";
		var sources = AddSourceRoot(json.Sources, sourceRoot);

		return new SourceMap(
			json.Version,
			json.File,
			json.Mappings,
			sources,
			json.Names,
			EnsureSorted(MappingsListParser.ParseMappings(json.Mappings ?? string.Empty, json.Names ?? [], sources ?? [])),
			json.SourcesContent)
		{
			SourceRoots = sourceRoot is null or "" ? [] : [sourceRoot],
		};
	}

	private static IReadOnlyList<string>? AddSourceRoot(IReadOnlyList<string>? sources, string? sourceRoot)
	{
		if (sources is null || sourceRoot is null or "")
		{
			return sources;
		}

		var result = sources.ToList();
		for (var i = 0; i < result.Count; i++)
		{
			// source without a known name is null
			if (result[i] is not null && !IsAbsolute(result[i]))
			{
				result[i] = sourceRoot + result[i];
			}
		}

		return result;
	}

	/// <summary>
	/// Checks if the source name starts with a slash or an URL scheme, e.g. "webpack:///a.js".
	/// ECMA-426 adds the root to such names too, but result is not usable, so other source map libraries don't do it.
	/// </summary>
	private static bool IsAbsolute(string source)
	{
		for (var i = 0; i < source.Length; i++)
		{
			if (source[i] is '/' or ':')
			{
				return source[i] is '/' ? i is 0 : i > 0;
			}
		}

		return false;
	}

	/// <summary>Mappings lookup uses binary search, but the format doesn't require segments to be ordered inside of a line.</summary>
	private static IReadOnlyList<MappingEntry> EnsureSorted(IReadOnlyList<MappingEntry> mappings)
	{
		for (var i = 1; i < mappings.Count; i++)
		{
			if (mappings[i - 1].GeneratedSourcePosition > mappings[i].GeneratedSourcePosition)
			{
				// stable sort: entries with the same position must keep their order
				return [.. mappings.OrderBy(static mapping => mapping.GeneratedSourcePosition)];
			}
		}

		return mappings;
	}

	private static SourceMap MergeSections(SourceMapJson json, IReadOnlyList<SourceMapJsonSection> sections)
	{
		var sources = new List<string>();
		var sourcesContent = new List<string?>();
		var sourceIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
		var names = new List<string>();
		var knownNames = new HashSet<string>(StringComparer.Ordinal);
		var mappings = new List<MappingEntry>();
		var sourceRoots = new HashSet<string>(StringComparer.Ordinal);

		foreach (var section in sections)
		{
			var sectionStart = new SourcePosition(section.Offset.Line, section.Offset.Column);

			if (section.Map is null)
			{
				// there is no information about this code, but it doesn't belong to the previous section
				AddSectionMappings(mappings, sectionStart, []);
				continue;
			}

			var map = CreateSourceMap(section.Map);

			for (var i = 0; i < map.Sources?.Count; i++)
			{
				var source = map.Sources[i];
				if (source is null)
				{
					continue;
				}

				if (!sourceIndexes.TryGetValue(source, out var index))
				{
					index = sources.Count;
					sourceIndexes.Add(source, index);
					sources.Add(source);
					sourcesContent.Add(null);
				}

				sourcesContent[index] ??= i < map.SourcesContent?.Count ? map.SourcesContent[i] : null;
			}

			names.AddRange((map.Names ?? []).Where(knownNames.Add));
			sourceRoots.UnionWith(map.SourceRoots);

			AddSectionMappings(mappings, sectionStart, map.ParsedMappings ?? []);
		}

		return new SourceMap(
			json.Version,
			json.File,
			mappings: null,
			sources,
			names,
			EnsureSorted(mappings),
			sourcesContent.Exists(static content => content is not null) ? sourcesContent : null)
		{
			SourceRoots = [.. sourceRoots],
		};
	}

	private static void AddSectionMappings(List<MappingEntry> mappings, SourcePosition sectionStart, IReadOnlyList<MappingEntry> sectionMappings)
	{
		if (mappings.Count > 0
			&& mappings[^1].GeneratedSourcePosition.Line == sectionStart.Line
			&& (sectionMappings.Count is 0 || sectionMappings[0].GeneratedSourcePosition != new SourcePosition(0, 0)))
		{
			// entry without source ends the last mapping of the previous section
			mappings.Add(new MappingEntry(sectionStart));
		}

		foreach (var mapping in sectionMappings)
		{
			var position = mapping.GeneratedSourcePosition;

			mappings.Add(new MappingEntry(
				new SourcePosition(
					position.Line + sectionStart.Line,
					// only the first line of the section starts in the middle of the generated line
					position.Line is 0 ? position.Column + sectionStart.Column : position.Column),
				mapping.OriginalSourcePosition,
				mapping.OriginalName,
				mapping.OriginalFileName));
		}
	}
}
