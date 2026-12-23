using System.Collections.Generic;
using System.IO;
using Acornima;
using Acornima.Ast;
using SourcemapToolkit.SourcemapParser;

namespace SourcemapTools.CallstackDeminifier.Internal;

/// <summary>Internal API.</summary>
public sealed class FunctionMapGenerator : IFunctionMapGenerator
{
	/// <summary>
	/// Returns a FunctionMap describing the locations of every function in the source code.
	/// The functions are to be sorted descending by start position.
	/// </summary>
	IReadOnlyList<FunctionMapEntry>? IFunctionMapGenerator.GenerateFunctionMap(Stream? sourceCodeStream, SourceMap? sourceMap)
	{
		if (sourceCodeStream is null || sourceMap is null)
		{
			return null;
		}

		IReadOnlyList<FunctionMapEntry>? result;
		try
		{
			result = ParseSourceCode(sourceCodeStream, sourceMap);
		}
#pragma warning disable CA1031 // Do not catch general exception types
		catch
#pragma warning restore CA1031 // Do not catch general exception types
		{
			// Failed to parse JavaScript source
			// Continue to regular source map deminification.
			result = null;
		}

		return result;
	}

	/// <summary>Iterates over all the code in the JavaScript file to get a list of all the functions declared in that file.</summary>
	public static IReadOnlyList<FunctionMapEntry> ParseSourceCode(Stream sourceCodeStream, SourceMap sourceMap)
	{
		string sourceCode;
		using (sourceCodeStream)
		using (var sr = new StreamReader(sourceCodeStream))
		{
			sourceCode = sr.ReadToEnd();
		}

		var jsParser = new Parser(new ParserOptions()
		{
			AllowReturnOutsideFunction = true,
#pragma warning disable CS0618 // RegExpParseMode is obsolete; Skip avoids parsing regex literals in minified code
			RegExpParseMode = RegExpParseMode.Skip,
#pragma warning restore CS0618
		});

		var functionFinderVisitor = new FunctionFinderVisitor(sourceMap);
		functionFinderVisitor.Visit(ParseProgram(jsParser, sourceCode));

		return functionFinderVisitor.GetFunctionMap();
	}

	private static Program ParseProgram(Parser parser, string sourceCode)
	{
		try
		{
			return parser.ParseScript(sourceCode);
		}
		catch (ParseErrorException)
		{
			// there is no way to know the type of the source in advance, and import/export are allowed only in modules
			return parser.ParseModule(sourceCode);
		}
	}
}
