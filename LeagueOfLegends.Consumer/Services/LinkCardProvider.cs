using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.LinkCards;
using GamersCommunity.Core.Rabbit;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LeagueOfLegends.Consumer.Services;

/// <summary>
/// Cards of the pages of the game, for the chats of the site and for Discord and the like.
/// </summary>
public sealed class LinkCardProvider(LeagueOfLegendsDbContext context, IOptions<GameRegistrationSettings> registration) : IGameLinkCardProvider
{
    public async Task<GameLinkCard?> FindAsync(string path, BusMessage message, CancellationToken ct = default) =>
        path.Split('/') is ["", var page, var id] && Guid.TryParse(id, out var publicId)
            ? page switch
            {
                "players" => await PlayerAsync(publicId, ct),
                "teams" => await TeamAsync(publicId, ct),
                "scrims" => await ScrimAsync(publicId, ct),
                _ => null,
            }
            : null;

    private async Task<GameLinkCard> PlayerAsync(Guid publicId, CancellationToken ct)
    {
        var player = await context.Players.AsNoTracking()
            .Where(p => p.PublicId == publicId)
            .Select(p => new
            {
                Identity = context.PlatformUserSnapshots
                    .Where(s => s.PlatformUserPublicId == p.PlatformUserPublicId)
                    .Select(s => new { s.Nickname, s.Discriminator, s.AvatarUrl })
                    .FirstOrDefault(),
                p.GameName,
                p.TagLine,
                p.SoloTier,
                p.SoloDivision,
                p.FlexTier,
                p.FlexDivision,
                Lane = p.IdPrimaryLaneNavigation != null ? p.IdPrimaryLaneNavigation.Code : null,
                Region = p.IdRegionNavigation != null ? p.IdRegionNavigation.Code : null,
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        return new GameLinkCard
        {
            Kind = Text("Player sheet", "Fiche de joueur"),
            Title = player.Identity?.Nickname ?? "Player",
            Suffix = string.IsNullOrEmpty(player.Identity?.Discriminator) ? null : $"#{player.Identity.Discriminator}",
            ImageUrl = string.IsNullOrEmpty(player.Identity?.AvatarUrl) ? null : player.Identity.AvatarUrl,
            Line = player is { GameName: { Length: > 0 } name, TagLine: { Length: > 0 } tag } ? Text($"{name}#{tag}") : null,
            Facts = Known(
                Rank("Solo", player.SoloTier, player.SoloDivision),
                Rank("Flex", player.FlexTier, player.FlexDivision),
                Term(player.Lane),
                Term(player.Region)),
        };
    }

    private async Task<GameLinkCard> TeamAsync(Guid publicId, CancellationToken ct)
    {
        var team = await context.Teams.AsNoTracking()
            .Where(t => t.PublicId == publicId)
            .Select(t => new
            {
                t.Entitled,
                t.Discriminator,
                t.Tag,
                t.Sentence,
                t.CrestEmblem,
                t.CrestColor,
                Region = t.IdRegionNavigation != null ? t.IdRegionNavigation.Code : null,
                Players = t.TeamMembers
                    .Where(m => TeamRankCodes.PlayerSlots.Contains(m.IdTeamRankNavigation.Code))
                    .Select(m => new { m.RosterKind, m.IdPlayerNavigation.SoloTier })
                    .ToList(),
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("TEAM_NOT_FOUND", "Team not found");

        var facts = new List<IReadOnlyDictionary<string, string>>();
        if (ScrimViews.AverageTier(team.Players.Where(p => p.RosterKind == RosterKindCodes.Main).Select(p => p.SoloTier)) is { } tier)
            facts.Add(Text($"Average rank {Term(tier)}", $"Rang moyen {Term(tier)}"));
        facts.AddRange(Known(team.Tag ?? "", Term(team.Region)));
        facts.Add(team.Players.Count == 1
            ? Text("1 player", "1 joueur")
            : Text($"{team.Players.Count} players", $"{team.Players.Count} joueurs"));

        return new GameLinkCard
        {
            Kind = Text("Team", "Équipe"),
            Title = team.Entitled,
            Suffix = $"#{team.Discriminator}",
            ImageUrl = TeamCrests.Url(registration.Value.FrontUrl, team.CrestEmblem, team.CrestColor),
            LineHtml = team.Sentence,
            Facts = facts,
        };
    }

    /// <summary>
    /// Described the same way to everybody: what a team proposes or plays is public.
    /// </summary>
    private async Task<GameLinkCard> ScrimAsync(Guid publicId, CancellationToken ct)
    {
        var scrims = await ScrimViews.SummariesAsync(context, context.Scrims.AsNoTracking().Where(s => s.PublicId == publicId), null, ct);
        var scrim = scrims.FirstOrDefault() ?? throw ScrimWrites.NotFound();
        var host = scrim.Host.Entitled;
        var title = scrim.Opponent is { } opponent
            ? Text($"{host} vs {opponent.Entitled}", $"{host} contre {opponent.Entitled}")
            : Text($"{host} is looking for an opponent", $"{host} cherche un adversaire");
        var region = scrim.Host.RegionCode is { } code ? $" · {Term(code)}" : "";

        return new GameLinkCard
        {
            Kind = Text("Scrim"),
            Title = title["en"],
            LocalizedTitle = title,
            Date = new GameLinkCardDate(scrim.Begin),
            Facts =
            [
                scrim.Format switch
                {
                    ScrimFormatCodes.BestOfOne => Text("One game", "Une manche"),
                    ScrimFormatCodes.BestOfThree => Text("Best of three", "Trois manches (BO3)"),
                    ScrimFormatCodes.BestOfFive => Text("Best of five", "Cinq manches (BO5)"),
                    _ => Text(scrim.Format),
                },
                scrim.Host.AverageTier is { } tier ? Text(Term(tier) + region) : Text("Unranked" + region, "Non classé" + region),
            ],
        };
    }

    private static string Rank(string queue, string? tier, string? division) =>
        string.IsNullOrEmpty(tier) ? "" : $"{queue} {Term(tier)} {Term(division)}".TrimEnd();

    /// <summary>
    /// Name of a reference item, same as <c>gameTerm</c> in the front.
    /// </summary>
    private static string Term(string? value) => value switch
    {
        null or "" => "",
        "euw" => "EU West",
        "eune" => "EU Nordic & East",
        "na" => "North America",
        "kr" => "Korea",
        "4" => "IV",
        "3" => "III",
        "2" => "II",
        "1" => "I",
        _ => string.Join(' ', value.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + w[1..])),
    };

    private static IReadOnlyDictionary<string, string>[] Known(params string[] facts) =>
        [.. facts.Where(fact => fact.Length > 0).Select(fact => Text(fact))];

    private static Dictionary<string, string> Text(string en, string? fr = null) =>
        fr is null ? new() { ["en"] = en } : new() { ["en"] = en, ["fr"] = fr };
}
