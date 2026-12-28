using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Platform;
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
/// Scrims between teams. The captain and the manager act for the whole team.
/// </summary>
public class ScrimsService(
    LeagueOfLegendsDbContext context,
    IPlatformSanctionsClient sanctions,
    IScrimNotifications notifications) : IBusService
{
    private const int MaxListed = 200;
    private const int MaxOpenPerTeam = 10;
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(12);
    private static readonly TimeSpan MaxNotice = TimeSpan.FromDays(92);
    private readonly LeagueOfLegendsDbContext _context = context;

    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;
    public string Resource => "Scrims";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        switch (message.Action?.ToUpperInvariant())
        {
            case "SEARCH":
                return JsonSafe.Serialize(await SearchAsync(message, ct));

            case "LISTMINE":
                return JsonSafe.Serialize(await ListMineAsync(message, ct));

            case "GET":
                return JsonSafe.Serialize(await GetAsync(message, ct));

            case "CREATE":
                return JsonSafe.Serialize(await CreateAsync(message, ct));

            case "CANCEL":
                return JsonSafe.Serialize(await CancelAsync(message, ct));

            case "WITHDRAW":
                return JsonSafe.Serialize(await WithdrawAsync(message, ct));
        }

        throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented");
    }

    /// <summary>
    /// Coming scrims whose host still looks for an opponent.
    /// </summary>
    private async Task<List<ScrimSummaryDto>> SearchAsync(BusMessage message, CancellationToken ct)
    {
        var viewer = await CallerAuth.FindPlayerIdAsync<Player>(_context, message, ct);
        var now = DateTime.UtcNow;
        var open = _context.Scrims.AsNoTracking().Where(s => s.IdOpponent == null && s.DateHourBegin > now);
        return await ScrimViews.SummariesAsync(_context, Listed(open), viewer, ct);
    }

    /// <summary>
    /// What the teams of the caller will play, propose or have asked for.
    /// </summary>
    private async Task<List<ScrimSummaryDto>> ListMineAsync(BusMessage message, CancellationToken ct)
    {
        var caller = await CallerAuth.RequirePlayerAsync<Player>(_context, message, ct);
        var now = DateTime.UtcNow;
        var teams = _context.TeamMembers.Where(m => m.IdPlayer == caller.Id).Select(m => m.IdTeam);
        var mine = _context.Scrims.AsNoTracking().Where(s =>
            (s.IdOpponent != null && s.DateHourEnd > now && (teams.Contains(s.IdTeam) || teams.Contains(s.IdOpponent.Value)))
            || (s.IdOpponent == null && s.DateHourBegin > now
                && (teams.Contains(s.IdTeam) || s.ScrimRequests.Any(r => !r.Refused && teams.Contains(r.IdTeam)))));

        return await ScrimViews.SummariesAsync(_context, Listed(mine), caller.Id, ct);
    }

    private static IQueryable<Scrim> Listed(IQueryable<Scrim> scrims) =>
        scrims.OrderBy(s => s.DateHourBegin).ThenBy(s => s.Id).Take(MaxListed);

    private async Task<ScrimDto> GetAsync(BusMessage message, CancellationToken ct)
    {
        var viewer = await CallerAuth.FindPlayerIdAsync<Player>(_context, message, ct);
        return await ScrimViews.GetAsync(_context, message.PublicId ?? Guid.Empty, viewer, ct);
    }

    private async Task<ScrimDto> CreateAsync(BusMessage message, CancellationToken ct)
    {
        var request = Parse<ScrimCreateRequest>(message);
        var caller = await CallerAuth.RequirePlayerAsync<Player>(_context, message, ct);
        await sanctions.EnsureCanPublishAsync(message, ct);

        var now = DateTime.UtcNow;
        var (begin, end) = (request.Begin.ToUniversalTime(), request.End.ToUniversalTime());
        if (begin <= now || begin > now + MaxNotice || end <= begin || end - begin > MaxDuration)
            throw new BadRequestException("SCRIM_DATES", "A scrim starts within three months and lasts 12 hours at most");
        if (!ScrimFormatCodes.All.Contains(request.Format))
            throw new BadRequestException("SCRIM_FORMAT", $"Unknown format '{request.Format}'");

        var teamId = await RequireTeamIdAsync(_context, request.TeamPublicId, ct);
        await TeamAuth.RequireStandingAsync(_context, teamId, caller.Id, TeamRankCodes.Manager, ct);

        var publicId = await ScrimWrites.ForTeamsAsync(
            _context,
            [teamId],
            async () =>
            {
                await ScrimWrites.EnsureFreeAsync(_context, teamId, begin, end, ct);
                var open = await _context.Scrims.CountAsync(
                    s => s.IdTeam == teamId && s.IdOpponent == null && s.DateHourBegin > now, ct);
                if (open >= MaxOpenPerTeam)
                    throw new BadRequestException("SCRIM_LIMIT", $"A team proposes at most {MaxOpenPerTeam} scrims at once");

                var scrim = new Scrim
                {
                    PublicId = Guid.NewGuid(),
                    CreationDate = now,
                    ModificationDate = now,
                    IdTeam = teamId,
                    DateHourBegin = begin,
                    DateHourEnd = end,
                    Format = request.Format!,
                };
                _context.Scrims.Add(scrim);
                return scrim.PublicId;
            },
            ct);

        return await ScrimViews.GetAsync(_context, publicId, caller.Id, ct);
    }

    /// <summary>
    /// The host gives up its scrim, confirmed or not.
    /// </summary>
    private async Task<ScrimTargetRequest> CancelAsync(BusMessage message, CancellationToken ct)
    {
        var (caller, target) = await RequireScrimAsync(message, ct);
        await TeamAuth.RequireStandingAsync(_context, target.IdTeam, caller.Id, TeamRankCodes.Manager, ct);

        var notices = await ScrimWrites.ForTeamsAsync(
            _context,
            [target.IdTeam],
            async () =>
            {
                var scrim = await ScrimWrites.LoadAsync(_context, target.Id, ct);
                ScrimWrites.EnsureNotStarted(scrim, DateTime.UtcNow);
                return ScrimWrites.StageCancellation(_context, scrim);
            },
            ct);

        await notifications.SendAsync(notices, caller.Id, ct);
        return new ScrimTargetRequest { PublicId = target.PublicId };
    }

    /// <summary>
    /// The opponent gives up a confirmed match, and the host looks for another one.
    /// </summary>
    private async Task<ScrimDto> WithdrawAsync(BusMessage message, CancellationToken ct)
    {
        var (caller, target) = await RequireScrimAsync(message, ct);
        if (target.IdOpponent is not { } opponentId)
            throw NotConfirmed();
        await TeamAuth.RequireStandingAsync(_context, opponentId, caller.Id, TeamRankCodes.Manager, ct);

        var notice = await ScrimWrites.ForTeamsAsync(
            _context,
            [target.IdTeam, opponentId],
            async () =>
            {
                var now = DateTime.UtcNow;
                var scrim = await ScrimWrites.LoadAsync(_context, target.Id, ct);
                if (scrim.IdOpponent != opponentId)
                    throw NotConfirmed();
                ScrimWrites.EnsureNotStarted(scrim, now);
                return ScrimWrites.StageWithdrawal(scrim, scrim.IdOpponentNavigation!, now);
            },
            ct);

        await notifications.SendAsync([notice], caller.Id, ct);
        return await ScrimViews.GetAsync(_context, target.PublicId, caller.Id, ct);

        static BadRequestException NotConfirmed() => new("SCRIM_NOT_CONFIRMED", "Your team does not play this scrim");
    }

    internal static async Task<int> RequireTeamIdAsync(LeagueOfLegendsDbContext context, Guid publicId, CancellationToken ct) =>
        await context.Teams.AsNoTracking().Where(t => t.PublicId == publicId).Select(t => (int?)t.Id).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("TEAM_NOT_FOUND", "Team not found");

    private async Task<(Player Caller, Scrim Target)> RequireScrimAsync(BusMessage message, CancellationToken ct)
    {
        var request = Parse<ScrimTargetRequest>(message);
        var caller = await CallerAuth.RequirePlayerAsync<Player>(_context, message, ct);
        var target = await _context.Scrims.AsNoTracking().FirstOrDefaultAsync(s => s.PublicId == request.PublicId, ct)
            ?? throw ScrimWrites.NotFound();
        return (caller, target);
    }

    internal static TRequest Parse<TRequest>(BusMessage message) =>
        string.IsNullOrWhiteSpace(message.Data)
            ? throw new BadRequestException("DATA_MANDATORY", "Data mandatory")
            : ConsumerParamParser.ToObject<TRequest>(message.Data);
}
