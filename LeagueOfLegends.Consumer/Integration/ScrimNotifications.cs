using GamersCommunity.Core.Notifications;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace LeagueOfLegends.Consumer.Integration;

/// <summary>
/// Kinds are declared in <c>game.json</c>.
/// </summary>
public sealed class ScrimNotifications(LeagueOfLegendsDbContext context, IGameNotifier notifier) : IScrimNotifications
{
    public const string RequestReceived = "scrim_request";
    public const string ScrimUpdated = "scrim_update";

    private static readonly string[] Organizers = [TeamRankCodes.Captain, TeamRankCodes.Manager];

    public async Task SendAsync(IReadOnlyList<ScrimNotice> notices, int? actorPlayerId, CancellationToken ct)
    {
        foreach (var notice in notices)
        {
            var recipients = await context.TeamMembers.AsNoTracking()
                .Where(m => m.IdTeam == notice.TeamId
                            && m.IdPlayer != actorPlayerId
                            && (notice.WholeTeam || Organizers.Contains(m.IdTeamRankNavigation.Code))
                            && m.IdPlayerNavigation.PlatformUserPublicId != null)
                .Select(m => m.IdPlayerNavigation.PlatformUserPublicId!.Value)
                .Distinct()
                .ToListAsync(ct);
            if (recipients.Count == 0)
                continue;

            var (title, body) = TextOf(notice);
            await notifier.NotifyAsync(
                new GameNotification
                {
                    Kind = notice.Kind == ScrimNoticeKind.Requested ? RequestReceived : ScrimUpdated,
                    Recipients = recipients,
                    Title = new Dictionary<string, string> { ["en"] = title.En, ["fr"] = title.Fr },
                    Body = new Dictionary<string, string> { ["en"] = body.En, ["fr"] = body.Fr },
                    // A cancelled scrim has no page anymore.
                    Path = notice.Kind == ScrimNoticeKind.Cancelled ? "/scrims" : $"/scrims/{notice.ScrimPublicId}",
                },
                ct);
        }
    }

    private static ((string En, string Fr) Title, (string En, string Fr) Body) TextOf(ScrimNotice notice) => notice.Kind switch
    {
        ScrimNoticeKind.Requested => (
            ($"{notice.Other} wants to play you", $"{notice.Other} veut jouer contre vous"),
            ("Look at the team, then accept or decline the match.", "Regardez l'équipe, puis acceptez ou refusez le match.")),
        ScrimNoticeKind.Confirmed => (
            ($"Scrim confirmed against {notice.Other}", $"Scrim confirmé contre {notice.Other}"),
            ("Your team is withdrawn from the other scrims at that time.", "Votre équipe est retirée des autres scrims sur ce créneau.")),
        ScrimNoticeKind.Refused => (
            ($"{notice.Other} declined the match", $"{notice.Other} a refusé le match"),
            ("Other teams are looking for an opponent.", "D'autres équipes cherchent un adversaire.")),
        ScrimNoticeKind.PlayedByAnother => (
            ($"{notice.Other} plays another team", $"{notice.Other} joue contre une autre équipe"),
            ("Your request is closed. Other teams are looking for an opponent.", "Votre demande est close. D'autres équipes cherchent un adversaire.")),
        ScrimNoticeKind.OpponentWithdrew => (
            ($"{notice.Other} withdrew from the scrim", $"{notice.Other} s'est retirée du scrim"),
            ("Your scrim is open again to other teams.", "Votre scrim est de nouveau ouvert aux autres équipes.")),
        _ => (
            ($"Scrim of {notice.Other} cancelled", $"Scrim de {notice.Other} annulé"),
            ("The match will not take place.", "Le match n'aura pas lieu.")),
    };
}
