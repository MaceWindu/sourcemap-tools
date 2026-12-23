using System.Collections.Generic;
using NUnit.Framework;
using SourcemapToolkit.SourcemapParser;
using SourcemapTools.CallstackDeminifier.Internal;

namespace SourcemapToolkit.CallstackDeminifier.UnitTests;

public class StackFrameDeminifierUnitTests
{
	private static IStackFrameDeminifier GetStackFrameDeminifierWithMockDependencies(ISourceMapStore? sourceMapStore = null, IFunctionMapStore? functionMapStore = null, IFunctionMapConsumer? functionMapConsumer = null, bool useSimpleStackFrameDeminifier = false)
	{
		sourceMapStore ??= new ISourceMapStoreMock(_ => null);

		functionMapStore ??= new IFunctionMapStoreMock(_ => null);

		functionMapConsumer ??= new IFunctionMapConsumerMock((x, y) => null);

		return useSimpleStackFrameDeminifier
			? new MethodNameStackFrameDeminifier(functionMapStore, functionMapConsumer)
			: new StackFrameDeminifier(sourceMapStore, functionMapStore, functionMapConsumer);
	}

	[Test]
	public void DeminifyStackFrame_StackFrameNullProperties_DoesNotThrowException([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var stackFrame = new StackFrame(methodName: null);
		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies();

		// Act
		var stackFrameDeminification = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.MethodName, Is.Null);
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.SourcePosition, Is.EqualTo(SourcePosition.NotFound));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.FilePath, Is.Null);
		}
	}

	[Test]
	public void SimpleStackFrameDeminifierDeminifyStackFrame_FunctionMapReturnsNull_NoFunctionMapDeminificationError([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var filePath = "foo";
		var stackFrame = new StackFrame(methodName: null) { FilePath = filePath };
		var functionMapStore = new IFunctionMapStoreMock(_ => null);

		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(functionMapStore: functionMapStore, useSimpleStackFrameDeminifier: true);

		// Act
		var stackFrameDeminification = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(stackFrameDeminification.DeminificationError, Is.EqualTo(DeminificationError.NoSourceCodeProvided));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.MethodName, Is.Null);
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.SourcePosition, Is.EqualTo(SourcePosition.NotFound));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.FilePath, Is.Null);
		}
	}

	[Test]
	public void SimpleStackFrameDeminifierDeminifyStackFrame_GetWRappingFunctionForSourceLocationReturnsNull_NoWrappingFunctionDeminificationError([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var filePath = "foo";
		var stackFrame = new StackFrame(methodName: null) { FilePath = filePath };
		var functionMapStore = new IFunctionMapStoreMock(x => string.Equals(x, filePath, System.StringComparison.Ordinal) ? new List<FunctionMapEntry>() : null);
		var functionMapConsumer = new IFunctionMapConsumerMock((x, y) => null);

		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(functionMapStore: functionMapStore, functionMapConsumer: functionMapConsumer, useSimpleStackFrameDeminifier: true);

		// Act
		var stackFrameDeminification = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(stackFrameDeminification.DeminificationError, Is.EqualTo(DeminificationError.NoWrappingFunctionFound));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.MethodName, Is.Null);
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.SourcePosition, Is.EqualTo(SourcePosition.NotFound));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.FilePath, Is.Null);
		}
	}

	[Test]
	public void SimpleStackFrameDeminifierDeminifyStackFrame_WrappingFunctionFound_NoDeminificationError([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var filePath = "foo";
		var wrappingFunctionMapEntry = CreateFunctionMapEntry("DeminifiedFoo");
		var stackFrame = new StackFrame(methodName: null) { FilePath = filePath };
		var functionMapStore = new IFunctionMapStoreMock(x => string.Equals(x, filePath, System.StringComparison.Ordinal) ? new List<FunctionMapEntry>() : null);
		var functionMapConsumer = new IFunctionMapConsumerMock((x, y) => wrappingFunctionMapEntry);

		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(functionMapStore: functionMapStore, functionMapConsumer: functionMapConsumer, useSimpleStackFrameDeminifier: true);

		// Act
		var stackFrameDeminification = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(stackFrameDeminification.DeminificationError, Is.EqualTo(DeminificationError.None));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.MethodName, Is.EqualTo(wrappingFunctionMapEntry.DeminifiedMethodName));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.SourcePosition, Is.EqualTo(SourcePosition.NotFound));
		}
		Assert.That(stackFrameDeminification.DeminifiedStackFrame.FilePath, Is.Null);
	}

	[Test]
	public void StackFrameDeminifierDeminifyStackFrame_SourceMapProviderReturnsNull_NoSourcemapProvidedError([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var filePath = "foo";
		var wrappingFunctionMapEntry = CreateFunctionMapEntry(deminifiedMethodName: "DeminifiedFoo");
		var stackFrame = new StackFrame(methodName: null) { FilePath = filePath };
		var functionMapStore = new IFunctionMapStoreMock(x => string.Equals(x, filePath, System.StringComparison.Ordinal) ? new List<FunctionMapEntry>() : null);
		var functionMapConsumer = new IFunctionMapConsumerMock((x, y) => wrappingFunctionMapEntry);

		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(functionMapStore: functionMapStore, functionMapConsumer: functionMapConsumer);

		// Act
		var stackFrameDeminification = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(stackFrameDeminification.DeminificationError, Is.EqualTo(DeminificationError.NoSourceMap));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.MethodName, Is.EqualTo(wrappingFunctionMapEntry.DeminifiedMethodName));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.SourcePosition, Is.EqualTo(SourcePosition.NotFound));
		}
		Assert.That(stackFrameDeminification.DeminifiedStackFrame.FilePath, Is.Null);
	}

	[Test]
	public void StackFrameDeminifierDeminifyStackFrame_SourceMapParsingNull_SourceMapFailedToParseError([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var filePath = "foo";
		var wrappingFunctionMapEntry = CreateFunctionMapEntry(deminifiedMethodName: "DeminifiedFoo");
		var stackFrame = new StackFrame(methodName: null) { FilePath = filePath };
		var functionMapStore = new IFunctionMapStoreMock(x => string.Equals(x, filePath, System.StringComparison.Ordinal) ? new List<FunctionMapEntry>() : null);
		var functionMapConsumer = new IFunctionMapConsumerMock((x, y) => wrappingFunctionMapEntry);
		var sourceMapStore = new ISourceMapStoreMock(_ => CreateSourceMap());

		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(sourceMapStore: sourceMapStore, functionMapStore: functionMapStore, functionMapConsumer: functionMapConsumer);

		// Act
		var stackFrameDeminification = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(stackFrameDeminification.DeminificationError, Is.EqualTo(DeminificationError.NoMatchingMappingInSourceMap));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.MethodName, Is.EqualTo(wrappingFunctionMapEntry.DeminifiedMethodName));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.SourcePosition, Is.EqualTo(SourcePosition.NotFound));
		}
		Assert.That(stackFrameDeminification.DeminifiedStackFrame.FilePath, Is.Null);
	}

	[Test]
	public void StackFrameDeminifierDeminifyStackFrame_SourceMapGeneratedMappingEntryNull_NoMatchingMappingInSourceMapError([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var filePath = "foo";
		var wrappingFunctionMapEntry = CreateFunctionMapEntry(deminifiedMethodName: "DeminifiedFoo");
		var stackFrame = new StackFrame(methodName: null) { FilePath = filePath };
		var functionMapStore = new IFunctionMapStoreMock(x => string.Equals(x, filePath, System.StringComparison.Ordinal) ? new List<FunctionMapEntry>() : null);
		var sourceMap = CreateSourceMap([]);
		var sourceMapStore = new ISourceMapStoreMock(_ => sourceMap);

		var functionMapConsumer = new IFunctionMapConsumerMock((x, y) => wrappingFunctionMapEntry);

		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(sourceMapStore: sourceMapStore, functionMapStore: functionMapStore, functionMapConsumer: functionMapConsumer);

		// Act
		var stackFrameDeminification = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(stackFrameDeminification.DeminificationError, Is.EqualTo(DeminificationError.NoMatchingMappingInSourceMap));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.MethodName, Is.EqualTo(wrappingFunctionMapEntry.DeminifiedMethodName));
			Assert.That(stackFrameDeminification.DeminifiedStackFrame.SourcePosition, Is.EqualTo(SourcePosition.NotFound));
		}
		Assert.That(stackFrameDeminification.DeminifiedStackFrame.FilePath, Is.Null);
	}

	private static FunctionMapEntry CreateFunctionMapEntry(string deminifiedMethodName) => new(
		[],
		deminifiedMethodName,
		default,
		default);

	private static SourceMap CreateSourceMap(List<MappingEntry>? parsedMappings = null) => new(
		default,
		default,
		default,
		default,
		default,
		parsedMappings ?? [],
		default);

	[Test]
	public void StackFrameDeminifierDeminifyStackFrame_NoWrappingFunction_PositionIsStillMapped([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var stackFrame = new StackFrame(methodName: null, "foo", new SourcePosition(0, 7));
		var functionMapStore = new IFunctionMapStoreMock(_ => []);
		var sourceMap = CreateSourceMap([new(new SourcePosition(0, 7), new SourcePosition(3, 4), originalName: null, "original.js")]);
		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(new ISourceMapStoreMock(_ => sourceMap), functionMapStore);

		// Act
		var result = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.DeminificationError, Is.EqualTo(DeminificationError.NoWrappingFunctionFound));
			Assert.That(result.DeminifiedStackFrame.FilePath, Is.EqualTo("original.js"));
			Assert.That(result.DeminifiedStackFrame.SourcePosition, Is.EqualTo(new SourcePosition(3, 4)));
		}
	}

	[Test]
	public void StackFrameDeminifierDeminifyStackFrame_NearestPrecedingMapping_NameIsNotBorrowed([Values] bool preferSourceMapsSymbols)
	{
		// Arrange
		var stackFrame = new StackFrame(methodName: null, "foo", new SourcePosition(0, 30));
		var sourceMap = CreateSourceMap([new(new SourcePosition(0, 7), new SourcePosition(3, 4), "neighbour", "original.js")]);
		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(new ISourceMapStoreMock(_ => sourceMap));

		// Act
		var result = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.DeminificationError, Is.EqualTo(DeminificationError.None));
			Assert.That(result.DeminifiedStackFrame.SourcePosition, Is.EqualTo(new SourcePosition(3, 4)));
			Assert.That(result.DeminifiedStackFrame.MethodName, Is.Null);
			Assert.That(result.DeminifiedSymbolName, Is.Null);
		}
	}

	[Test]
	public void StackFrameDeminifierDeminifyStackFrame_PositionWithoutSource_NoMatchingMappingInSourceMapError([Values] bool preferSourceMapsSymbols)
	{
		// Arrange: segment without source marks generated code which has no original position
		var stackFrame = new StackFrame(methodName: null, "foo", new SourcePosition(0, 7));
		var sourceMap = CreateSourceMap([new(new SourcePosition(0, 7))]);
		var stackFrameDeminifier = GetStackFrameDeminifierWithMockDependencies(new ISourceMapStoreMock(_ => sourceMap));

		// Act
		var result = stackFrameDeminifier.DeminifyStackFrame(stackFrame, callerSymbolName: null, preferSourceMapsSymbols);

		// Assert
		Assert.That(result.DeminificationError, Is.EqualTo(DeminificationError.NoMatchingMappingInSourceMap));
	}
}
