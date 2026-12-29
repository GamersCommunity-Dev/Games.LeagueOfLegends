using GamersCommunity.Core.Exceptions;
using LeagueOfLegends.Consumer.Models;

namespace LeagueOfLegends.Consumer.Services;

/// <summary>
/// Crests a team may wear. The front offers the same ones (<c>src/app/shared/models/team-crest.ts</c>).
/// </summary>
internal static class TeamCrests
{
    private const int LastEmblem = 90;
    private const int LastColor = 5;

    /// <summary>Logos of the MSI and Worlds events: they are Riot brands, which fan projects may not use.</summary>
    private static readonly int[] BrandEmblems = [49, 52, 75, 76, 80];

    /// <summary>The front serves the crests, at the address the game announces to the Platform.</summary>
    public static string? Url(string frontUrl, int? emblem, int? color) =>
        emblem is null || color is null ? null : $"{frontUrl.TrimEnd('/')}/lol-crests/{emblem}-{color}.webp";

    public static void EnsureAllowed(TeamCrestDto? crest)
    {
        if (crest is null)
            return;

        if (crest.Emblem is < 1 or > LastEmblem || crest.Color is < 1 or > LastColor || BrandEmblems.Contains(crest.Emblem))
            throw new BadRequestException("VALIDATION", "Unknown team crest");
    }
}
