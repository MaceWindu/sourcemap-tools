using System;
using System.Collections.Generic;
using System.Globalization;
using SourcemapToolkit.SourcemapParser;
using SourcemapTools.SourcemapParser.Internal;

namespace SourcemapToolkit.CallstackDeminifier;

/// <summary>
/// Class used to parse a JavaScript stack trace
/// string into a list of StackFrame objects.
/// </summary>
public sealed class StackTraceParser : IStackTraceParser
{
	private const string ChromeFramePrefix = "at ";
	private const string FirefoxUrlPrefix = "@http";

	// "at eval (eval at foo (http://localhost/a.js:1:20), <anonymous>:3:4)": the last position belongs to the evaluated code
	private const string ChromeEvalPosition = "), <anonymous>:";

	// "foo@http://localhost/a.js line 1 > eval:3:4"
	private const string FirefoxEvalMarker = " > ";

	/// <summary>Texts between method name and location, starting from the most specific one: method name could contain parentheses.</summary>
	private static readonly string[] _chromeLocationPrefixes = [" (eval at ", " (http", " (", " http"];

	private static readonly string[] _scriptExtensions = [".js", ".mjs", ".cjs"];

	/// <summary>
	/// Generates a list of StackFrame objects based on the input stack trace.
	/// This method normalizes differences between different browsers.
	/// The source positions in the parsed stack frames will be normalized so they
	/// are zero-based instead of one-based to align with the rest of the library.
	/// </summary>
	/// <returns>
	/// Returns a list of StackFrame objects corresponding to the stackTraceString.
	/// Any parts of the stack trace that could not be parsed are excluded from
	/// the result. Does not ever return null.
	/// </returns>
	/// <remarks>This override drops the Message out parameter for backward compatibility.</remarks>
	IReadOnlyList<StackFrame> IStackTraceParser.ParseStackTrace(string stackTraceString) => ParseStackTrace(stackTraceString, out _);

	/// <summary>
	/// Generates a list of StackFrame objects based on the input stack trace.
	/// This method normalizes differences between different browsers.
	/// The source positions in the parsed stack frames will be normalized so they
	/// are zero-based instead of one-based to align with the rest of the library.
	/// </summary>
	/// <returns>
	/// Returns a list of StackFrame objects corresponding to the stackTraceString.
	/// Any parts of the stack trace that could not be parsed are excluded from
	/// the result. Does not ever return null.
	/// </returns>
	public IReadOnlyList<StackFrame> ParseStackTrace(string stackTraceString, out string? message)
	{
		ArgumentNullException.ThrowIfNull(stackTraceString);

		message = null;

		var stackFrameStrings = stackTraceString.SplitFast('\n');

		var startingIndex = 0;

		var firstFrame = stackFrameStrings[0];
		if (!IsStackFrame(firstFrame))
		{
			message = firstFrame.Trim();
			startingIndex = 1;
		}

		var stackTrace = new List<StackFrame>(stackFrameStrings.Length - startingIndex);

		for (var i = startingIndex; i < stackFrameStrings.Length; i++)
		{
			var parsedStackFrame = TryParseSingleStackFrame(stackFrameStrings[i]);

			if (parsedStackFrame is not null)
			{
				stackTrace.Add(parsedStackFrame);
			}
		}

		return stackTrace;
	}

	/// <summary>Checks if the first line of the stack trace is a stack frame and not an error message, which could contain anything.</summary>
	private static bool IsStackFrame(string line)
	{
		if (line.StartsWith(" ", StringComparison.Ordinal) || line.StartsWith("\t", StringComparison.Ordinal))
		{
			return true;
		}

		var isChromeFrame = line.StartsWith(ChromeFramePrefix, StringComparison.Ordinal);

		// Firefox doesn't add message to the stack trace
		if (isChromeFrame || line.IndexOf(FirefoxUrlPrefix, StringComparison.Ordinal) != -1)
		{
			if (FindPosition(line, line.Length) is not null)
			{
				return true;
			}
		}

		// frames of built-in functions have no position
		var trimmedLine = line.TrimEnd();
		return isChromeFrame
			&& (trimmedLine.EndsWith("(<anonymous>)", StringComparison.Ordinal) || trimmedLine.EndsWith("(native)", StringComparison.Ordinal));
	}

	/// <summary>Given a single stack frame, extract the method name.</summary>
	private static string? TryExtractMethodNameFromFrame(string frame)
	{
		string? methodName = null;

		// Firefox has stackframes in the form: "c@http://localhost:19220/crashcauser.min.js:1:34"
		var atSymbolIndex = frame.IndexOf(FirefoxUrlPrefix, StringComparison.Ordinal);
		if (atSymbolIndex != -1)
		{
			methodName = frame[..atSymbolIndex].Trim();
		}
		else
		{
			// Chrome and IE11 have stackframes in the form: " at d (http://chrisgocallstack.azurewebsites.net/crashcauser.min.js:1:75)"
			// or, without method name: " at http://chrisgocallstack.azurewebsites.net/crashcauser.min.js:1:75"
			var trimmedFrame = frame.TrimStart();
			if (trimmedFrame.StartsWith(ChromeFramePrefix, StringComparison.Ordinal)
				&& !trimmedFrame.StartsWith(ChromeFramePrefix + "http://", StringComparison.Ordinal)
				&& !trimmedFrame.StartsWith(ChromeFramePrefix + "https://", StringComparison.Ordinal))
			{
				var urlIndex = -1;
				for (var i = 0; i < _chromeLocationPrefixes.Length && urlIndex == -1; i++)
				{
					urlIndex = trimmedFrame.IndexOf(_chromeLocationPrefixes[i], StringComparison.Ordinal);
				}

				if (urlIndex >= ChromeFramePrefix.Length)
				{
					methodName = trimmedFrame[ChromeFramePrefix.Length..urlIndex].Trim();
				}
			}
		}

		return string.IsNullOrWhiteSpace(methodName) ? null : methodName;
	}

	/// <summary>
	/// Parses a string representing a single stack frame into a StackFrame object.
	/// <para>Frame of a code executed by "eval" gets position of the "eval" call, or <see cref="SourcePosition.NotFound"/> if browser doesn't provide it.</para>
	/// </summary>
	public static StackFrame? TryParseSingleStackFrame(string frame)
	{
		ArgumentNullException.ThrowIfNull(frame);

		// Stack trace is an untrusted input, so all lookups below must have linear complexity.
		// Everything between the script extension and the position is ignored, e.g. "script.js?v=1:10:20".
		var evalPositionIndex = frame.LastIndexOf(ChromeEvalPosition, StringComparison.Ordinal);
		if (FindPosition(frame, evalPositionIndex == -1 ? frame.Length : evalPositionIndex) is not var (positionIndex, line, column))
		{
			return null;
		}

		var filePath = TryExtractFilePath(frame, positionIndex);
		if (filePath is null)
		{
			return null;
		}

		var fileNameStart = frame.LastIndexOf('/', positionIndex) + 1;
		if (frame.IndexOf(FirefoxEvalMarker, fileNameStart, positionIndex - fileNameStart, StringComparison.Ordinal) != -1)
		{
			// only the line of the eval call is known, it is not enough to find a mapping
			return new StackFrame(TryExtractMethodNameFromFrame(frame), filePath, SourcePosition.NotFound);
		}

		// The browser provides one-based line and column numbers, but the
		// rest of this library uses zero-based values. Normalize to make
		// the stack frames zero based.
		return new StackFrame(TryExtractMethodNameFromFrame(frame), filePath, new SourcePosition(line - 1, column - 1));
	}

	/// <summary>Finds the last ":line:column" group after the last slash in the first <paramref name="end"/> characters.</summary>
	/// <returns>Returns index of the group and its numbers or <see langword="null"/> if it is missing or contains too big numbers.</returns>
	private static (int Index, int Line, int Column)? FindPosition(string frame, int end)
	{
		// number to the right of the current character, when it has a colon before it
		var columnStart = -1;
		var columnEnd = -1;

		for (var i = end - 1; i >= 0 && frame[i] is not '/'; i--)
		{
			if (IsDigit(frame[i]))
			{
				continue;
			}

			// [i + 1, end) contains digits only
			var hasNumber = frame[i] is ':' && end > i + 1;
			if (hasNumber && columnStart != -1)
			{
				return TryParseNumber(frame, i + 1, end, out var line) && TryParseNumber(frame, columnStart, columnEnd, out var column) ? (i, line, column) : null;
			}

			columnStart = hasNumber ? i + 1 : -1;
			columnEnd = end;
			end = i;
		}

		return null;
	}

	/// <summary>Extracts path, which ends with a script extension, from the text before the position.</summary>
	private static string? TryExtractFilePath(string frame, int positionIndex)
	{
		// file name can't contain slashes, so extension must be located after the last one
		var fileNameStart = frame.LastIndexOf('/', positionIndex) + 1;
		var pathStart = fileNameStart;
		var pathEnd = -1;

		while (pathStart > 0 && !IsPathDelimiter(frame[pathStart - 1]))
		{
			pathStart--;
		}

		for (var i = fileNameStart; i < positionIndex; i++)
		{
			if (IsPathDelimiter(frame[i]))
			{
				if (pathEnd != -1)
				{
					break;
				}

				pathStart = i + 1;
			}
			else if (frame[i] is '.')
			{
				var extensionLength = GetScriptExtensionLength(frame, i);
				if (extensionLength > 0 && i + extensionLength <= positionIndex)
				{
					pathEnd = i + extensionLength;
				}
			}
		}

		return pathEnd == -1 ? null : frame[pathStart..pathEnd];
	}

	/// <summary>Returns length of .js, .mjs or .cjs extension at the specified position or 0.</summary>
	private static int GetScriptExtensionLength(string frame, int index)
	{
		foreach (var extension in _scriptExtensions)
		{
			if (string.CompareOrdinal(frame, index, extension, 0, extension.Length) is 0)
			{
				return extension.Length;
			}
		}

		return 0;
	}

	private static bool IsPathDelimiter(char character) => character is '@' or '(' || char.IsWhiteSpace(character);

	private static bool IsDigit(char character) => character is >= '0' and <= '9';

	private static bool TryParseNumber(string frame, int start, int end, out int value)
		=> int.TryParse(frame[start..end], NumberStyles.None, CultureInfo.InvariantCulture, out value);
}
