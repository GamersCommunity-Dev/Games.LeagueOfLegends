namespace LeagueOfLegends.Consumer.Models;

/// <summary>
/// A team the viewer may sign up as its captain or manager.
/// </summary>
public class ScrimViewerTeamDto
{
    public Guid PublicId { get; set; }

    public string Entitled { get; set; } = "";

    public string Discriminator { get; set; } = "";

    /// <summary>
    /// The team already plays a confirmed match at that time.
    /// </summary>
    public bool Busy { get; set; }

    public Guid? RequestPublicId { get; set; }

    public bool Refused { get; set; }
}
