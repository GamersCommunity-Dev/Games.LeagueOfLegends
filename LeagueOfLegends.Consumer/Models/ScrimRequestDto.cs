namespace LeagueOfLegends.Consumer.Models;

public class ScrimRequestDto
{
    public Guid PublicId { get; set; }

    public ScrimTeamDto Team { get; set; } = new();
}
