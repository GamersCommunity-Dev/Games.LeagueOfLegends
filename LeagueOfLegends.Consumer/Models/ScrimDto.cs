namespace LeagueOfLegends.Consumer.Models;

public class ScrimDto
{
    public ScrimSummaryDto Summary { get; set; } = new();

    /// <summary>
    /// Requests waiting for an answer, for the captain and manager of the host only.
    /// </summary>
    public List<ScrimRequestDto> Requests { get; set; } = [];

    /// <summary>
    /// Teams the viewer can sign up, the host excluded.
    /// </summary>
    public List<ScrimViewerTeamDto> ViewerTeams { get; set; } = [];

    /// <summary>
    /// The viewer is the captain or the manager of the opponent, and may withdraw from the match.
    /// </summary>
    public bool CanWithdraw { get; set; }
}
