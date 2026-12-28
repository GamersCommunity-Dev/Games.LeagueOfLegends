namespace LeagueOfLegends.Consumer.Models;

public class ScrimCreateRequest
{
    public Guid TeamPublicId { get; set; }

    public DateTime Begin { get; set; }

    public DateTime End { get; set; }

    public string? Format { get; set; }
}
