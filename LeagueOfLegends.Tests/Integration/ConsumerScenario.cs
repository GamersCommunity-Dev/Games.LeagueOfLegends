using System.Text.Json;

namespace LeagueOfLegends.Tests.Integration;

/// <summary>
/// What a test needs before its own story starts: players and team members.
/// </summary>
public abstract class ConsumerScenario(ConsumerFixture consumer)
{
    protected const int MidLane = 3;
    protected const int JungleLane = 2;
    private static int _nextUser = 100;

    protected ConsumerFixture Consumer { get; } = consumer;

    protected async Task JoinAsync(Guid team, string rank, Guid caller, Guid reviewer)
    {
        var application = Id(await Consumer.SendAsync(
            "TeamApplications", "Create", new { teamPublicId = team, message = "Hi", soughtRank = rank, idLane = rank == "player" ? JungleLane : (int?)null }, caller));
        await Consumer.SendAsync("TeamApplications", "Review", new { publicId = application, accept = true }, reviewer);
    }

    protected async Task<(Guid Caller, Guid Player)> LoadPlayerAsync()
    {
        var caller = Guid.NewGuid();
        var sheet = await Consumer.SendAsync(
            "Players",
            "Load",
            new { platformUserId = Interlocked.Increment(ref _nextUser), platformUserPublicId = Guid.NewGuid() },
            caller);
        return (caller, Id(sheet));
    }

    protected static Guid Id(JsonElement item) => item.GetProperty("publicId").GetGuid();

    protected static Guid[] Ids(JsonElement items) => [.. items.EnumerateArray().Select(Id)];
}
