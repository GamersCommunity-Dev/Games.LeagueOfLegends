using GamersCommunity.Core.Database;

namespace LeagueOfLegends.Database.Models;

/// <summary>
/// A team asks to play a scrim. A refused request stays, so that the team cannot ask again and again.
/// </summary>
public class ScrimRequest : IKeyTable
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    public int IdScrim { get; set; }

    public int IdTeam { get; set; }

    public bool Refused { get; set; }

    public virtual Scrim IdScrimNavigation { get; set; } = null!;

    public virtual Team IdTeamNavigation { get; set; } = null!;
}
