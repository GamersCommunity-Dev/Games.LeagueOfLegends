using GamersCommunity.Core.Exceptions;
using LeagueOfLegends.Consumer.Integration;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace LeagueOfLegends.Consumer.Services;

/// <summary>
/// Changes to the scrims. A team plays one match at a time, so everything that books a team goes through
/// <see cref="ForTeamsAsync"/>.
/// </summary>
internal static class ScrimWrites
{
    /// <summary>
    /// Runs the change while holding the given teams: two hosts accepting the same team wait for each other, and the
    /// second one sees the match of the first. The change must read what it decides on inside.
    /// </summary>
    public static async Task<TResult> ForTeamsAsync<TResult>(
        LeagueOfLegendsDbContext context,
        IEnumerable<int> teamIds,
        Func<Task<TResult>> change,
        CancellationToken ct)
    {
        // Always in the same order, or two changes on the same teams would block each other.
        var ordered = teamIds.Distinct().Order().ToList();
        return await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(ct);
            foreach (var id in ordered)
            {
                // Writes nothing new: the update locks the row until the end of the transaction.
                await context.Teams.Where(t => t.Id == id)
                    .ExecuteUpdateAsync(set => set.SetProperty(t => t.ModificationDate, t => t.ModificationDate), ct);
            }

            var result = await change();
            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return result;
        });
    }

    public static async Task<Scrim> LoadAsync(LeagueOfLegendsDbContext context, int id, CancellationToken ct) =>
        await context.Scrims
            .Include(s => s.IdTeamNavigation)
            .Include(s => s.IdOpponentNavigation)
            .Include(s => s.ScrimRequests).ThenInclude(r => r.IdTeamNavigation)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
        ?? throw NotFound();

    public static NotFoundException NotFound() => new("SCRIM_NOT_FOUND", "Scrim not found");

    public static void EnsureNotStarted(Scrim scrim, DateTime now)
    {
        if (scrim.DateHourBegin <= now)
            throw new BadRequestException("SCRIM_STARTED", "This scrim has already started");
    }

    /// <summary>
    /// Confirmed matches of the teams that share time with the slot.
    /// </summary>
    public static IQueryable<Scrim> Booked(
        LeagueOfLegendsDbContext context,
        IReadOnlyCollection<int> teamIds,
        DateTime begin,
        DateTime end) =>
        context.Scrims.AsNoTracking().Where(s =>
            s.IdOpponent != null
            && (teamIds.Contains(s.IdTeam) || teamIds.Contains(s.IdOpponent.Value))
            && s.DateHourBegin < end
            && s.DateHourEnd > begin);

    public static async Task EnsureFreeAsync(
        LeagueOfLegendsDbContext context,
        int teamId,
        DateTime begin,
        DateTime end,
        CancellationToken ct)
    {
        if (await Booked(context, [teamId], begin, end).AnyAsync(ct))
            throw new BadRequestException("SCRIM_TEAM_BUSY", "The team already plays a confirmed match at that time");
    }

    /// <summary>
    /// Books the match: the other candidates are turned down, and both teams leave whatever else they had asked for or
    /// proposed at that time.
    /// </summary>
    public static async Task<List<ScrimNotice>> StageMatchAsync(
        LeagueOfLegendsDbContext context,
        Scrim scrim,
        Team opponent,
        DateTime now,
        CancellationToken ct)
    {
        var host = scrim.IdTeamNavigation;
        var notices = new List<ScrimNotice>
        {
            new(ScrimNoticeKind.Confirmed, host.Id, opponent.Entitled, scrim.PublicId, WholeTeam: true),
            new(ScrimNoticeKind.Confirmed, opponent.Id, host.Entitled, scrim.PublicId, WholeTeam: true),
        };
        notices.AddRange(scrim.ScrimRequests
            .Where(r => !r.Refused && r.IdTeam != opponent.Id)
            .Select(r => new ScrimNotice(ScrimNoticeKind.PlayedByAnother, r.IdTeam, host.Entitled, scrim.PublicId)));

        scrim.IdOpponent = opponent.Id;
        scrim.ModificationDate = now;
        context.ScrimRequests.RemoveRange(scrim.ScrimRequests);

        int[] teams = [host.Id, opponent.Id];
        var sameTime = context.Scrims.Where(s =>
            s.Id != scrim.Id && s.DateHourBegin < scrim.DateHourEnd && s.DateHourEnd > scrim.DateHourBegin);
        context.ScrimRequests.RemoveRange(await context.ScrimRequests
            .Where(r => !r.Refused && teams.Contains(r.IdTeam) && sameTime.Any(s => s.Id == r.IdScrim))
            .ToListAsync(ct));

        var proposals = await sameTime
            .Where(s => s.IdOpponent == null && teams.Contains(s.IdTeam))
            .Include(s => s.IdTeamNavigation)
            .Include(s => s.ScrimRequests)
            .ToListAsync(ct);
        foreach (var proposal in proposals)
            notices.AddRange(StageCancellation(context, proposal).Where(n => !teams.Contains(n.TeamId)));

        return notices;
    }

    /// <summary>
    /// Removes a scrim, and tells the opponent or the teams that were waiting for an answer.
    /// </summary>
    public static List<ScrimNotice> StageCancellation(LeagueOfLegendsDbContext context, Scrim scrim)
    {
        var host = scrim.IdTeamNavigation.Entitled;
        List<ScrimNotice> notices = scrim.IdOpponent is { } opponent
            ? [new(ScrimNoticeKind.Cancelled, opponent, host, scrim.PublicId, WholeTeam: true)]
            : [.. scrim.ScrimRequests
                .Where(r => !r.Refused)
                .Select(r => new ScrimNotice(ScrimNoticeKind.Cancelled, r.IdTeam, host, scrim.PublicId))];

        context.ScrimRequests.RemoveRange(scrim.ScrimRequests);
        context.Scrims.Remove(scrim);
        return notices;
    }

    /// <summary>
    /// The opponent leaves a confirmed match, which looks for another one again.
    /// </summary>
    public static ScrimNotice StageWithdrawal(Scrim scrim, Team opponent, DateTime now)
    {
        scrim.IdOpponent = null;
        scrim.ModificationDate = now;
        return new ScrimNotice(ScrimNoticeKind.OpponentWithdrew, scrim.IdTeam, opponent.Entitled, scrim.PublicId, WholeTeam: true);
    }

    /// <summary>
    /// A team disappears with its scrims and requests. Nobody is told about what is already played.
    /// </summary>
    public static async Task<List<ScrimNotice>> StageTeamRemovalAsync(LeagueOfLegendsDbContext context, Team team, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var notices = new List<ScrimNotice>();
        var scrims = await context.Scrims
            .Include(s => s.IdTeamNavigation)
            .Include(s => s.ScrimRequests)
            .Where(s => s.IdTeam == team.Id || s.IdOpponent == team.Id)
            .ToListAsync(ct);
        foreach (var scrim in scrims)
        {
            var coming = scrim.DateHourBegin > now;
            if (coming && scrim.IdOpponent == team.Id)
                notices.Add(StageWithdrawal(scrim, team, now));
            else
                notices.AddRange(StageCancellation(context, scrim).Where(_ => coming));
        }

        context.ScrimRequests.RemoveRange(await context.ScrimRequests.Where(r => r.IdTeam == team.Id).ToListAsync(ct));
        return notices;
    }
}
