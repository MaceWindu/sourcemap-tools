using NUnit.Framework;

namespace SourcemapToolkit.CallstackDeminifier.UnitTests;

public class StackTraceParserUnitTests
{
	[Test]
	public void ParseStackTrace_ChromeCallstack_GenerateCorrectNumberOfStackFrames()
	{
		// Arrange
		IStackTraceParser stackTraceParser = new StackTraceParser();
		var browserStackTrace = "TypeError: Cannot read property 'length' of undefined\r\n" +
						  "\tat d (http://localhost:19220/crashcauser.min.js:1:75)\r\n" +
						  "\tat c (http://localhost:19220/crashcauser.min.js:1:34)\r\n" +
						  "\tat b (http://localhost:19220/crashcauser.min.js:1:14)\r\n" +
						  "\tat HTMLButtonElement.<anonymous> (http://localhost:19220/crashcauser.min.js:1:332)";

		// Act
		var stackTrace = stackTraceParser.ParseStackTrace(browserStackTrace);

		// Assert
		Assert.That(stackTrace, Has.Count.EqualTo(4));
	}

	[Test]
	public void ParseStackTrace_FireFoxCallstack_GenerateCorrectNumberOfStackFrames()
	{
		// Arrange
		IStackTraceParser stackTraceParser = new StackTraceParser();
		var browserStackTrace = @"d @http://localhost:19220/crashcauser.min.js:1:68
c@http://localhost:19220/crashcauser.min.js:1:34
b@http://localhost:19220/crashcauser.min.js:1:14
window.onload/<@http://localhost:19220/crashcauser.min.js:1:332";

		// Act
		var stackTrace = stackTraceParser.ParseStackTrace(browserStackTrace);

		// Assert
		Assert.That(stackTrace, Has.Count.EqualTo(4));
	}

	[Test]
	public void ParseStackTrace_InternetExplorer11Callstack_GenerateCorrectNumberOfStackFrames()
	{
		// Arrange
		IStackTraceParser stackTraceParser = new StackTraceParser();
		var browserStackTrace = @"TypeError: Unable to get property 'length' of undefined or null reference
   at d (http://localhost:19220/crashcauser.min.js:1:55)
   at c (http://localhost:19220/crashcauser.min.js:1:34)
   at b (http://localhost:19220/crashcauser.min.js:1:14)";

		// Act
		var stackTrace = stackTraceParser.ParseStackTrace(browserStackTrace);

		// Assert
		Assert.That(stackTrace, Has.Count.EqualTo(3));
	}

	[Test]
	public void TryParseSingleStackFrame_EmptyString_ReturnNull()
	{
		// Arrange
		var frame = string.Empty;

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		// Assert
		Assert.That(result, Is.Null);
	}

	[Test]
	public void TryParseSingleStackFrame_NoMethodNameInInput_ReturnsStackFrameWithNullMethod()
	{
		// Arrange
		var frame = "    (http://localhost:19220/crashcauser.min.js:1:34)";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.Null);
		}
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.SourcePosition.Line, Is.Zero);
			Assert.That(result.SourcePosition.Column, Is.EqualTo(33));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_StackFrameWithWebpackLink_CorrectStackFrame()
	{
		// Arrange
		var frame = "    at eval (webpack-internal:///./Static/jsx/InitialStep/InitialStepForm.js:167:14)";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("webpack-internal:///./Static/jsx/InitialStep/InitialStepForm.js"));
			Assert.That(result.MethodName, Is.EqualTo("eval"));
			Assert.That(result.SourcePosition.Line, Is.EqualTo(167 - 1));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(14 - 1));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_StackFrameWithoutParentheses_CorrectStackFrame()
	{
		// Arrange
		var frame = "    at c http://localhost:19220/crashcauser.min.js:8:3";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.EqualTo("c"));
			Assert.That(result.SourcePosition.Line, Is.EqualTo(7));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(2));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_ChromeStackFrame_CorrectStackFrame()
	{
		// Arrange
		var frame = "    at c (http://localhost:19220/crashcauser.min.js:8:3)";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.EqualTo("c"));
			Assert.That(result.SourcePosition.Line, Is.EqualTo(7));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(2));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_ChromeStackFrameWithNoMethodName_CorrectStackFrame()
	{
		// Arrange
		var frame = " at http://localhost:19220/crashcauser.min.js:10:13";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.Null);
		}
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.SourcePosition.Line, Is.EqualTo(9));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(12));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_ChromeStackFrameWithScriptSubfolder_CorrectStackFrame()
	{
		// Arrange
		var frame = "    at c (http://localhost:19220/o/app_scripts/crashcauser.min.js:9:5)";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/o/app_scripts/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.EqualTo("c"));
			Assert.That(result.SourcePosition.Line, Is.EqualTo(8));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(4));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_FireFoxStackFrame_CorrectStackFrame()
	{
		// Arrange
		var frame = "c@http://localhost:19220/crashcauser.min.js:4:52";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.EqualTo("c"));
			Assert.That(result.SourcePosition.Line, Is.EqualTo(3));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(51));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_IE11StackFrame_CorrectStackFrame()
	{
		// Arrange
		var frame = "   at c (http://localhost:19220/crashcauser.min.js:3:17)";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.EqualTo("c"));
			Assert.That(result.SourcePosition.Line, Is.EqualTo(2));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(16));
		}
	}

	[Test]
	public void TryParseSingleStackFrame_IE11StackFrameWithAnonymousFunction_CorrectStackFrame()
	{
		// Arrange
		var frame = "   at Anonymous function (http://localhost:19220/crashcauser.min.js:5:25)";

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		Assert.That(result, Is.Not.Null);
		using (Assert.EnterMultipleScope())
		{
			// Assert
			Assert.That(result.FilePath, Is.EqualTo("http://localhost:19220/crashcauser.min.js"));
			Assert.That(result.MethodName, Is.EqualTo("Anonymous function"));
			Assert.That(result.SourcePosition.Line, Is.EqualTo(4));
			Assert.That(result.SourcePosition.Column, Is.EqualTo(24));
		}
	}

	[TestCase("    at c (http://localhost/a.js:99999999999:3)")]
	[TestCase("    at c (http://localhost/a.js:3:99999999999)")]
	public void TryParseSingleStackFrame_PositionOutOfRange_ReturnNull(string frame) =>
		Assert.That(StackTraceParser.TryParseSingleStackFrame(frame), Is.Null);

	[TestCase("    at Array.concat [as x] (http://localhost/a.js:8:3)", "Array.concat [as x]")]
	[TestCase("    at new Foo (http://localhost/a.js:8:3)", "new Foo")]
	[TestCase("    at httpGet (http://localhost/a.js:8:3)", "httpGet")]
	[TestCase("    at https.get (http://localhost/a.js:8:3)", "https.get")]
	[TestCase("    at Object.save (draft) (http://localhost/a.js:8:3)", "Object.save (draft)")]
	[TestCase("format @http://localhost/a.js:8:3", "format")]
	public void TryParseSingleStackFrame_MethodName_IsNotChanged(string frame, string expectedName) =>
		Assert.That(StackTraceParser.TryParseSingleStackFrame(frame)?.MethodName, Is.EqualTo(expectedName));

	[TestCase("    at c (http://localhost/a.mjs:8:3)", "http://localhost/a.mjs")]
	[TestCase("    at c (http://localhost/a.min.cjs:8:3)", "http://localhost/a.min.cjs")]
	[TestCase("    at c (http://localhost/a.js?v=1.2:8:3)", "http://localhost/a.js")]
	[TestCase("    at c (http://localhost/lib.js/a.js:8:3)", "http://localhost/lib.js/a.js")]
	public void TryParseSingleStackFrame_FileName_IsExtracted(string frame, string expectedPath)
	{
		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result?.FilePath, Is.EqualTo(expectedPath));
			Assert.That(result?.SourcePosition, Is.EqualTo(new SourcemapParser.SourcePosition(7, 2)));
		}
	}

	[TestCase("    at c (http://localhost/dir.js/a.html:8:3)")]
	[TestCase("    at c (http://localhost/a.js:8)")]
	[TestCase("    at c (http://localhost/a.js)")]
	[TestCase("    at Array.forEach (native)")]
	public void TryParseSingleStackFrame_NoScriptPosition_ReturnNull(string frame) =>
		Assert.That(StackTraceParser.TryParseSingleStackFrame(frame), Is.Null);

	// frames of inline scripts are not supported, but they are still not a message
	[TestCase("@http://localhost/a.js:1:68", 2)]
	[TestCase("b@http://localhost/index.html:1:68", 1)]
	public void ParseStackTrace_FirefoxFirstFrame_IsNotMessage(string firstFrame, int expectedFrames)
	{
		// Act
		var stackTrace = new StackTraceParser().ParseStackTrace(firstFrame + "\nc@http://localhost/a.js:1:34", out var message);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(message, Is.Null);
			Assert.That(stackTrace, Has.Count.EqualTo(expectedFrames));
		}
	}

	[TestCase("Error: failed at foo (bar)")]
	[TestCase("at least one item is required")]
	[TestCase("at least one item is required (see docs)")]
	[TestCase("Error: cannot load http://localhost/b.js:1:1")]
	[TestCase("Error: cannot look at foo (http://localhost/b.js:1:1)")]
	public void ParseStackTrace_MessageLooksLikeFrame_IsMessage(string expectedMessage)
	{
		// Act
		var stackTrace = new StackTraceParser().ParseStackTrace(expectedMessage + "\n    at c (http://localhost/a.js:1:34)", out var message);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(message, Is.EqualTo(expectedMessage));
			Assert.That(stackTrace, Has.Count.EqualTo(1));
		}
	}

	[TestCase("a", "/", false)]
	[TestCase(".js", "/", false)]
	[TestCase(".js:1:", "/", false)]
	[TestCase("a", ":1:2", false)]
	[TestCase(".js", ":1:2", true)]
	[TestCase(".js ", ":1:2", true)]
	public void TryParseSingleStackFrame_LongLine_ParsedInLinearTime(string pattern, string suffix, bool isFrame)
	{
		// Arrange
		var builder = new System.Text.StringBuilder();
		while (builder.Length < 1_000_000)
		{
			builder.Append(pattern);
		}

		var frame = builder.Append(suffix).ToString();
		var timer = System.Diagnostics.Stopwatch.StartNew();

		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result is not null, Is.EqualTo(isFrame));
			Assert.That(timer.Elapsed, Is.LessThan(System.TimeSpan.FromSeconds(1)));
		}
	}

	[TestCase("    at eval (eval at foo (http://localhost/a.js:8:3), <anonymous>:1:40)")]
	[TestCase("    at eval (eval at <anonymous> (eval at foo (http://localhost/a.js:8:3)), <anonymous>:1:40)")]
	public void TryParseSingleStackFrame_ChromeEval_PositionOfEvalCall(string frame)
	{
		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result?.MethodName, Is.EqualTo("eval"));
			Assert.That(result?.FilePath, Is.EqualTo("http://localhost/a.js"));
			Assert.That(result?.SourcePosition, Is.EqualTo(new SourcemapParser.SourcePosition(7, 2)));
		}
	}

	[TestCase("foo@http://localhost/a.js line 8 > eval:1:40")]
	[TestCase("foo@http://localhost/a.js line 8 > eval line 1 > Function:1:40")]
	public void TryParseSingleStackFrame_FirefoxEval_PositionIsUnknown(string frame)
	{
		// Act
		var result = StackTraceParser.TryParseSingleStackFrame(frame);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result?.MethodName, Is.EqualTo("foo"));
			Assert.That(result?.FilePath, Is.EqualTo("http://localhost/a.js"));
			Assert.That(result?.SourcePosition, Is.EqualTo(SourcemapParser.SourcePosition.NotFound));
		}
	}

	[TestCase("at c (http://localhost/a.js:1:68)", 2)]
	[TestCase("at Array.forEach (<anonymous>)", 1)]
	public void ParseStackTrace_ChromeFirstFrame_IsNotMessage(string firstFrame, int expectedFrames)
	{
		// Act
		var stackTrace = new StackTraceParser().ParseStackTrace(firstFrame + "\nat b (http://localhost/a.js:1:34)", out var message);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(message, Is.Null);
			Assert.That(stackTrace, Has.Count.EqualTo(expectedFrames));
		}
	}
}
