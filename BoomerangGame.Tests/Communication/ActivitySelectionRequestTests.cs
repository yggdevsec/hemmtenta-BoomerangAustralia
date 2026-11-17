
using BoomerangGame.Communication;
using Xunit;

namespace BoomerangGame.Tests.Communication;

public sealed class ActivitySelectionRequestTests
{
    [Fact]
    public void Constructor_StoresValidProperties()
    {
        var activities = CreateActivities();

        var request = new ActivitySelectionRequest(
            1,
            2,
            activities);

        Assert.Equal(1, request.PlayerId);
        Assert.Equal(2, request.RoundNumber);
        Assert.Equal(2, request.AvailableActivities.Count);
        Assert.Equal(3, request.AvailableActivities["Swimming"]);
        Assert.Equal(2, request.AvailableActivities["Bushwalking"]);
    }

    [Fact]
    public void Constructor_AllowsZeroPlayerId()
    {
        var request = CreateRequest(playerId: 0);

        Assert.Equal(0, request.PlayerId);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_NegativePlayerId_Throws(int playerId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRequest(playerId: playerId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_InvalidRoundNumber_Throws(
        int roundNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRequest(roundNumber: roundNumber));
    }

    [Fact]
    public void Constructor_AllowsFirstRound()
    {
        var request = CreateRequest(roundNumber: 1);

        Assert.Equal(1, request.RoundNumber);
    }

    [Fact]
    public void Constructor_NullActivities_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ActivitySelectionRequest(
                1,
                1,
                null!));
    }

    [Fact]
    public void Constructor_EmptyActivities_AreAccepted()
    {
        var request = new ActivitySelectionRequest(
            1,
            1,
            new Dictionary<string, int>());

        Assert.Empty(request.AvailableActivities);
    }

    [Fact]
    public void Constructor_OneActivity_IsAccepted()
    {
        var activities = new Dictionary<string, int>
        {
            ["Swimming"] = 3
        };

        var request = CreateRequest(activities: activities);

        Assert.Single(request.AvailableActivities);
        Assert.Equal(3, request.AvailableActivities["Swimming"]);
    }

    [Fact]
    public void Constructor_MultipleActivities_AreAccepted()
    {
        var request = CreateRequest();

        Assert.Equal(2, request.AvailableActivities.Count);
        Assert.Contains("Swimming", request.AvailableActivities.Keys);
        Assert.Contains("Bushwalking", request.AvailableActivities.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Constructor_InvalidActivityId_Throws(
        string activityId)
    {
        var activities = new Dictionary<string, int>
        {
            [activityId] = 3
        };

        Assert.Throws<ArgumentException>(
            () => CreateRequest(activities: activities));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_InvalidIconCount_Throws(int count)
    {
        var activities = new Dictionary<string, int>
        {
            ["Swimming"] = count
        };

        Assert.Throws<ArgumentException>(
            () => CreateRequest(activities: activities));
    }

    [Fact]
    public void Constructor_InvalidActivityAmongValidActivities_Throws()
    {
        var activities = new Dictionary<string, int>
        {
            ["Swimming"] = 3,
            ["Bushwalking"] = 2,
            [""] = 1
        };

        Assert.Throws<ArgumentException>(
            () => CreateRequest(activities: activities));
    }

    [Fact]
    public void Constructor_InvalidCountAmongValidActivities_Throws()
    {
        var activities = new Dictionary<string, int>
        {
            ["Swimming"] = 3,
            ["Bushwalking"] = 0
        };

        Assert.Throws<ArgumentException>(
            () => CreateRequest(activities: activities));
    }

    [Fact]
    public void Constructor_ActivityIdsAreCaseSensitive()
    {
        var activities = new Dictionary<string, int>
        {
            ["Swimming"] = 3,
            ["swimming"] = 2
        };

        var request = CreateRequest(activities: activities);

        Assert.Equal(2, request.AvailableActivities.Count);
        Assert.Equal(3, request.AvailableActivities["Swimming"]);
        Assert.Equal(2, request.AvailableActivities["swimming"]);
    }

    [Fact]
    public void Constructor_CopiesInputDictionary()
    {
        var activities = CreateActivities();

        var request = CreateRequest(activities: activities);

        activities["Swimming"] = 99;

        Assert.Equal(3, request.AvailableActivities["Swimming"]);
    }

    [Fact]
    public void Constructor_AddingToOriginal_DoesNotAffectRequest()
    {
        var activities = CreateActivities();

        var request = CreateRequest(activities: activities);

        activities["Sightseeing"] = 4;

        Assert.Equal(2, request.AvailableActivities.Count);
        Assert.False(
            request.AvailableActivities.ContainsKey("Sightseeing"));
    }

    [Fact]
    public void Constructor_RemovingFromOriginal_DoesNotAffectRequest()
    {
        var activities = CreateActivities();

        var request = CreateRequest(activities: activities);

        activities.Remove("Swimming");

        Assert.Equal(2, request.AvailableActivities.Count);
        Assert.Equal(3, request.AvailableActivities["Swimming"]);
    }

    [Fact]
    public void AvailableActivities_CannotBeModifiedExternally()
    {
        var request = CreateRequest();

        var activities =
            Assert.IsAssignableFrom<IDictionary<string, int>>(
                request.AvailableActivities);

        Assert.Throws<NotSupportedException>(
            () => activities["Swimming"] = 100);
    }

    [Fact]
    public void AvailableActivities_CannotAddNewItems()
    {
        var request = CreateRequest();

        var activities =
            Assert.IsAssignableFrom<IDictionary<string, int>>(
                request.AvailableActivities);

        Assert.Throws<NotSupportedException>(
            () => activities.Add("Sightseeing", 4));
    }

    [Fact]
    public void AvailableActivities_CannotRemoveItems()
    {
        var request = CreateRequest();

        var activities =
            Assert.IsAssignableFrom<IDictionary<string, int>>(
                request.AvailableActivities);

        Assert.Throws<NotSupportedException>(
            () => activities.Remove("Swimming"));
    }

    [Fact]
    public void Constructor_SupportsUnicodeActivityNames()
    {
        var activities = new Dictionary<string, int>
        {
            ["Vandring längs älven"] = 2
        };

        var request = CreateRequest(activities: activities);

        Assert.Equal(
            2,
            request.AvailableActivities["Vandring längs älven"]);
    }

    private static ActivitySelectionRequest CreateRequest(
        int playerId = 1,
        int roundNumber = 1,
        IReadOnlyDictionary<string, int>? activities = null)
    {
        return new ActivitySelectionRequest(
            playerId,
            roundNumber,
            activities ?? CreateActivities());
    }

    private static Dictionary<string, int> CreateActivities()
    {
        return new Dictionary<string, int>
        {
            ["Swimming"] = 3,
            ["Bushwalking"] = 2
        };
    }
}
