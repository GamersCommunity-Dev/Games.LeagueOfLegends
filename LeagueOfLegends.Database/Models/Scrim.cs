using GamersCommunity.Core.Database;

namespace LeagueOfLegends.Database.Models;

/// <summary>
/// A slot a team offers to play against another one. Without an opponent, other teams may still ask for the match.
/// </summary>
public class Scrim : IKeyTable
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    public int IdTeam { get; set; }

    public int? IdOpponent { get; set; }

    public DateTime DateHourBegin { get; set; }

    public DateTime DateHourEnd { get; set; }

    /// <summary>
    /// One of <see cref="ScrimFormatCodes"/>.
    /// </summary>
    public string Format { get; set; } = null!;

    public virtual Team IdTeamNavigation { get; set; } = null!;

    public virtual Team? IdOpponentNavigation { get; set; }

    public virtual ICollection<ScrimRequest> ScrimRequests { get; set; } = [];
}
