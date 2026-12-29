namespace LeagueOfLegends.Consumer.Models;

/// <summary>
/// Clash logo a team wears, in one of the five colourings the game ships for it.
/// </summary>
public sealed class TeamCrestDto
{
    public int Emblem { get; init; }

    public int Color { get; init; }
}
