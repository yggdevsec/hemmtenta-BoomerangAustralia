
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace BoomerangGame.Tests.Integration;

public sealed class ProgramIntegrationTests
{
    private const string CardPrompt = "Enter card ID: ";
    private const string ActivityPrompt = "Enter activity number: ";

    private static readonly TimeSpan ProcessTimeout =
        TimeSpan.FromSeconds(60);

    [Fact]
    public async Task Main_NoArguments_PrintsUsageAndFails()
    {
        var result = await RunWithoutInputAsync();

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Boomerang Australia", result.StandardOutput);

        Assert.Contains(
            "Server: dotnet run -- numPlayers numBots",
            result.StandardOutput);

        Assert.Contains(
            "Client: dotnet run -- IP",
            result.StandardOutput);

        Assert.Contains(
            "Total players must be between 2 and 4.",
            result.StandardError);
    }

    [Theory]
    [InlineData("0", "2")]
    [InlineData("0", "0")]
    [InlineData("1", "0")]
    [InlineData("1", "4")]
    [InlineData("2", "3")]
    [InlineData("-1", "3")]
    [InlineData("1", "-1")]
    [InlineData("abc", "2")]
    [InlineData("1", "abc")]
    public async Task Main_InvalidPlayerArguments_PrintsUsageAndFails(
        string humans,
        string bots)
    {
        var result = await RunWithoutInputAsync(humans, bots);

        Assert.Equal(1, result.ExitCode);

        Assert.Contains(
            "Total players must be between 2 and 4.",
            result.StandardError);

        Assert.Contains(
            "At least one human player is required.",
            result.StandardError);

        Assert.Contains(
            "Server: dotnet run -- numPlayers numBots",
            result.StandardOutput);
    }

    [Fact]
    public async Task Main_TooManyArguments_PrintsUsageAndFails()
    {
        var result = await RunWithoutInputAsync(
            "1",
            "1",
            "extra");

        Assert.Equal(1, result.ExitCode);

        Assert.Contains(
            "Total players must be between 2 and 4.",
            result.StandardError);
    }

    [Theory]
    [InlineData("not-an-ip")]
    [InlineData("localhost")]
    [InlineData("999.999.999.999")]
    public async Task Main_InvalidServerAddress_PrintsErrorAndFails(
        string address)
    {
        var result = await RunWithoutInputAsync(address);

        Assert.Equal(1, result.ExitCode);

        Assert.Contains(
            "Game error: Invalid server IP address.",
            result.StandardError);
    }

    [Fact]
    public async Task Main_ClosedConsoleInput_ExitsWithGameError()
    {
        var result = await RunWithoutInputAsync("1", "1");

        Assert.Equal(1, result.ExitCode);

        Assert.Contains(
            "Starting game...",
            result.StandardOutput);

        Assert.Contains(
            "Game error: Console input was closed.",
            result.StandardError);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Main_OneHumanAndBots_CompletesFourRounds(
        int botPlayers)
    {
        var result = await RunAutomatedGameAsync(botPlayers);

        Assert.True(
            result.ExitCode == 0,
            $"Exit code: {result.ExitCode}{Environment.NewLine}" +
            $"Standard error: {result.StandardError}{Environment.NewLine}" +
            $"Last output: {LastCharacters(result.StandardOutput, 2500)}");

        Assert.Contains(
            "=== Boomerang Australia ===",
            result.StandardOutput);

        Assert.Contains(
            "Human players: 1",
            result.StandardOutput);

        Assert.Contains(
            $"Bots: {botPlayers}",
            result.StandardOutput);

        Assert.Contains(
            $"Total players: {botPlayers + 1}",
            result.StandardOutput);

        Assert.Contains(
            "All players are ready.",
            result.StandardOutput);

        for (var round = 1; round <= 4; round++)
        {
            Assert.Contains(
                $"=== Round {round} ===",
                result.StandardOutput);
        }

        Assert.Equal(
            4,
            Regex.Matches(
                result.StandardOutput,
                @"Round completed\.").Count);

        Assert.Equal(24, result.CardSelections);
        Assert.Equal(4, result.ActivitySelections);

        Assert.Contains(
            "=== FINAL RESULT ===",
            result.StandardOutput);

        Assert.Matches(
            @"Rank \d+: Human 1 - \d+ points",
            result.StandardOutput);

        for (var bot = 1; bot <= botPlayers; bot++)
        {
            Assert.Matches(
                $@"Rank \d+: Bot {bot} - \d+ points",
                result.StandardOutput);
        }

        Assert.DoesNotContain(
            "Game error:",
            result.StandardError);
    }

    private static async Task<ProcessResult> RunWithoutInputAsync(
        params string[] arguments)
    {
        using var process = StartApplication(arguments);
        using var timeout =
            new CancellationTokenSource(ProcessTimeout);

        process.StandardInput.Close();

        try
        {
            var stdoutTask =
                process.StandardOutput.ReadToEndAsync(timeout.Token);

            var stderrTask =
                process.StandardError.ReadToEndAsync(timeout.Token);

            await process.WaitForExitAsync(timeout.Token);

            return new ProcessResult(
                process.ExitCode,
                await stdoutTask,
                await stderrTask,
                0,
                0);
        }
        finally
        {
            await StopIfRunningAsync(process);
        }
    }

    private static async Task<ProcessResult> RunAutomatedGameAsync(
        int botPlayers)
    {
        using var process = StartApplication(
            "1",
            botPlayers.ToString(CultureInfo.InvariantCulture));

        using var timeout =
            new CancellationTokenSource(ProcessTimeout);

        process.StandardInput.AutoFlush = true;

        try
        {
            var stderrTask =
                process.StandardError.ReadToEndAsync(timeout.Token);

            var outputTask =
                AnswerPromptsAsync(process, timeout.Token);

            var output = await outputTask;

            await process.WaitForExitAsync(timeout.Token);

            return new ProcessResult(
                process.ExitCode,
                output.Text,
                await stderrTask,
                output.CardSelections,
                output.ActivitySelections);
        }
        finally
        {
            await StopIfRunningAsync(process);
        }
    }

    private static async Task<(
        string Text,
        int CardSelections,
        int ActivitySelections)> AnswerPromptsAsync(
            Process process,
            CancellationToken cancellationToken)
    {
        var output = new StringBuilder();
        var buffer = new char[1024];

        var processedThrough = 0;
        var cardSelections = 0;
        var activitySelections = 0;

        while (true)
        {
            var count = await process.StandardOutput.ReadAsync(
                buffer.AsMemory(),
                cancellationToken);

            if (count == 0)
            {
                break;
            }

            output.Append(buffer, 0, count);

            var text = output.ToString();

            while (true)
            {
                var cardIndex = text.IndexOf(
                    CardPrompt,
                    processedThrough,
                    StringComparison.Ordinal);

                var activityIndex = text.IndexOf(
                    ActivityPrompt,
                    processedThrough,
                    StringComparison.Ordinal);

                if (cardIndex < 0 && activityIndex < 0)
                {
                    break;
                }

                if (cardIndex >= 0 &&
                    (activityIndex < 0 || cardIndex < activityIndex))
                {
                    var cardId = FindAvailableCardId(
                        text,
                        cardIndex);

                    await process.StandardInput.WriteLineAsync(
                        cardId.ToString(CultureInfo.InvariantCulture));

                    cardSelections++;

                    processedThrough =
                        cardIndex + CardPrompt.Length;
                }
                else
                {
                    await process.StandardInput.WriteLineAsync("0");

                    activitySelections++;

                    processedThrough =
                        activityIndex + ActivityPrompt.Length;
                }
            }
        }

        return (
            output.ToString(),
            cardSelections,
            activitySelections);
    }

    private static int FindAvailableCardId(
        string output,
        int promptIndex)
    {
        var throwHeader = output.LastIndexOf(
            "Select your secret Throw card:",
            promptIndex,
            StringComparison.Ordinal);

        var faceUpHeader = output.LastIndexOf(
            "Select a face-up card:",
            promptIndex,
            StringComparison.Ordinal);

        var headerIndex = Math.Max(
            throwHeader,
            faceUpHeader);

        if (headerIndex < 0)
        {
            throw new InvalidDataException(
                "Card selection header was not found.");
        }

        var availableCards =
            output[headerIndex..promptIndex];

        var match = Regex.Match(
            availableCards,
            @"(?m)^\[(\d+)\].+ - Site ");

        if (!match.Success)
        {
            throw new InvalidDataException(
                "No selectable card was found in the prompt.");
        }

        return int.Parse(
            match.Groups[1].Value,
            CultureInfo.InvariantCulture);
    }

    private static Process StartApplication(
        params string[] arguments)
    {
        var applicationPath = FindApplicationDll();

        var hostPath = Environment.GetEnvironmentVariable(
            "DOTNET_HOST_PATH");

        var startInfo = new ProcessStartInfo
        {
            FileName = string.IsNullOrWhiteSpace(hostPath)
                ? "dotnet"
                : hostPath,

            WorkingDirectory =
                Path.GetDirectoryName(applicationPath)!,

            UseShellExecute = false,
            CreateNoWindow = true,

            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,

            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        startInfo.ArgumentList.Add(applicationPath);

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return Process.Start(startInfo)
            ?? throw new InvalidOperationException(
                "Could not start the game process.");
    }

    private static string FindApplicationDll()
    {
        var outputDirectory = new DirectoryInfo(
            AppContext.BaseDirectory);

        var targetFramework = outputDirectory.Name;

        var configuration =
            outputDirectory.Parent?.Name ?? "Debug";

        for (DirectoryInfo? directory = outputDirectory;
             directory is not null;
             directory = directory.Parent)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "BoomerangGame",
                "bin",
                configuration,
                targetFramework,
                "BoomerangGame.dll");

            var cardFile = Path.Combine(
                Path.GetDirectoryName(candidate)!,
                "Data",
                "Cards",
                "australia.csv");

            if (File.Exists(candidate) &&
                File.Exists(cardFile))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(
            "BoomerangGame.dll with Data/Cards/australia.csv " +
            "was not found. Build the BoomerangGame project " +
            "before running integration tests.");
    }

    private static async Task StopIfRunningAsync(
        Process process)
    {
        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);

            await process.WaitForExitAsync();
        }
    }

    private static string LastCharacters(
        string text,
        int count)
    {
        return text.Length <= count
            ? text
            : text[^count..];
    }

    private sealed record ProcessResult(
        int ExitCode,
        string StandardOutput,
        string StandardError,
        int CardSelections,
        int ActivitySelections);
}
