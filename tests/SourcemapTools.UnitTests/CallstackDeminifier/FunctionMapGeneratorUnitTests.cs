using System;
using System.Linq;
using NUnit.Framework;
using SourcemapToolkit.SourcemapParser;
using SourcemapToolkit.SourcemapParser.UnitTests;
using SourcemapTools.CallstackDeminifier.Internal;

namespace SourcemapToolkit.CallstackDeminifier.UnitTests;

public class FunctionMapGeneratorUnitTests
{
	[Test]
	public void GenerateFunctionMap_NullSourceMap_ReturnsNull()
	{
		// Arrange
		IFunctionMapGenerator functionMapGenerator = new FunctionMapGenerator();
		var sourceCode = "";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = functionMapGenerator.GenerateFunctionMap(stream, sourceMap: null);

		// Assert
		Assert.That(functionMap, Is.Null);
	}

	[Test]
	public void ParseSourceCode_NoFunctionsInSource_EmptyFunctionList()
	{
		// Arrange
		var sourceCode = "bar();";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Is.Empty);
	}

	[Test]
	public void ParseSourceCode_SingleLineFunctionInSource_CorrectZeroBasedColumnNumbers()
	{
		// Arrange
		var sourceCode = "function foo(){bar();}";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(1));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(9));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(14));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(22));
		}
	}

	[Test]
	public void ParseSourceCode_MultiLineFunctionInSource_CorrectColumnAndZeroBasedLineNumbers()
	{
		// Arrange
		var sourceCode = "function foo()" + Environment.NewLine + "{" + Environment.NewLine + "bar();" + Environment.NewLine + "}";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(1));
		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(9));
			Assert.That(functionMap[0].Start.Line, Is.EqualTo(1));
			Assert.That(functionMap[0].End.Line, Is.EqualTo(3));
			Assert.That(functionMap[0].Start.Column, Is.Zero);
			Assert.That(functionMap[0].End.Column, Is.EqualTo(1));
		}
	}

	[Test]
	public void ParseSourceCode_TwoSingleLineFunctions_TwoFunctionMapEntries()
	{
		// Arrange
		var sourceCode = "function foo(){bar();}function bar(){baz();}";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(31));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(36));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(44));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(9));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(14));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(22));
		}
	}

	[Test]
	public void ParseSourceCode_TwoNestedSingleLineFunctions_TwoFunctionMapEntries()
	{
		// Arrange
		var sourceCode = "function foo(){function bar(){baz();}}";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(24));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(29));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(37));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(9));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(14));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(38));
		}
	}

	[Test]
	public void ParseSourceCode_FunctionAssignedToVariable_FunctionMapEntryGenerated()
	{
		// Arrange
		var sourceCode = "var foo = function(){bar();}";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(1));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(20));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(28));
		}
	}

	[Test]
	public void ParseSourceCode_StaticMethod_FunctionMapEntryGenerated()
	{
		// Arrange
		var sourceCode = "var foo = function(){};foo.bar = function() { baz(); }";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[1].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(23));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(44));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(54));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(20));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(22));
		}
	}

	[Test]
	public void ParseSourceCode_InstanceMethod_FunctionMapEntryGenerated()
	{
		// Arrange
		var sourceCode = "var foo = function(){}; foo.prototype.bar = function () { baz(); }";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[1].Name, Is.EqualTo("prototype"));
			Assert.That(functionMap[0].Bindings[2].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(24));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(56));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(66));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(20));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(22));
		}
	}

	[Test]
	public void ParseSourceCode_InstanceMethodInObjectInitializer_FunctionMapEntryGenerated()
	{
		// Arrange
		var sourceCode = "var foo = function(){}; foo.prototype = { bar: function () { baz(); } }";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(24));
			Assert.That(functionMap[0].Bindings[1].Name, Is.EqualTo("prototype"));
			Assert.That(functionMap[0].Bindings[2].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[2].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[2].SourcePosition.Column, Is.EqualTo(42));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(59));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(69));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(20));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(22));
		}
	}

	[Test]
	public void ParseSourceCode_FunctionAssignedToVariableAndHasName_FunctionMapEntryGeneratedForVariableName()
	{
		// Arrange
		var sourceCode = "var foo = function myCoolFunctionName(){ bar(); }";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(1));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(39));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(49));
		}
	}

	[Test]
	public void ParseSourceCode_StaticMethodAndFunctionHasName_FunctionMapEntryGeneratedForPropertyName()
	{
		// Arrange
		var sourceCode = "var foo = function(){};foo.bar = function myCoolFunctionName() { baz(); }";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[1].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(23));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(63));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(73));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(20));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(22));
		}
	}

	[Test]
	public void ParseSourceCode_InstanceMethodAndFunctionHasName_FunctionMapEntryGeneratedForObjectPrototype()
	{
		// Arrange
		var sourceCode = "var foo = function(){}; foo.prototype.bar = function myCoolFunctionName() { baz(); }";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[1].Name, Is.EqualTo("prototype"));
			Assert.That(functionMap[0].Bindings[2].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(24));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(74));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(84));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(20));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(22));
		}
	}

	[Test]
	public void ParseSourceCode_InstanceMethodWithObjectInitializerAndFunctionHasName_FunctionMapEntryGeneratedForObjectPrototype()
	{
		// Arrange
		var sourceCode = "var foo = function(){}; foo.prototype = { bar: function myCoolFunctionName() { baz(); } }";
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		Assert.That(functionMap, Has.Count.EqualTo(2));

		using (Assert.EnterMultipleScope())
		{
			Assert.That(functionMap[0].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[0].SourcePosition.Column, Is.EqualTo(24));
			Assert.That(functionMap[0].Bindings[1].Name, Is.EqualTo("prototype"));
			Assert.That(functionMap[0].Bindings[2].Name, Is.EqualTo("bar"));
			Assert.That(functionMap[0].Bindings[2].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[0].Bindings[2].SourcePosition.Column, Is.EqualTo(42));
			Assert.That(functionMap[0].Start.Line, Is.Zero);
			Assert.That(functionMap[0].End.Line, Is.Zero);
			Assert.That(functionMap[0].Start.Column, Is.EqualTo(77));
			Assert.That(functionMap[0].End.Column, Is.EqualTo(87));

			Assert.That(functionMap[1].Bindings[0].Name, Is.EqualTo("foo"));
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Line, Is.Zero);
			Assert.That(functionMap[1].Bindings[0].SourcePosition.Column, Is.EqualTo(4));
			Assert.That(functionMap[1].Start.Line, Is.Zero);
			Assert.That(functionMap[1].End.Line, Is.Zero);
			Assert.That(functionMap[1].Start.Column, Is.EqualTo(20));
			Assert.That(functionMap[1].End.Column, Is.EqualTo(22));
		}
	}

	private static SourceMap CreateSourceMapMock() => new(
			0 /* version */,
			default /* file */,
			default /* mappings */,
			default /* sources */,
			default /* names */,
			[] /* parsedMappings */,
			default /* sourcesContent */);

	[TestCase("import a from 'b';export function foo(){a();}", "foo")]
	[TestCase("class Foo{bar(){baz();}}", "Foo.bar")]
	[TestCase("class Foo{bar=()=>{baz();}}", "Foo.bar")]
	[TestCase("class Foo{#bar(){baz();}}", "Foo.#bar")]
	[TestCase("var Foo=class{static #bar=()=>baz()}", "Foo.#bar")]
	public void ParseSourceCode_ModernSyntax_FunctionMapEntryGenerated(string sourceCode, string expectedName)
	{
		// Arrange
		using var stream = UnitTestUtils.StreamFromString(sourceCode);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, CreateSourceMapMock());

		// Assert
		string[] expectedNames = ["." + expectedName];
		Assert.That(functionMap.Select(entry => string.Concat(entry.Bindings.Select(binding => "." + binding.Name))), Is.EqualTo(expectedNames));
	}

	[TestCase("class a{bar(){baz();}}", "Foo", "Foo.bar")]
	[TestCase("class a{#bar(){baz();}}", "Foo", "Foo.#bar")]
	[TestCase("class a{bar=()=>baz()}", "Foo", "Foo.bar")]
	[TestCase("class a{[b](){baz();}}", "Foo", "Foo", Description = "name of the computed member is unknown")]
	[TestCase("class a{bar(){baz();}}", null, null)]
	public void ParseSourceCode_ClassMemberWithoutNameInSourceMap_GeneratedNameIsUsed(string sourceCode, string? className, string? expectedName)
	{
		// Arrange: the class is mapped at column 6, its member at column 8
		using var stream = UnitTestUtils.StreamFromString(sourceCode);
		var sourceMap = new SourceMap(
			version: 3,
			file: null,
			mappings: null,
			sources: ["a.js"],
			names: [],
			parsedMappings:
			[
				new(new SourcePosition(0, 6), new SourcePosition(0, 6), className, "a.js"),
				new(new SourcePosition(0, 8), new SourcePosition(0, 10), originalName: null, "a.js"),
			],
			sourcesContent: null);

		// Act
		var functionMap = FunctionMapGenerator.ParseSourceCode(stream, sourceMap);

		// Assert
		string?[] expectedNames = [expectedName];
		Assert.That(functionMap.Select(entry => entry.DeminifiedMethodName), Is.EqualTo(expectedNames));
	}
}
