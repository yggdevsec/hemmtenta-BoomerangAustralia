
using BoomerangGame.Bots;
using BoomerangGame.Communication;
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Bots;

public sealed class BotPlayerGatewayTests
{
    private const int PlayerId = 1;

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_NegativePlayerId_Throws(int playerId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new BotPlayerGateway(playerId));
    }

    [Fact]
    public async Task Constructor_ZeroPlayerId_IsAccepted()
    {
        var bot = new BotPlayerGateway(0, new FirstIndexRandom());
        var request = CreateCardRequest(playerId: 0);

        var cardId = await bot.RequestCardSelectionAsync(request);

        Assert.Equal(1, cardId);
    }

    [Fact]
    public void Constructor_ImplementsPlayerGateway()
    {
        var bot = CreateBot();

        Assert.IsAssignableFrom<IPlayerGateway>(bot);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_SelectsFirstCard()
    {
        var bot = new BotPlayerGateway(
            PlayerId,
            new FirstIndexRandom());

        var request = CreateCardRequest();

        var selectedId =
            await bot.RequestCardSelectionAsync(request);

        Assert.Equal(1, selectedId);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_SelectsLastCard()
    {
        var bot = new BotPlayerGateway(
            PlayerId,
            new LastIndexRandom());

        var request = CreateCardRequest();

        var selectedId =
            await bot.RequestCardSelectionAsync(request);

        Assert.Equal(7, selectedId);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_ReturnsAvailableCard()
    {
        var bot = CreateBot();

        var request = CreateCardRequest(
            cards: new[]
            {
                CreateCard(10),
                CreateCard(20),
                CreateCard(30)
            });

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var selectedId =
                await bot.RequestCardSelectionAsync(request);

            Assert.Contains(
                request.AvailableCards,
                card => card.Id == selectedId);
        }
    }

    [Fact]
    public async Task RequestCardSelectionAsync_SameSeed_ProducesSameSequence()
    {
        var firstBot = new BotPlayerGateway(
            PlayerId,
            new Random(12345));

        var secondBot = new BotPlayerGateway(
            PlayerId,
            new Random(12345));

        var request = CreateCardRequest();

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var firstSelection =
                await firstBot.RequestCardSelectionAsync(request);

            var secondSelection =
                await secondBot.RequestCardSelectionAsync(request);

            Assert.Equal(firstSelection, secondSelection);
        }
    }

    [Fact]
    public async Task RequestCardSelectionAsync_DoesNotModifyAvailableCards()
    {
        var bot = CreateBot();
        var request = CreateCardRequest();

        await bot.RequestCardSelectionAsync(request);

        Assert.Equal(7, request.AvailableCards.Count);

        Assert.Equal(
            Enumerable.Range(1, 7),
            request.AvailableCards.Select(card => card.Id));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_NullRequest_Throws()
    {
        var bot = CreateBot();

        await Assert.ThrowsAsync<ArgumentNullException>(
            async () =>
                await bot.RequestCardSelectionAsync(null!));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_WrongPlayer_Throws()
    {
        var bot = CreateBot();
        var request = CreateCardRequest(playerId: 2);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await bot.RequestCardSelectionAsync(request));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_Cancelled_Throws()
    {
        var bot = CreateBot();
        var request = CreateCardRequest();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            async () =>
                await bot.RequestCardSelectionAsync(
                    request,
                    cancellation.Token));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_SelectsFirstActivity()
    {
        var bot = new BotPlayerGateway(
            PlayerId,
            new FirstIndexRandom());

        var request = CreateActivityRequest();

        var selectedActivity =
            await bot.RequestActivitySelectionAsync(request);

        Assert.Equal("Swimming", selectedActivity);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_CanSkipActivity()
    {
        var bot = new BotPlayerGateway(
            PlayerId,
            new LastIndexRandom());

        var request = CreateActivityRequest();

        var selectedActivity =
            await bot.RequestActivitySelectionAsync(request);

        Assert.Null(selectedActivity);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_NoActivities_ReturnsNull()
    {
        var bot = CreateBot();

        var request = CreateActivityRequest(
            activities: new Dictionary<string, int>());

        var selectedActivity =
            await bot.RequestActivitySelectionAsync(request);

        Assert.Null(selectedActivity);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_OneActivity_CanSelectIt()
    {
        var bot = new BotPlayerGateway(
            PlayerId,
            new FirstIndexRandom());

        var request = CreateActivityRequest(
            activities: new Dictionary<string, int>
            {
                ["Bushwalking"] = 3
            });

        var selectedActivity =
            await bot.RequestActivitySelectionAsync(request);

        Assert.Equal("Bushwalking", selectedActivity);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_ReturnsValidActivityOrNull()
    {
        var bot = CreateBot();
        var request = CreateActivityRequest();

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var selectedActivity =
                await bot.RequestActivitySelectionAsync(request);

            Assert.True(
                selectedActivity is null ||
                request.AvailableActivities.ContainsKey(
                    selectedActivity));
        }
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_SameSeed_ProducesSameSequence()
    {
        var firstBot = new BotPlayerGateway(
            PlayerId,
            new Random(12345));

        var secondBot = new BotPlayerGateway(
            PlayerId,
            new Random(12345));

        var request = CreateActivityRequest();

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var firstSelection =
                await firstBot.RequestActivitySelectionAsync(request);

            var secondSelection =
                await secondBot.RequestActivitySelectionAsync(request);

            Assert.Equal(firstSelection, secondSelection);
        }
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_NullRequest_Throws()
    {
        var bot = CreateBot();

        await Assert.ThrowsAsync<ArgumentNullException>(
            async () =>
                await bot.RequestActivitySelectionAsync(null!));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_WrongPlayer_Throws()
    {
        var bot = CreateBot();

        var request = CreateActivityRequest(playerId: 2);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await bot.RequestActivitySelectionAsync(request));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_Cancelled_Throws()
    {
        var bot = CreateBot();
        var request = CreateActivityRequest();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            async () =>
                await bot.RequestActivitySelectionAsync(
                    request,
                    cancellation.Token));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_ValidUpdate_Completes()
    {
        var bot = CreateBot();
        var update = CreatePlayerUpdate();

        await bot.SendPlayerUpdateAsync(update);
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_NullUpdate_Throws()
    {
        var bot = CreateBot();

        await Assert.ThrowsAsync<ArgumentNullException>(
            async () =>
                await bot.SendPlayerUpdateAsync(null!));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_WrongPlayer_Throws()
    {
        var bot = CreateBot();
        var update = CreatePlayerUpdate(playerId: 2);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await bot.SendPlayerUpdateAsync(update));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_Cancelled_Throws()
    {
        var bot = CreateBot();
        var update = CreatePlayerUpdate();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            async () =>
                await bot.SendPlayerUpdateAsync(
                    update,
                    cancellation.Token));
    }

    private static BotPlayerGateway CreateBot()
    {
        return new BotPlayerGateway(
            PlayerId,
            new Random(12345));
    }

    private static CardSelectionRequest CreateCardRequest(
        int playerId = PlayerId,
        IEnumerable<Card>? cards = null)
    {
        return new CardSelectionRequest(
            playerId,
            1,
            SelectionType.Throw,
            cards ?? CreateCards(7));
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
                ["Swimming"] = 3,
                ["Bushwalking"] = 2
            });
    }

    private static PlayerUpdate CreatePlayerUpdate(
        int playerId = PlayerId)
    {
        return new PlayerUpdate(
            playerId,
            1,
            GamePhase.Drafting,
            CreateCards(7),
            Array.Empty<Card>(),
            new Dictionary<int, IReadOnlyList<Card>>());
    }

    private static Card[] CreateCards(int count)
    {
        return Enumerable.Range(1, count)
            .Select(CreateCard)
            .ToArray();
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

    private sealed class FirstIndexRandom : Random
    {
        public override int Next(int maxValue)
        {
            return 0;
        }
    }

    private sealed class LastIndexRandom : Random
    {
        public override int Next(int maxValue)
        {
            return maxValue - 1;
        }
    }
}
