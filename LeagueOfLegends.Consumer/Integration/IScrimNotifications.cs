namespace LeagueOfLegends.Consumer.Integration;

public interface IScrimNotifications
{
    /// <summary>
    /// Sends the notices once the change is saved. <paramref name="actorPlayerId"/> did it, and is not told.
    /// </summary>
    Task SendAsync(IReadOnlyList<ScrimNotice> notices, int? actorPlayerId, CancellationToken ct);
}
