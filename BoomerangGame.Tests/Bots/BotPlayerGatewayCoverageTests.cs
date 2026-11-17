
using BoomerangGame.Bots;
using BoomerangGame.Communication;
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Bots;

public sealed class BotPlayerGatewayCoverageTests
{
    private const int PlayerId = 1;

    [Theory]
    [InlineData(SelectionType.Throw)]
    [InlineData(SelectionType.FaceUp)]
    public async Task DefaultRandom_SelectsAvailableCard(
        SelectionType selectionType)
    {
        var bot = new BotPlayerGateway(PlayerId);

        var request = CreateCardRequest(
            selectionType: selectionType);

        var selectedId =
            await bot.RequestCardSelectionAsync(request);

        Assert.Contains(
            request.AvailableCards,
            card => card.Id == selectedId);
    }

    [Fact]
    public async Task DefaultRandom_SelectsActivityOrSkips()
    {
        var bot = new BotPlayerGateway(PlayerId);

        var request = CreateActivityRequest();

        var selectedActivity =
            await bot.RequestActivitySelectionAsync(request);

        Assert.True(
            selectedActivity is null ||
            request.AvailableActivities.ContainsKey(
                selectedActivity));
    }

    [Fact]
    public async Task CardSelection_UsesCorrectRandomUpperBound()
    {
        var random = new TrackingRandom();
        var bot = new BotPlayerGateway(PlayerId, random);

        var request = CreateCardRequest();

        var selectedId =
            await bot.RequestCardSelectionAsync(request);

        Assert.Equal(10, selectedId);
        Assert.Equal(1, random.CallCount);
        Assert.Equal(request.AvailableCards.Count, random.LastMax);
    }

    [Fact]
    public async Task ActivitySelection_IncludesSkipInRandomRange()
    {
        var random = new TrackingRandom();
        var bot = new BotPlayerGateway(PlayerId, random);

        var request = CreateActivityRequest();

        var selectedActivity =
            await bot.RequestActivitySelectionAsync(request);

        Assert.Equal("Swimming", selectedActivity);
        Assert.Equal(1, random.CallCount);

        Assert.Equal(
            request.AvailableActivities.Count + 1,
            random.LastMax);
    }

    [Fact]
    public async Task NoAvailableActivities_DoesNotUseRandom()
    {
        var random = new TrackingRandom();
        var bot = new BotPlayerGateway(PlayerId, random);

        var request = CreateActivityRequest(
            activities: new Dictionary<string, int>());

        var result =
            await bot.RequestActivitySelectionAsync(request);

        Assert.Null(result);
        Assert.Equal(0, random.CallCount);
    }



    [Fact]
    public async Task WrongPlayer_CardSelection_DoesNotUseRandom()
    {
        var random = new TrackingRandom();
        var bot = new BotPlayerGateway(PlayerId, random);

        var request = CreateCardRequest(playerId: 2);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
            {
                await bot.RequestCardSelectionAsync(request);
            });

        Assert.Equal(0, random.CallCount);
    }

    [Fact]
    public async Task WrongPlayer_ActivitySelection_DoesNotUseRandom()
    {
        var random = new TrackingRandom();
        var bot = new BotPlayerGateway(PlayerId, random);

        var request = CreateActivityRequest(playerId: 2);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
            {
                await bot.RequestActivitySelectionAsync(request);
            });

        Assert.Equal(0, random.CallCount);
    }

    [Fact]
    public async Task CancelledCardSelection_DoesNotUseRandom()
    {
        var random = new TrackingRandom();
        var bot = new BotPlayerGateway(PlayerId, random);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
            {
                await bot.RequestCardSelectionAsync(
                    CreateCardRequest(),
                    cancellation.Token);
            });

        Assert.Equal(0, random.CallCount);
    }

    [Fact]
    public async Task CancelledActivitySelection_DoesNotUseRandom()
    {
        var random = new TrackingRandom();
        var bot = new BotPlayerGateway(PlayerId, random);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
            {
                await bot.RequestActivitySelectionAsync(
                    CreateActivityRequest(),
                    cancellation.Token);
            });

        Assert.Equal(0, random.CallCount);
    }



    private static CardSelectionRequest CreateCardRequest(
        int playerId = PlayerId,
        SelectionType selectionType = SelectionType.Throw)
    {
        return new CardSelectionRequest(
            playerId,
            1,
            selectionType,
            new[]
            {
                CreateCard(10),
                CreateCard(20),
                CreateCard(30)
            });
    }

    private static ActivitySelectionRequest CreateActivityRequest(
        int playerId = PlayerId,
        IReadOnlyDictionary<string, int>? activities = null)
    {
        return new ActivitySelectionRequest(
            playerId,
            1,
            activities ?? new Dictionary<string, int>
            {
                ["Swimming"] = 2,
                ["Bushwalking"] = 3
            });
    }

    private static Card CreateCard(int id)
    {
        return new Card(
            id,
            $"Test Site {id}",
            1,
            $"Site{id}",
            "Western Australia",
            Array.Empty<CardFeature>());
    }

    private sealed class TrackingRandom : Random
    {
        public int CallCount { get; private set; }
        public int LastMax { get; private set; }

        public override int Next(int maxValue)
        {
            CallCount++;
            LastMax = maxValue;

            return 0;
        }
    }
}
