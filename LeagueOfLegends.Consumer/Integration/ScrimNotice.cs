namespace LeagueOfLegends.Consumer.Integration;

/// <summary>
/// Something to tell a team about a scrim. <c>Other</c> names the team on the other side. With <c>WholeTeam</c>, every
/// member is told, not only the captain and the manager.
/// </summary>
public sealed record ScrimNotice(ScrimNoticeKind Kind, int TeamId, string Other, Guid ScrimPublicId, bool WholeTeam = false);
