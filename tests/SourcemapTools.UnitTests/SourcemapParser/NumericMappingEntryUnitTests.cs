using System.Collections.Generic;
using NUnit.Framework;
using SourcemapTools.SourcemapParser.Internal;

namespace SourcemapToolkit.SourcemapParser.UnitTests;

public class NumericMappingEntryUnitTests
{
	[Test]
	public void ToMappingEntry_ContainsGeneratedSourcePosition_CorrectMappingEntryFieldsPopulated()
	{
		// Arrange
		var numericMappingEntry = new NumericMappingEntry(13, 12, OriginalSourceFileIndex: null, OriginalLineNumber: null, OriginalColumnNumber: null, OriginalNameIndex: null);
		var names = new List<string>();
		var sources = new List<string>();

		// Act
		var mappingEntry = numericMappingEntry.ToMappingEntry(names, sources);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(mappingEntry.GeneratedSourcePosition.Column, Is.EqualTo(12));
			Assert.That(mappingEntry.GeneratedSourcePosition.Line, Is.EqualTo(13));
			Assert.That(mappingEntry.OriginalSourcePosition, Is.EqualTo(SourcePosition.NotFound));
		}
		using (Assert.EnterMultipleScope())
		{
			Assert.That(mappingEntry.OriginalFileName, Is.Null);
			Assert.That(mappingEntry.OriginalName, Is.Null);
		}
	}

	[Test]
	public void ToMappingEntry_ContainsGeneratedAndOriginalSourcePosition_CorrectMappingEntryFieldsPopulated()
	{
		// Arrange
		var numericMappingEntry = new NumericMappingEntry(3, 2, OriginalSourceFileIndex: null, 23, 16, OriginalNameIndex: null);
		var names = new List<string>();
		var sources = new List<string>();

		// Act
		var mappingEntry = numericMappingEntry.ToMappingEntry(names, sources);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(mappingEntry.GeneratedSourcePosition.Column, Is.EqualTo(2));
			Assert.That(mappingEntry.GeneratedSourcePosition.Line, Is.EqualTo(3));
			Assert.That(mappingEntry.OriginalSourcePosition.Column, Is.EqualTo(16));
			Assert.That(mappingEntry.OriginalSourcePosition.Line, Is.EqualTo(23));
		}
		using (Assert.EnterMultipleScope())
		{
			Assert.That(mappingEntry.OriginalFileName, Is.Null);
			Assert.That(mappingEntry.OriginalName, Is.Null);
		}
	}

	[Test]
	public void ToMappingEntry_ContainsGeneratedPositionNameIndexAndSourcesIndex_CorrectMappingEntryFieldsPopulated()
	{
		// Arrange
		var numericMappingEntry = new NumericMappingEntry(48, 8, 2, OriginalLineNumber: null, OriginalColumnNumber: null, 1);
		var names = new List<string>() { "foo", "bar" };
		var sources = new List<string>() { "one", "two", "three" };

		// Act
		var mappingEntry = numericMappingEntry.ToMappingEntry(names, sources);

		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(mappingEntry.GeneratedSourcePosition.Column, Is.EqualTo(8));
			Assert.That(mappingEntry.GeneratedSourcePosition.Line, Is.EqualTo(48));
			Assert.That(mappingEntry.OriginalSourcePosition, Is.EqualTo(SourcePosition.NotFound));
			Assert.That(mappingEntry.OriginalFileName, Is.EqualTo("three"));
			Assert.That(mappingEntry.OriginalName, Is.EqualTo("bar"));
		}
	}

	[Test]
	public void ToMappingEntry_InvalidSourceIndex_ErrorNamesSources()
	{
		// Arrange
		var entry = new NumericMappingEntry(0, 0, OriginalSourceFileIndex: 1, 0, 0, OriginalNameIndex: null);

		// Act
		var exception = Assert.Throws<System.ArgumentOutOfRangeException>(() => entry.ToMappingEntry([], ["a.js"]));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(exception?.ParamName, Is.EqualTo("sources"));
			Assert.That(exception?.Message, Does.Contain("source index (=1)"));
		}
	}
}
