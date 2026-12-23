using SourcemapToolkit.CallstackDeminifier;
using SourcemapToolkit.SourcemapParser;

namespace SourcemapTools.CallstackDeminifier.Internal;

/// <summary>This class is responsible for providing the source map that corresponds to a given JavaScript file.</summary>
internal sealed class SourceMapStore : ISourceMapStore
{
	private readonly ISourceMapProvider _sourceMapProvider;
	private readonly KeyValueCache<string, SourceMap> _sourceMapCache;

	public SourceMapStore(ISourceMapProvider sourceMapProvider)
	{
		_sourceMapProvider = sourceMapProvider;
		_sourceMapCache = new KeyValueCache<string, SourceMap>(LoadSourceMap);
	}

	private SourceMap? LoadSourceMap(string sourceCodeUrl)
	{
		var sourceMap = SourceMapParser.ParseSourceMap(_sourceMapProvider.GetSourceMapContentsForCallstackUrl(sourceCodeUrl));

		// text of the original sources is not needed here, but could take most of the cache memory
		sourceMap?.SourcesContent = null;

		return sourceMap;
	}

	/// <summary>
	/// Returns a source map for the given URL. If the source map is not already available,
	/// it is obtained from the API consumer using the provided ISourceMapProvider.
	/// Once a source map is generated, the value is cached in memory for future usages.
	/// </summary>
	/// <param name="sourceCodeUrl">The URL of the file for which a function map is required.</param>
	SourceMap? ISourceMapStore.GetSourceMapForUrl(string? sourceCodeUrl) => sourceCodeUrl is null ? null : _sourceMapCache.GetValue(sourceCodeUrl);
}
