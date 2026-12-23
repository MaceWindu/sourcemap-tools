using System;
using System.Collections.Generic;
using SourcemapToolkit.SourcemapParser;

namespace SourcemapTools.SourcemapParser.Internal;

/// <summary>Class to track the internal state during source map serialize.</summary>
public sealed class MappingGenerateState(IReadOnlyList<string> names, IReadOnlyList<string> sources)
{
	private Dictionary<string, int>? _nameIndexes;
	private Dictionary<string, int>? _sourceIndexes;

	/// <summary>Last location of the code in the transformed code.</summary>
	internal SourcePosition LastGeneratedPosition { get; private set; }

	/// <summary>Last location of the code in the source code.</summary>
	internal SourcePosition LastOriginalPosition { get; set; }

	/// <summary>List that contains the symbol names.</summary>
	public IReadOnlyList<string> Names { get; } = names;

	/// <summary>List that contains the file sources.</summary>
	public IReadOnlyList<string> Sources { get; } = sources;

	/// <summary>Index of last file source.</summary>
	internal int LastSourceIndex { get; set; }

	/// <summary>Index of last symbol name.</summary>
	internal int LastNameIndex { get; set; }

	/// <summary>Returns index of symbol name or -1 for unknown name.</summary>
	internal int GetNameIndex(string name) => GetIndex(ref _nameIndexes, Names, name);

	/// <summary>Returns index of file source or -1 for unknown source.</summary>
	internal int GetSourceIndex(string source) => GetIndex(ref _sourceIndexes, Sources, source);

	private static int GetIndex(ref Dictionary<string, int>? indexes, IReadOnlyList<string> values, string value)
	{
		if (indexes is not null
			&& indexes.TryGetValue(value, out var index)
			&& index < values.Count
			&& string.Equals(values[index], value, StringComparison.Ordinal))
		{
			return index;
		}

		// first call, or the caller has changed the list since the last one
		indexes = CreateIndexes(values);

		return indexes.TryGetValue(value, out index) ? index : -1;
	}

	private static Dictionary<string, int> CreateIndexes(IReadOnlyList<string> values)
	{
		var indexes = new Dictionary<string, int>(values.Count, StringComparer.Ordinal);

		// go backward to keep the first index for duplicate values
		for (var i = values.Count - 1; i >= 0; i--)
		{
			if (values[i] is not null)
			{
				indexes[values[i]] = i;
			}
		}

		return indexes;
	}

	/// <summary>Whether this is the first segment in current line.</summary>
	public bool IsFirstSegment { get; set; } = true;

	/// <summary>Internal API.</summary>
	public void AdvanceLastGeneratedPositionLine() => LastGeneratedPosition = new SourcePosition(LastGeneratedPosition.Line + 1, 0);

	/// <summary>Internal API.</summary>
	public void UpdateLastGeneratedPositionColumn(int zeroBasedColumnNumber) => LastGeneratedPosition = new SourcePosition(LastGeneratedPosition.Line, zeroBasedColumnNumber);
}
