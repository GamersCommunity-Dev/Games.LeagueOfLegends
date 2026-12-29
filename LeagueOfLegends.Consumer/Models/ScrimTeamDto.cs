namespace LeagueOfLegends.Consumer.Models;

/// <summary>
/// A team as its opponents see it: enough to tell whether the match is worth playing.
/// </summary>
public class ScrimTeamDto
{
    public Guid PublicId { get; set; }

    public string Entitled { get; set; } = "";

    public string Discriminator { get; set; } = "";

    public string? Tag { get; set; }

    public TeamCrestDto? Crest { get; set; }

    public string? RegionCode { get; set; }

    /// <summary>
    /// Average solo queue tier of the line-up. Null when nobody in it is ranked.
    /// </summary>
    public string? AverageTier { get; set; }

    /// <summary>
    /// Main roster, in lane order.
    /// </summary>
    public List<ScrimPlayerDto> LineUp { get; set; } = [];
}
