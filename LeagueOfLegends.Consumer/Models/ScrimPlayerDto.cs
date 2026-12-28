namespace LeagueOfLegends.Consumer.Models;

public class ScrimPlayerDto
{
    public Guid PlayerPublicId { get; set; }

    public string Nickname { get; set; } = "";

    public string? LaneCode { get; set; }

    public string? SoloTier { get; set; }
}
