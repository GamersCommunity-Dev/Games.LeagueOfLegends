using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using LeagueOfLegends.Consumer.Integration;
using LeagueOfLegends.Consumer.Models;
using LeagueOfLegends.Consumer.Security;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace LeagueOfLegends.Consumer.Services.Data;

/// <summary>
/// A team asks for a match, and the host picks its opponent. The captain and the manager act for the whole team.
/// </summary>
public class ScrimRequestsService(LeagueOfLegendsDbContext context, IScrimNotifications notifications) : IBusService
{
    private readonly LeagueOfLegendsDbContext _context = context;

    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;
    public string Resource => "ScrimRequests";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        switch (message.Action?.ToUpperInvariant())
        {
            case "CREATE":
                return JsonSafe.Serialize(await CreateAsync(message, ct));

            case "REVIEW":
                return JsonSafe.Serialize(await ReviewAsync(message, ScrimsService.Parse<ScrimRequestReviewRequest>(message), ct));

            case "DELETE":
                return JsonSafe.Serialize(await DeleteAsync(message, ct));
        }

        throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented");
    }

    private async Task<ScrimDto> CreateAsync(BusMessage message, CancellationToken ct)
    {
        var request = ScrimsService.Parse<ScrimRequestCreateRequest>(message);
        var caller = await CallerAuth.RequirePlayerAsync<Player>(_context, message, ct);
        var target = await _context.Scrims.AsNoTracking().FirstOrDefaultAsync(s => s.PublicId == request.ScrimPublicId, ct)
            ?? throw ScrimWrites.NotFound();
        var teamId = await ScrimsService.RequireTeamIdAsync(_context, request.TeamPublicId, ct);
        await TeamAuth.RequireStandingAsync(_context, teamId, caller.Id, TeamRankCodes.Manager, ct);
        if (teamId == target.IdTeam)
            throw new BadRequestException("SCRIM_OWN_TEAM", "A team does not play against itself");

        var notices = await ScrimWrites.ForTeamsAsync<List<ScrimNotice>>(
            _context,
            [target.IdTeam, teamId],
            async () =>
            {
                var now = DateTime.UtcNow;
                var scrim = await ScrimWrites.LoadAsync(_context, target.Id, ct);
                EnsureOpen(scrim, now);
                if (scrim.ScrimRequests.FirstOrDefault(r => r.IdTeam == teamId) is { } existing)
                {
                    return existing.Refused
                        ? throw new BadRequestException("SCRIM_REFUSED", "The host already declined this team")
                        : [];
                }

                await ScrimWrites.EnsureFreeAsync(_context, teamId, scrim.DateHourBegin, scrim.DateHourEnd, ct);
                _context.ScrimRequests.Add(new ScrimRequest
                {
                    PublicId = Guid.NewGuid(),
                    CreationDate = now,
                    ModificationDate = now,
                    IdScrim = scrim.Id,
                    IdTeam = teamId,
                });
                var name = await _context.Teams.Where(t => t.Id == teamId).Select(t => t.Entitled).FirstAsync(ct);
                return [new ScrimNotice(ScrimNoticeKind.Requested, scrim.IdTeam, name, scrim.PublicId)];
            },
            ct);

        await notifications.SendAsync(notices, caller.Id, ct);
        return await ScrimViews.GetAsync(_context, target.PublicId, caller.Id, ct);
    }

    /// <summary>
    /// The host accepts a team, which books both of them, or declines it.
    /// </summary>
    public async Task<ScrimDto> ReviewAsync(BusMessage message, ScrimRequestReviewRequest request, CancellationToken ct)
    {
        var (caller, target) = await RequireRequestAsync(message, request.PublicId, ct);
        var hostId = target.IdScrimNavigation.IdTeam;
        await TeamAuth.RequireStandingAsync(_context, hostId, caller.Id, TeamRankCodes.Manager, ct);

        var notices = await ScrimWrites.ForTeamsAsync<List<ScrimNotice>>(
            _context,
            [hostId, target.IdTeam],
            async () =>
            {
                var now = DateTime.UtcNow;
                var scrim = await ScrimWrites.LoadAsync(_context, target.IdScrim, ct);
                EnsureOpen(scrim, now);
                var pending = scrim.ScrimRequests.FirstOrDefault(r => r.Id == target.Id && !r.Refused) ?? throw NotFound();
                if (!request.Accept)
                {
                    pending.Refused = true;
                    pending.ModificationDate = now;
                    return [new ScrimNotice(ScrimNoticeKind.Refused, pending.IdTeam, scrim.IdTeamNavigation.Entitled, scrim.PublicId)];
                }

                await ScrimWrites.EnsureFreeAsync(_context, hostId, scrim.DateHourBegin, scrim.DateHourEnd, ct);
                await ScrimWrites.EnsureFreeAsync(_context, pending.IdTeam, scrim.DateHourBegin, scrim.DateHourEnd, ct);
                return await ScrimWrites.StageMatchAsync(_context, scrim, pending.IdTeamNavigation, now, ct);
            },
            ct);

        await notifications.SendAsync(notices, caller.Id, ct);
        return await ScrimViews.GetAsync(_context, target.IdScrimNavigation.PublicId, caller.Id, ct);
    }

    /// <summary>
    /// The team takes its request back before the host answers.
    /// </summary>
    private async Task<ScrimDto> DeleteAsync(BusMessage message, CancellationToken ct)
    {
        var request = ScrimsService.Parse<ScrimTargetRequest>(message);
        var (caller, target) = await RequireRequestAsync(message, request.PublicId, ct);
        await TeamAuth.RequireStandingAsync(_context, target.IdTeam, caller.Id, TeamRankCodes.Manager, ct);

        await ScrimWrites.ForTeamsAsync(
            _context,
            [target.IdScrimNavigation.IdTeam, target.IdTeam],
            async () =>
            {
                var pending = await _context.ScrimRequests.FirstOrDefaultAsync(r => r.Id == target.Id && !r.Refused, ct)
                    ?? throw NotFound();
                _context.ScrimRequests.Remove(pending);
                return true;
            },
            ct);

        return await ScrimViews.GetAsync(_context, target.IdScrimNavigation.PublicId, caller.Id, ct);
    }

    private static void EnsureOpen(Scrim scrim, DateTime now)
    {
        ScrimWrites.EnsureNotStarted(scrim, now);
        if (scrim.IdOpponent is not null)
            throw new BadRequestException("SCRIM_TAKEN", "This scrim already has an opponent");
    }

    private static NotFoundException NotFound() => new("SCRIM_REQUEST_NOT_FOUND", "This request no longer waits for an answer");

    private async Task<(Player Caller, ScrimRequest Target)> RequireRequestAsync(BusMessage message, Guid publicId, CancellationToken ct)
    {
        var caller = await CallerAuth.RequirePlayerAsync<Player>(_context, message, ct);
        var target = await _context.ScrimRequests.AsNoTracking()
            .Include(r => r.IdScrimNavigation)
            .FirstOrDefaultAsync(r => r.PublicId == publicId, ct)
            ?? throw NotFound();
        return (caller, target);
    }
}
