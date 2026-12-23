using System;
using System.Collections.Generic;
using SourcemapToolkit.SourcemapParser;

namespace SourcemapTools.CallstackDeminifier.Internal;

/// <summary>Internal API.</summary>
public static class SourceMapExtensions
{
	/// <summary>Gets the original name corresponding to a function based on the information provided in the source map.</summary>
	public static string? GetDeminifiedMethodName(this SourceMap sourceMap, IReadOnlyList<BindingInformation> bindings)
	{
		ArgumentNullException.ThrowIfNull(sourceMap);
		ArgumentNullException.ThrowIfNull(bindings);

		if (bindings.Count > 0)
		{
			var entryNames = new List<string>();

			foreach (var binding in bindings)
			{
				var entry = sourceMap.GetMappingEntryForGeneratedSourcePosition(binding.SourcePosition);
				if (entry?.OriginalName is { } originalName)
				{
					entryNames.Add(originalName);
				}
				else if (binding.IsClassMember && entryNames.Count > 0)
				{
					// name of the class alone would hide the name of its member
					entryNames.Add(binding.Name);
				}
			}

			// // The object name already contains the method name, so do not append it
			if (entryNames.Count > 1
				&& entryNames[^2].Length > entryNames[^1].Length
				&& entryNames[^2].EndsWith(entryNames[^1], StringComparison.Ordinal)
				&& entryNames[^2][entryNames[^2].Length - 1 - entryNames[^1].Length] == '.')
			{
				entryNames.RemoveAt(entryNames.Count - 1);
			}

			if (entryNames.Count > 2 && string.Equals(entryNames[^2], "prototype", StringComparison.Ordinal))
			{
				entryNames.RemoveAt(entryNames.Count - 2);
			}

			if (entryNames.Count > 0)
			{
#pragma warning disable MA0089 // netstandard2.0 has no overload with char
				return string.Join(".", entryNames);
#pragma warning restore MA0089
			}
		}

		return null;
	}
}
