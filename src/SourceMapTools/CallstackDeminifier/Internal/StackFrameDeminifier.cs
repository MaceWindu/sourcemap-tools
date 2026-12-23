using SourcemapToolkit.CallstackDeminifier;

namespace SourcemapTools.CallstackDeminifier.Internal;

/// <summary>
/// Class responsible for deminifying a single stack frame in a minified stack trace.
/// This method of deminification relies on a source map being available at runtime.
/// Since source maps take up a large amount of memory, this class consumes considerably
/// more memory than SimpleStackFrame Deminifier during runtime.
/// </summary>
public sealed class StackFrameDeminifier(ISourceMapStore sourceMapStore) : IStackFrameDeminifier
{
	private readonly ISourceMapStore _sourceMapStore = sourceMapStore;
	private readonly IStackFrameDeminifier? _methodNameDeminifier;

	/// <summary>Internal API.</summary>
	public StackFrameDeminifier(ISourceMapStore sourceMapStore, IFunctionMapStore functionMapStore, IFunctionMapConsumer functionMapConsumer)
		: this(sourceMapStore)
	{
		_methodNameDeminifier = new MethodNameStackFrameDeminifier(functionMapStore, functionMapConsumer);
	}

	/// <summary>This method will deminify a single stack from from a minified stack trace.</summary>
	/// <returns>Returns a StackFrameDeminificationResult that contains a stack trace that has been translated to the original source code. The DeminificationError Property indicates if the StackFrame could not be deminified. DeminifiedStackFrame will not be null, but any properties of DeminifiedStackFrame could be null if the value could not be extracted. </returns>
	StackFrameDeminificationResult IStackFrameDeminifier.DeminifyStackFrame(StackFrame stackFrame, string? callerSymbolName, bool preferSourceMapsSymbols)
	{
		var sourceMap = _sourceMapStore.GetSourceMapForUrl(stackFrame.FilePath);
		var generatedSourcePosition = stackFrame.SourcePosition;

		StackFrameDeminificationResult? result = null;
		if (_methodNameDeminifier is not null)
		{
			result = _methodNameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName, preferSourceMapsSymbols: false);
		}

		if (result is null || result.DeminificationError is DeminificationError.NoSourceCodeProvided)
		{
			result = new StackFrameDeminificationResult(
				DeminificationError.None,
				new StackFrame(callerSymbolName));
		}

		// code outside of any function still has the original position
		if (result.DeminificationError is DeminificationError.None or DeminificationError.NoWrappingFunctionFound)
		{
			var generatedSourcePositionMappingEntry =
				sourceMap?.GetMappingEntryForGeneratedSourcePosition(generatedSourcePosition);

			if (generatedSourcePositionMappingEntry is { HasSource: true } entry)
			{
				if (preferSourceMapsSymbols)
				{
					result.DeminifiedStackFrame.MethodName = entry.OriginalName;
				}

				result.DeminifiedStackFrame.FilePath = entry.OriginalFileName;
				result.DeminifiedStackFrame.SourcePosition = entry.OriginalSourcePosition;
				result.DeminifiedSymbolName = entry.OriginalName;
			}
			else if (result.DeminificationError is DeminificationError.None)
			{
				result.DeminificationError = sourceMap is null ? DeminificationError.NoSourceMap : DeminificationError.NoMatchingMappingInSourceMap;
			}
		}

		return result;
	}
}
