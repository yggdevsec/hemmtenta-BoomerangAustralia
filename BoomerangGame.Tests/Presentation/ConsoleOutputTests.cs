
using System.Globalization;
using BoomerangGame.Presentation;
using Xunit;

namespace BoomerangGame.Tests.Presentation;

[Collection("GameClientConsole")]
public sealed class ConsoleOutputTests
{
    [Fact]
    public void Constructor_ImplementsGameOutput()
    {
        var output = new ConsoleOutput();

        Assert.IsAssignableFrom<IGameOutput>(output);
    }

    [Fact]
    public void Write_OutputsTextWithoutNewLine()
    {
        var result = Capture(output =>
        {
            output.Write("Hello");
        });

        Assert.Equal("Hello", result.StandardOutput);
        Assert.Empty(result.StandardError);
    }

    [Fact]
    public void Write_MultipleCalls_ConcatenateText()
    {
        var result = Capture(output =>
        {
            output.Write("Hello");
            output.Write(" ");
            output.Write("World");
        });

        Assert.Equal("Hello World", result.StandardOutput);
    }

    [Fact]
    public void Write_EmptyString_ProducesNoOutput()
    {
        var result = Capture(output =>
        {
            output.Write("");
        });

        Assert.Empty(result.StandardOutput);
        Assert.Empty(result.StandardError);
    }

    [Fact]
    public void Write_NullString_ProducesNoOutput()
    {
        var result = Capture(output =>
        {
            output.Write(null!);
        });

        Assert.Empty(result.StandardOutput);
        Assert.Empty(result.StandardError);
    }

    [Fact]
    public void WriteLine_AddsNewLine()
    {
        var result = Capture(output =>
        {
            output.WriteLine("Hello");
        });

        Assert.Equal(
            "Hello" + Environment.NewLine,
            result.StandardOutput);

        Assert.Empty(result.StandardError);
    }

    [Fact]
    public void WriteLine_MultipleCalls_ProduceSeparateLines()
    {
        var result = Capture(output =>
        {
            output.WriteLine("First");
            output.WriteLine("Second");
            output.WriteLine("Third");
        });

        var expected =
            "First" + Environment.NewLine +
            "Second" + Environment.NewLine +
            "Third" + Environment.NewLine;

        Assert.Equal(expected, result.StandardOutput);
    }

    [Fact]
    public void WriteLine_EmptyString_ProducesNewLine()
    {
        var result = Capture(output =>
        {
            output.WriteLine("");
        });

        Assert.Equal(
            Environment.NewLine,
            result.StandardOutput);
    }

    [Fact]
    public void WriteLine_NullString_ProducesNewLine()
    {
        var result = Capture(output =>
        {
            output.WriteLine(null!);
        });

        Assert.Equal(
            Environment.NewLine,
            result.StandardOutput);
    }

    [Fact]
    public void WriteAndWriteLine_PreserveOutputOrder()
    {
        var result = Capture(output =>
        {
            output.Write("Player: ");
            output.WriteLine("1");
            output.Write("Round: ");
            output.WriteLine("2");
        });

        var expected =
            "Player: 1" + Environment.NewLine +
            "Round: 2" + Environment.NewLine;

        Assert.Equal(expected, result.StandardOutput);
    }

    [Fact]
    public void WriteError_WritesToStandardError()
    {
        var result = Capture(output =>
        {
            output.WriteError("An error occurred");
        });

        Assert.Empty(result.StandardOutput);

        Assert.Equal(
            "An error occurred" + Environment.NewLine,
            result.StandardError);
    }

    [Fact]
    public void WriteError_MultipleCalls_ProduceSeparateLines()
    {
        var result = Capture(output =>
        {
            output.WriteError("First error");
            output.WriteError("Second error");
        });

        var expected =
            "First error" + Environment.NewLine +
            "Second error" + Environment.NewLine;

        Assert.Equal(expected, result.StandardError);
    }

    [Fact]
    public void WriteError_EmptyString_ProducesNewLine()
    {
        var result = Capture(output =>
        {
            output.WriteError("");
        });

        Assert.Equal(
            Environment.NewLine,
            result.StandardError);

        Assert.Empty(result.StandardOutput);
    }

    [Fact]
    public void WriteError_NullString_ProducesNewLine()
    {
        var result = Capture(output =>
        {
            output.WriteError(null!);
        });

        Assert.Equal(
            Environment.NewLine,
            result.StandardError);
    }

    [Fact]
    public void WriteAndWriteError_UseSeparateStreams()
    {
        var result = Capture(output =>
        {
            output.WriteLine("Game started");
            output.WriteError("Invalid card");
            output.WriteLine("Game continues");
        });

        var expectedOutput =
            "Game started" + Environment.NewLine +
            "Game continues" + Environment.NewLine;

        var expectedError =
            "Invalid card" + Environment.NewLine;

        Assert.Equal(expectedOutput, result.StandardOutput);
        Assert.Equal(expectedError, result.StandardError);
    }

    [Theory]
    [InlineData("ÅÄÖ åäö")]
    [InlineData("Hello, World!")]
    [InlineData("日本語")]
    public void WriteLine_PreservesText(string message)
    {
        var result = Capture(output =>
        {
            output.WriteLine(message);
        });

        Assert.Equal(
            message + Environment.NewLine,
            result.StandardOutput);
    }

    [Fact]
    public void WriteError_PreservesUnicode()
    {
        var result = Capture(output =>
        {
            output.WriteError("Fel: ogiltigt kort ÅÄÖ");
        });

        Assert.Equal(
            "Fel: ogiltigt kort ÅÄÖ" + Environment.NewLine,
            result.StandardError);
    }

    private static CapturedOutput Capture(
        Action<ConsoleOutput> action)
    {
        var originalOutput = Console.Out;
        var originalError = Console.Error;

        using var standardOutput = new StringWriter(
            CultureInfo.InvariantCulture);

        using var standardError = new StringWriter(
            CultureInfo.InvariantCulture);

        try
        {
            Console.SetOut(standardOutput);
            Console.SetError(standardError);

            var output = new ConsoleOutput();

            action(output);

            return new CapturedOutput(
                standardOutput.ToString(),
                standardError.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
            Console.SetError(originalError);
        }
    }

    private sealed record CapturedOutput(
        string StandardOutput,
        string StandardError);
}
