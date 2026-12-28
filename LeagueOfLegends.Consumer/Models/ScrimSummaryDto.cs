namespace LeagueOfLegends.Consumer.Models;

public class ScrimSummaryDto
{
    public Guid PublicId { get; set; }

    public DateTime Begin { get; set; }

    public DateTime End { get; set; }

    public string Format { get; set; } = "";

    public ScrimTeamDto Host { get; set; } = new();

    /// <summary>
    /// Null while the host looks for an opponent.
    /// </summary>
    public ScrimTeamDto? Opponent { get; set; }

    /// <summary>
    /// The viewer is the captain or the manager of the host.
    /// </summary>
    public bool CanManage { get; set; }

    /// <summary>
    /// Requests waiting for an answer. Zero for whoever does not manage the scrim.
    /// </summary>
    public int PendingRequestCount { get; set; }

    /// <summary>
    /// A team of the viewer waits for an answer.
    /// </summary>
    public bool ViewerRequested { get; set; }
}
