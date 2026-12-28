using GamersCommunity.Core.Stats;
using Microsoft.EntityFrameworkCore;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;

namespace LeagueOfLegends.Consumer.Services.Infra;

/// <summary>
/// Figures of League of Legends for the Platform's administration dashboard (Core <c>docs/GAME_STATS.md</c>).
/// </summary>
public sealed class GameStatsProvider(LeagueOfLegendsDbContext context) : IGameStatsProvider
{
    private static readonly TimeSpan Window = TimeSpan.FromDays(30);

    public async Task<IReadOnlyList<GameStat>> CollectAsync(DateTime now, CancellationToken ct = default)
    {
        var since = now - Window;

        var players = context.Players.AsNoTracking();
        var teams = context.Teams.AsNoTracking();
        var messages = context.LfgAds.AsNoTracking();
        var applications = context.TeamApplications.AsNoTracking();

        // A team is active when something happened in it over the window: a change of its page, a new member,
        // an application, a recruitment message or a wall post.
        var activeTeams = await teams.CountAsync(
            t => t.ModificationDate >= since
                 || t.TeamMembers.Any(m => m.CreationDate >= since)
                 || t.TeamApplications.Any(a => a.CreationDate >= since)
                 || t.LfgAds.Any(a => a.CreationDate >= since)
                 || t.GamePosts.Any(p => p.CreationDate >= since),
            ct);

        // LFG posts are chat messages, reposted every few minutes while someone is looking: none is an ad of its own.
        // So the messages measure the traffic of the chats, and the need behind them is counted in players and teams.
        var recentMessages = messages.Where(m => m.CreationDate >= since);
        var recruiting = recentMessages.Where(m => m.Kind == LfgAdKinds.Team && m.IdTeam != null);
        var recruitingTeams = await recruiting.Select(m => m.IdTeam).Distinct().CountAsync(ct);

        // A team is answered when it received an application while one of its messages was in the chat, however
        // many times it repeated itself.
        var answeredTeams = await recruiting
            .Where(m => applications.Any(app => app.IdTeam == m.IdTeam
                                                && app.CreationDate >= m.CreationDate
                                                && app.CreationDate <= m.ExpiresAt))
            .Select(m => m.IdTeam)
            .Distinct()
            .CountAsync(ct);

        var accepted = applications.Where(a => a.IdStatusNavigation.Code == TeamApplicationStatusCodes.Accepted);

        return
        [
            Count("players", "Profiles", "Fiches", await players.CountAsync(ct), await players.CountAsync(p => p.CreationDate >= since, ct)),
            Count("teams", "Teams", "Teams", await teams.CountAsync(ct), await teams.CountAsync(t => t.CreationDate >= since, ct)),
            Count("teams.active", "Active teams (30 days)", "Teams actives (30 jours)", activeTeams),
            Count("lfg.messages", "Messages in the LFG and recruitment chats (30 days)", "Messages dans les tchats LFG et recrutement (30 jours)", await recentMessages.CountAsync(ct)),
            Count("lfg.players", "Players who posted in the LFG chat (30 days)", "Joueurs ayant écrit dans le tchat LFG (30 jours)", await recentMessages.Where(m => m.Kind == LfgAdKinds.Player).Select(m => m.IdPlayer).Distinct().CountAsync(ct)),
            Count("recruit.teams", "Teams recruiting in the chat (30 days)", "Teams recrutant dans le tchat (30 jours)", recruitingTeams),
            Percent("recruit.teams.answered", "Recruiting teams that received an application (30 days)", "Teams qui recrutent ayant reçu une candidature (30 jours)", answeredTeams, recruitingTeams),
            Count("applications.accepted", "Accepted applications", "Candidatures acceptées", await accepted.CountAsync(ct), await accepted.CountAsync(a => a.ReviewedAt >= since, ct)),
        ];
    }

    private static GameStat Count(string key, string en, string fr, int value, int? last30Days = null) => new()
    {
        Key = key,
        Label = new Dictionary<string, string> { ["en"] = en, ["fr"] = fr },
        Value = value,
        Last30Days = last30Days,
    };

    private static GameStat Percent(string key, string en, string fr, int part, int total) => new()
    {
        Key = key,
        Label = new Dictionary<string, string> { ["en"] = en, ["fr"] = fr },
        Value = total == 0 ? 0 : Math.Round(100.0 * part / total, 1),
        Unit = GameStatUnit.Percent,
    };
}
