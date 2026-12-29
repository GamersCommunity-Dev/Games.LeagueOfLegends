using LeagueOfLegends.Consumer.Models;
using LeagueOfLegends.Consumer.Services.Data;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace LeagueOfLegends.Consumer.Services;

/// <summary>
/// What a visitor sees of the scrims.
/// </summary>
public static class ScrimViews
{
    private static readonly string[] Organizers = [TeamRankCodes.Captain, TeamRankCodes.Manager];

    /// <summary>
    /// Teams the player leads: they sign the team up and answer for it.
    /// </summary>
    public static IQueryable<Team> LedBy(LeagueOfLegendsDbContext context, int? playerId) =>
        context.Teams.AsNoTracking().Where(t => t.TeamMembers.Any(m =>
            m.IdPlayer == playerId && Organizers.Contains(m.IdTeamRankNavigation.Code)));

    /// <summary>
    /// What the teams of the player will play, propose or have asked for.
    /// </summary>
    public static IQueryable<Scrim> PlayedBy(LeagueOfLegendsDbContext context, int playerId, DateTime now)
    {
        var teams = context.TeamMembers.Where(m => m.IdPlayer == playerId).Select(m => m.IdTeam);
        return context.Scrims.AsNoTracking().Where(s =>
            (s.IdOpponent != null && s.DateHourEnd > now && (teams.Contains(s.IdTeam) || teams.Contains(s.IdOpponent.Value)))
            || (s.IdOpponent == null && s.DateHourBegin > now
                && (teams.Contains(s.IdTeam) || s.ScrimRequests.Any(r => !r.Refused && teams.Contains(r.IdTeam)))));
    }

    public static async Task<List<ScrimSummaryDto>> SummariesAsync(
        LeagueOfLegendsDbContext context,
        IQueryable<Scrim> scrims,
        int? playerId,
        CancellationToken ct)
    {
        var rows = await scrims.Select(s => new
        {
            s.IdTeam,
            s.IdOpponent,
            Pending = s.ScrimRequests.Where(r => !r.Refused).Select(r => r.IdTeam).ToList(),
            s.PublicId,
            s.DateHourBegin,
            s.DateHourEnd,
            s.Format,
        }).ToListAsync(ct);
        if (rows.Count == 0)
            return [];

        var led = await LedBy(context, playerId).Select(t => t.Id).ToListAsync(ct);
        var teams = await TeamsAsync(context, rows.SelectMany(r => new[] { r.IdTeam, r.IdOpponent ?? r.IdTeam }), ct);
        return [.. rows.Select(r => new ScrimSummaryDto
        {
            PublicId = r.PublicId,
            Begin = DateTime.SpecifyKind(r.DateHourBegin, DateTimeKind.Utc),
            End = DateTime.SpecifyKind(r.DateHourEnd, DateTimeKind.Utc),
            Format = r.Format,
            Host = teams[r.IdTeam],
            Opponent = r.IdOpponent is { } opponent ? teams[opponent] : null,
            CanManage = led.Contains(r.IdTeam),
            PendingRequestCount = led.Contains(r.IdTeam) ? r.Pending.Count : 0,
            ViewerRequested = r.Pending.Any(led.Contains),
        })];
    }

    public static async Task<ScrimDto> GetAsync(LeagueOfLegendsDbContext context, Guid publicId, int? playerId, CancellationToken ct)
    {
        var one = context.Scrims.AsNoTracking().Where(s => s.PublicId == publicId);
        var scrim = await one.Include(s => s.ScrimRequests).FirstOrDefaultAsync(ct) ?? throw ScrimWrites.NotFound();
        var summary = (await SummariesAsync(context, one, playerId, ct)).FirstOrDefault() ?? throw ScrimWrites.NotFound();

        var led = await LedBy(context, playerId)
            .OrderBy(t => t.Entitled)
            .ThenBy(t => t.Discriminator)
            .Select(t => new
            {
                t.Id,
                t.PublicId,
                t.Entitled,
                t.Discriminator,
            })
            .ToListAsync(ct);
        var booked = await ScrimWrites
            .Booked(context, [.. led.Select(t => t.Id)], scrim.DateHourBegin, scrim.DateHourEnd)
            .Select(s => new { s.IdTeam, s.IdOpponent })
            .ToListAsync(ct);
        var pending = scrim.ScrimRequests.Where(r => !r.Refused).OrderBy(r => r.Id).ToList();
        var candidates = summary.CanManage ? await TeamsAsync(context, pending.Select(r => r.IdTeam), ct) : [];

        return new ScrimDto
        {
            Summary = summary,
            Requests = summary.CanManage
                ? [.. pending.Select(r => new ScrimRequestDto { PublicId = r.PublicId, Team = candidates[r.IdTeam] })]
                : [],
            ViewerTeams = [.. led.Where(t => t.Id != scrim.IdTeam).Select(t =>
            {
                var request = scrim.ScrimRequests.FirstOrDefault(r => r.IdTeam == t.Id);
                return new ScrimViewerTeamDto
                {
                    PublicId = t.PublicId,
                    Entitled = t.Entitled,
                    Discriminator = t.Discriminator,
                    Busy = booked.Any(s => s.IdTeam == t.Id || s.IdOpponent == t.Id),
                    RequestPublicId = request?.PublicId,
                    Refused = request?.Refused ?? false,
                };
            })],
            CanWithdraw = led.Any(t => t.Id == scrim.IdOpponent),
        };
    }

    private static async Task<Dictionary<int, ScrimTeamDto>> TeamsAsync(
        LeagueOfLegendsDbContext context,
        IEnumerable<int> teamIds,
        CancellationToken ct)
    {
        var ids = teamIds.Distinct().ToList();
        var teams = await context.Teams.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new
            {
                t.Id,
                Dto = new ScrimTeamDto
                {
                    PublicId = t.PublicId,
                    Entitled = t.Entitled,
                    Discriminator = t.Discriminator,
                    Tag = t.Tag,
                    Crest = t.CrestEmblem != null && t.CrestColor != null
                        ? new TeamCrestDto { Emblem = t.CrestEmblem.Value, Color = t.CrestColor.Value }
                        : null,
                    RegionCode = t.IdRegionNavigation != null ? t.IdRegionNavigation.Code : null,
                },
            })
            .ToDictionaryAsync(t => t.Id, t => t.Dto, ct);

        var players = await context.TeamMembers.AsNoTracking()
            .Where(m => ids.Contains(m.IdTeam)
                        && m.RosterKind == RosterKindCodes.Main
                        && TeamRankCodes.PlayerSlots.Contains(m.IdTeamRankNavigation.Code))
            .OrderBy(m => m.IdLaneNavigation != null ? m.IdLaneNavigation.SortOrder : 99)
            .ThenBy(m => m.Id)
            .Select(m => new
            {
                m.IdTeam,
                Dto = new ScrimPlayerDto
                {
                    PlayerPublicId = m.IdPlayerNavigation.PublicId,
                    Nickname = context.PlatformUserSnapshots
                        .Where(s => s.PlatformUserPublicId == m.IdPlayerNavigation.PlatformUserPublicId)
                        .Select(s => s.Nickname)
                        .FirstOrDefault() ?? m.IdPlayerNavigation.GameName ?? "Player",
                    LaneCode = m.IdLaneNavigation != null ? m.IdLaneNavigation.Code : null,
                    SoloTier = m.IdPlayerNavigation.SoloTier,
                },
            })
            .ToListAsync(ct);

        foreach (var lineUp in players.GroupBy(p => p.IdTeam, p => p.Dto))
        {
            teams[lineUp.Key].LineUp = [.. lineUp];
            teams[lineUp.Key].AverageTier = AverageTier(lineUp.Select(p => p.SoloTier));
        }

        return teams;
    }

    /// <summary>
    /// Unranked players do not count.
    /// </summary>
    public static string? AverageTier(IEnumerable<string?> tiers)
    {
        var ranks = tiers.Select(t => Array.IndexOf(PlayersService.SoloTierOrder, t)).Where(rank => rank >= 0).ToList();
        return ranks.Count == 0
            ? null
            : PlayersService.SoloTierOrder[(int)Math.Round(ranks.Average(), MidpointRounding.AwayFromZero)];
    }
}
