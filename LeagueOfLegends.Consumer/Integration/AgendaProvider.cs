using GamersCommunity.Core.Agenda;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using LeagueOfLegends.Consumer.Models;
using LeagueOfLegends.Consumer.Services;
using LeagueOfLegends.Consumer.Services.Data;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace LeagueOfLegends.Consumer.Integration;

/// <summary>
/// Scrims of the player on their profile page, and the match requests their teams must answer.
/// </summary>
public sealed class AgendaProvider(LeagueOfLegendsDbContext context, ScrimRequestsService scrimRequests) : IGameAgendaProvider
{
    private const int MaxListed = 50;

    public async Task<GameAgenda> ListAsync(BusMessage message, CancellationToken ct = default)
    {
        if (await CallerAuth.FindPlayerIdAsync<Player>(context, message, ct) is not { } playerId)
            return new GameAgenda();

        var now = DateTime.UtcNow;
        return new GameAgenda
        {
            Outings = await ListOutingsAsync(playerId, now, ct),
            Requests = await ListRequestsAsync(playerId, now, ct),
        };
    }

    public Task AnswerAsync(BusMessage message, GameAgendaAnswer answer, CancellationToken ct = default) =>
        scrimRequests.ReviewAsync(message, new ScrimRequestReviewRequest { PublicId = answer.PublicId, Accept = answer.Accept }, ct);

    private async Task<List<GameOuting>> ListOutingsAsync(int playerId, DateTime now, CancellationToken ct)
    {
        var teams = context.TeamMembers.Where(m => m.IdPlayer == playerId).Select(m => m.IdTeam);
        var scrims = await ScrimViews.PlayedBy(context, playerId, now)
            .OrderBy(s => s.DateHourBegin)
            .ThenBy(s => s.Id)
            .Take(MaxListed)
            .Select(s => new
            {
                s.PublicId,
                s.DateHourBegin,
                s.DateHourEnd,
                s.Format,
                Host = s.IdTeamNavigation.Entitled,
                Hosting = teams.Contains(s.IdTeam),
                Opponent = s.IdOpponentNavigation != null ? s.IdOpponentNavigation.Entitled : null,
                Asking = s.ScrimRequests
                    .Where(r => !r.Refused && teams.Contains(r.IdTeam))
                    .OrderBy(r => r.Id)
                    .Select(r => r.IdTeamNavigation.Entitled)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        return [.. scrims.Select(s =>
        {
            var (title, status) = s switch
            {
                { Opponent: { } opponent } => (Versus(s.Host, opponent), Text("Match confirmed", "Match confirmé")),
                { Hosting: false, Asking: { } asking } => (Versus(s.Host, asking), Text("Request sent", "Demande envoyée")),
                _ => (
                    Text($"{s.Host} looks for an opponent", $"{s.Host} cherche un adversaire"),
                    Text("No opponent yet", "Pas encore d'adversaire")),
            };
            return new GameOuting
            {
                PublicId = s.PublicId,
                Title = title,
                Details = FormatOf(s.Format),
                Begin = Utc(s.DateHourBegin),
                End = Utc(s.DateHourEnd),
                Status = status,
                Confirmed = s.Opponent is not null,
                Path = $"/scrims/{s.PublicId}",
            };
        })];
    }

    private async Task<List<GameRequest>> ListRequestsAsync(int playerId, DateTime now, CancellationToken ct)
    {
        var led = ScrimViews.LedBy(context, playerId).Select(t => t.Id);
        var requests = await context.ScrimRequests.AsNoTracking()
            .Where(r => !r.Refused
                        && r.IdScrimNavigation.IdOpponent == null
                        && r.IdScrimNavigation.DateHourBegin > now
                        && led.Contains(r.IdScrimNavigation.IdTeam))
            .OrderBy(r => r.IdScrimNavigation.DateHourBegin)
            .ThenBy(r => r.Id)
            .Take(MaxListed)
            .Select(r => new
            {
                r.PublicId,
                r.IdScrimNavigation.DateHourBegin,
                r.IdScrimNavigation.DateHourEnd,
                r.IdScrimNavigation.Format,
                Host = r.IdScrimNavigation.IdTeamNavigation.Entitled,
                Team = r.IdTeamNavigation.Entitled,
                TeamPublicId = r.IdTeamNavigation.PublicId,
            })
            .ToListAsync(ct);

        return [.. requests.Select(r => new GameRequest
        {
            PublicId = r.PublicId,
            Title = Text($"{r.Team} wants to play {r.Host}", $"{r.Team} veut jouer contre {r.Host}"),
            Details = FormatOf(r.Format),
            Begin = Utc(r.DateHourBegin),
            End = Utc(r.DateHourEnd),
            Path = $"/teams/{r.TeamPublicId}",
            PathLabel = Text("See the team", "Voir l'équipe"),
        })];
    }

    private static Dictionary<string, string> Versus(string host, string opponent) =>
        Text($"{host} vs {opponent}", $"{host} contre {opponent}");

    private static Dictionary<string, string> FormatOf(string format) => format switch
    {
        ScrimFormatCodes.BestOfOne => Text("Scrim, one game", "Scrim, une manche"),
        ScrimFormatCodes.BestOfThree => Text("Scrim, best of three", "Scrim, trois manches"),
        ScrimFormatCodes.BestOfFive => Text("Scrim, best of five", "Scrim, cinq manches"),
        _ => Text("Scrim", "Scrim"),
    };

    private static Dictionary<string, string> Text(string en, string fr) => new() { ["en"] = en, ["fr"] = fr };

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
