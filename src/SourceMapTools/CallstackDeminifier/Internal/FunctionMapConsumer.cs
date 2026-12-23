using System.Collections.Generic;
using SourcemapToolkit.SourcemapParser;

namespace SourcemapTools.CallstackDeminifier.Internal;

/// <summary>Internal API.</summary>
public sealed class FunctionMapConsumer : IFunctionMapConsumer
{
	/// <summary>Finds the JavaScript function that wraps the given source location.</summary>
	/// <param name="sourcePosition">The location of the code around which we wish to find a wrapping function.</param>
	/// <param name="functionMap">The function map, sorted in decreasing order by start source position, that represents the file containing the code of interest.</param>
	FunctionMapEntry? IFunctionMapConsumer.GetWrappingFunctionForSourceLocation(
		SourcePosition sourcePosition,
		IReadOnlyList<FunctionMapEntry> functionMap)
	{
		foreach (var mapEntry in functionMap)
		{
			// start is a part of the function: body of an arrow function without braces starts with executable code
			if (mapEntry.Start <= sourcePosition && mapEntry.End > sourcePosition)
			{
				return mapEntry;
			}
		}

		return null;
	}
}
