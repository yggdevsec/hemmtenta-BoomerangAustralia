
using BoomerangGame.Client;
using BoomerangGame.Communication;
using BoomerangGame.Models;
using BoomerangGame.Presentation;
using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Client;

[Collection("GameClientConsole")]
public sealed class LocalConsolePlayerGatewayTests
{
    private const int PlayerId = 1;

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_NegativePlayerId_Throws(int playerId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new LocalConsolePlayerGateway(
                playerId,
                new TestGameOutput()));
    }

    [Fact]
    public void Constructor_NullOutput_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new LocalConsolePlayerGateway(
                PlayerId,
                null!));
    }

    [Fact]
    public void Constructor_ZeroPlayerId_IsAccepted()
    {
        var gateway = new LocalConsolePlayerGateway(
            0,
            new TestGameOutput());

        Assert.IsAssignableFrom<IPlayerGateway>(gateway);
    }

    [Fact]
    public void Constructor_ImplementsPlayerGateway()
    {
        var gateway = CreateGateway();

        Assert.IsAssignableFrom<IPlayerGateway>(gateway);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_ThrowSelection_ReturnsCardId()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("2\n", async () =>
        {
            var result = await gateway.RequestCardSelectionAsync(
                CreateCardRequest(SelectionType.Throw));

            Assert.Equal(2, result);
        });

        Assert.True(output.Contains(
            "Select your secret Throw card:"));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_FaceUpSelection_ReturnsCardId()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("3\n", async () =>
        {
            var result = await gateway.RequestCardSelectionAsync(
                CreateCardRequest(SelectionType.FaceUp));

            Assert.Equal(3, result);
        });

        Assert.True(output.Contains("Select a face-up card:"));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_InvalidText_Retries()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("abc\n2\n", async () =>
        {
            var result = await gateway.RequestCardSelectionAsync(
                CreateCardRequest());

            Assert.Equal(2, result);
        });

        Assert.True(output.Contains(
            "Invalid card ID. Try again."));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_UnavailableCard_Retries()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("999\n1\n", async () =>
        {
            var result = await gateway.RequestCardSelectionAsync(
                CreateCardRequest());

            Assert.Equal(1, result);
        });

        Assert.True(output.Contains(
            "Invalid card ID. Try again."));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_NegativeCardId_Retries()
    {
        var gateway = CreateGateway();

        await WithConsoleInputAsync("-1\n3\n", async () =>
        {
            var result = await gateway.RequestCardSelectionAsync(
                CreateCardRequest());

            Assert.Equal(3, result);
        });
    }

    [Fact]
    public async Task RequestCardSelectionAsync_DisplaysCardFeatures()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("1\n", async () =>
        {
            await gateway.RequestCardSelectionAsync(
                CreateCardRequest());
        });

        Assert.True(output.Contains(
            "[1] Test Site 1 - Site S1 - Number 1"));

        Assert.True(output.Contains("Animal: Kangaroos"));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_NullRequest_Throws()
    {
        var gateway = CreateGateway();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => gateway.RequestCardSelectionAsync(null!));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_WrongPlayer_Throws()
    {
        var gateway = CreateGateway();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => gateway.RequestCardSelectionAsync(
                CreateCardRequest(playerId: 2)));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_Cancelled_Throws()
    {
        var gateway = CreateGateway();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => gateway.RequestCardSelectionAsync(
                CreateCardRequest(),
                cancellation.Token));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_ClosedInput_Throws()
    {
        var gateway = CreateGateway();

        await WithConsoleInputAsync("", async () =>
        {
            await Assert.ThrowsAsync<EndOfStreamException>(
                () => gateway.RequestCardSelectionAsync(
                    CreateCardRequest()));
        });
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_SelectsActivity()
    {
        var gateway = CreateGateway();

        await WithConsoleInputAsync("1\n", async () =>
        {
            var result =
                await gateway.RequestActivitySelectionAsync(
                    CreateActivityRequest());

            Assert.Equal("Bushwalking", result);
        });
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_SortsActivities()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("2\n", async () =>
        {
            var result =
                await gateway.RequestActivitySelectionAsync(
                    CreateActivityRequest());

            Assert.Equal("Swimming", result);
        });

        Assert.True(output.Contains(
            "[1] Bushwalking - 2 symbols"));

        Assert.True(output.Contains(
            "[2] Swimming - 3 symbols"));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_Zero_SkipsScoring()
    {
        var gateway = CreateGateway();

        await WithConsoleInputAsync("0\n", async () =>
        {
            var result =
                await gateway.RequestActivitySelectionAsync(
                    CreateActivityRequest());

            Assert.Null(result);
        });
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_InvalidInput_Retries()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("abc\n1\n", async () =>
        {
            var result =
                await gateway.RequestActivitySelectionAsync(
                    CreateActivityRequest());

            Assert.Equal("Bushwalking", result);
        });

        Assert.True(output.Contains(
            "Invalid selection. Try again."));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_OutOfRange_Retries()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await WithConsoleInputAsync("-1\n99\n2\n", async () =>
        {
            var result =
                await gateway.RequestActivitySelectionAsync(
                    CreateActivityRequest());

            Assert.Equal("Swimming", result);
        });

        Assert.Equal(
            2,
            output.Messages.Count(message =>
                message.Contains(
                    "Invalid selection. Try again.",
                    StringComparison.Ordinal)));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_NoActivities_CanSkip()
    {
        var gateway = CreateGateway();

        var request = new ActivitySelectionRequest(
            PlayerId,
            1,
            new Dictionary<string, int>());

        await WithConsoleInputAsync("0\n", async () =>
        {
            var result =
                await gateway.RequestActivitySelectionAsync(request);

            Assert.Null(result);
        });
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_NullRequest_Throws()
    {
        var gateway = CreateGateway();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => gateway.RequestActivitySelectionAsync(null!));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_WrongPlayer_Throws()
    {
        var gateway = CreateGateway();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => gateway.RequestActivitySelectionAsync(
                CreateActivityRequest(playerId: 2)));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_Cancelled_Throws()
    {
        var gateway = CreateGateway();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => gateway.RequestActivitySelectionAsync(
                CreateActivityRequest(),
                cancellation.Token));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_ClosedInput_Throws()
    {
        var gateway = CreateGateway();

        await WithConsoleInputAsync("", async () =>
        {
            await Assert.ThrowsAsync<EndOfStreamException>(
                () => gateway.RequestActivitySelectionAsync(
                    CreateActivityRequest()));
        });
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_DisplaysPlayerAndRound()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate());

        Assert.True(output.Contains(
            "=== Player 1 - Round 2 ==="));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_DisplaysHandAndFeatures()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate(
                hand: CreateCards(1, 2)));

        Assert.True(output.Contains("[1] Test Site 1"));
        Assert.True(output.Contains("[2] Test Site 2"));
        Assert.True(output.Contains("Animal: Kangaroos"));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_DisplaysOwnDraft()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate(
                ownDraft: CreateCards(10, 2)));

        Assert.True(output.Contains("Your drafted cards:"));
        Assert.True(output.Contains("[10] Test Site 10"));
        Assert.True(output.Contains("[11] Test Site 11"));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_EmptyDraft_IsNotDisplayed()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate());

        Assert.False(output.Contains("Your drafted cards:"));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_DisplaysOtherPlayersFaceUpCards()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = CreateCards(20, 2)
        };

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate(faceUp: faceUp));

        Assert.True(output.Contains(
            "Player 2 - visible cards:"));

        Assert.True(output.Contains("[20] Test Site 20"));
        Assert.True(output.Contains("[21] Test Site 21"));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_DoesNotDisplayOwnFaceUpCards()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards(30, 1),
            [2] = CreateCards(40, 1)
        };

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate(faceUp: faceUp));

        Assert.False(output.Contains(
            "Player 1 - visible cards:"));

        Assert.False(output.Contains("[30] Test Site 30"));

        Assert.True(output.Contains(
            "Player 2 - visible cards:"));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_EmptyFaceUpCards_AreSkipped()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = Array.Empty<Card>()
        };

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate(faceUp: faceUp));

        Assert.False(output.Contains(
            "Player 2 - visible cards:"));
    }

    [Theory]
    [InlineData(GamePhase.Scoring)]
    [InlineData(GamePhase.Finished)]
    public async Task SendPlayerUpdateAsync_ScoringPhase_DisplaysScore(
        GamePhase phase)
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate(
                phase: phase,
                latestScore: CreateScoreResult()));

        Assert.True(output.Contains("Score: 10"));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_DraftingPhase_HidesScore()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        await gateway.SendPlayerUpdateAsync(
            CreatePlayerUpdate(
                phase: GamePhase.Drafting,
                latestScore: CreateScoreResult()));

        Assert.False(output.Contains("Score:"));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_NullUpdate_Throws()
    {
        var gateway = CreateGateway();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => gateway.SendPlayerUpdateAsync(null!));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_WrongPlayer_Throws()
    {
        var gateway = CreateGateway();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => gateway.SendPlayerUpdateAsync(
                CreatePlayerUpdate(playerId: 2)));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_Cancelled_Throws()
    {
        var output = new TestGameOutput();
        var gateway = CreateGateway(output);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => gateway.SendPlayerUpdateAsync(
                CreatePlayerUpdate(),
                cancellation.Token));

        Assert.Empty(output.Messages);
    }

    private static LocalConsolePlayerGateway CreateGateway(
        TestGameOutput? output = null)
    {
        return new LocalConsolePlayerGateway(
            PlayerId,
            output ?? new TestGameOutput());
    }

    private static CardSelectionRequest CreateCardRequest(
        SelectionType selectionType = SelectionType.Throw,
        int playerId = PlayerId)
    {
        return new CardSelectionRequest(
            playerId,
            1,
            selectionType,
            CreateCards(1, 3));
    }

    private static ActivitySelectionRequest CreateActivityRequest(
        int playerId = PlayerId)
    {
        return new ActivitySelectionRequest(
            playerId,
            1,
            new Dictionary<string, int>
            {
                ["Swimming"] = 3,
                ["Bushwalking"] = 2
            });
    }

    private static PlayerUpdate CreatePlayerUpdate(
        int playerId = PlayerId,
        GamePhase phase = GamePhase.Drafting,
        IEnumerable<Card>? hand = null,
        IEnumerable<Card>? ownDraft = null,
        IReadOnlyDictionary<int, IReadOnlyList<Card>>? faceUp = null,
        ScoreResult? latestScore = null)
    {
        return new PlayerUpdate(
            playerId,
            2,
            phase,
            hand ?? Array.Empty<Card>(),
            ownDraft ?? Array.Empty<Card>(),
            faceUp ?? new Dictionary<int, IReadOnlyList<Card>>(),
            latestScore);
    }

    private static Card[] CreateCards(
        int firstId,
        int count)
    {
        return Enumerable.Range(firstId, count)
            .Select(CreateCard)
            .ToArray();
    }

    private static Card CreateCard(int id)
    {
        return new Card(
            id,
            $"Test Site {id}",
            1,
            $"S{id}",
            "Western Australia",
            new[]
            {
                new CardFeature("Animal", "Kangaroos")
            });
    }

    private static ScoreResult CreateScoreResult()
    {
        var scores =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["Collections"] = 7
                }
            };

        var bonuses =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["RegionBonus"] = 3
                }
            };

        return new ScoreResult(
            2,
            ScoringPhase.Round,
            scores,
            bonuses);
    }

    private static async Task WithConsoleInputAsync(
        string input,
        Func<Task> action)
    {
        var originalInput = Console.In;

        try
        {
            Console.SetIn(new StringReader(input));

            await action();
        }
        finally
        {
            Console.SetIn(originalInput);
        }
    }

    private sealed class TestGameOutput : IGameOutput
    {
        public List<string> Messages { get; } = new();

        public void Write(string message)
        {
            Messages.Add(message);
        }

        public void WriteLine(string message)
        {
            Messages.Add(message);
        }

        public void WriteError(string message)
        {
            Messages.Add(message);
        }

        public bool Contains(string text)
        {
            return Messages.Any(message =>
                message.Contains(
                    text,
                    StringComparison.Ordinal));
        }
    }
}
