using System.Text.Json;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Tests;
using Xunit;

namespace LeagueOfLegends.Tests.Integration;

[Collection(ConsumerCollection.Name)]
public class ScrimLifecycleTests(ConsumerFixture consumer) : ConsumerScenario(consumer)
{
    private static readonly DateTime Evening = DateTime.UtcNow.Date.AddDays(7).AddHours(20);

    [IntegrationFact]
    public async Task A_captain_or_a_manager_signs_the_team_up_and_nobody_else()
    {
        var host = await CreateTeamAsync("Nightfall");
        var guest = await CreateTeamAsync("Redwood");
        var (manager, _) = await LoadPlayerAsync();
        var (coach, _) = await LoadPlayerAsync();
        await JoinAsync(guest.Team, "manager", manager, guest.Captain);
        await JoinAsync(guest.Team, "coach", coach, guest.Captain);

        var scrim = Id((await ProposeAsync(host, Evening)).GetProperty("summary"));
        Assert.Contains(scrim, Ids(await Consumer.SendAsync("Scrims", "Search")));
        await RefusedAsync("TEAM_RANK_REQUIRED", RequestAsync(scrim, (coach, guest.Team)));
        await RefusedAsync("TEAM_MEMBER_REQUIRED", RequestAsync(scrim, (host.Captain, guest.Team)));
        await RefusedAsync("SCRIM_OWN_TEAM", RequestAsync(scrim, host));

        var asked = await RequestAsync(scrim, (manager, guest.Team));
        var mine = Assert.Single(asked.GetProperty("viewerTeams").EnumerateArray());
        var request = mine.GetProperty("requestPublicId").GetGuid();
        Assert.True(asked.GetProperty("summary").GetProperty("viewerRequested").GetBoolean());

        // Only the host sees who asks, with the line-up of the team.
        Assert.Empty(asked.GetProperty("requests").EnumerateArray());
        var received = Assert.Single((await GetAsync(scrim, host.Captain)).GetProperty("requests").EnumerateArray());
        Assert.Equal(guest.Team, Id(received.GetProperty("team")));
        Assert.Equal(1, (await GetAsync(scrim, host.Captain)).GetProperty("summary").GetProperty("pendingRequestCount").GetInt32());
        Assert.Equal(0, (await GetAsync(scrim, null)).GetProperty("summary").GetProperty("pendingRequestCount").GetInt32());
        await RefusedAsync("TEAM_MEMBER_REQUIRED", ReviewAsync(request, true, manager));

        // A coach sees what the team plays, asked or proposed.
        Assert.Equal([scrim], Ids(await Consumer.SendAsync("Scrims", "ListMine", caller: coach)));

        await Consumer.SendAsync("ScrimRequests", "Delete", new { publicId = request }, guest.Captain);
        request = RequestOf(await RequestAsync(scrim, guest));
        await ReviewAsync(request, false, host.Captain);
        await RefusedAsync("SCRIM_REFUSED", RequestAsync(scrim, guest));
        Assert.Empty(Ids(await Consumer.SendAsync("Scrims", "ListMine", caller: coach)));
    }

    [IntegrationFact]
    public async Task An_accepted_match_withdraws_both_teams_from_the_same_hour()
    {
        var host = await CreateTeamAsync("Host");
        var guest = await CreateTeamAsync("Guest");
        var other = await CreateTeamAsync("Other");
        var scrim = await ProposedAsync(host, Evening);
        var hostOverlap = await ProposedAsync(host, Evening.AddHours(1));
        var guestOverlap = await ProposedAsync(guest, Evening.AddHours(-1));
        var guestNextDay = await ProposedAsync(guest, Evening.AddDays(1));
        var guestRightAfter = await ProposedAsync(guest, Evening.AddHours(2));
        var otherOverlap = await ProposedAsync(other, Evening);
        var otherNextDay = await ProposedAsync(other, Evening.AddDays(1));

        await RequestAsync(otherOverlap, guest);
        await RequestAsync(otherOverlap, host);
        await RequestAsync(otherNextDay, guest);
        await RequestAsync(scrim, other);
        var request = RequestOf(await RequestAsync(scrim, guest));
        await ReviewAsync(request, true, host.Captain);

        var match = await GetAsync(scrim, guest.Captain);
        var card = await Consumer.SendAsync("LinkCards", "Get", new { path = $"/scrims/{scrim}" });
        Assert.Equal("Host contre Guest", card.GetProperty("localizedTitle").GetProperty("fr").GetString());
        Assert.Equal(Evening, card.GetProperty("date").GetProperty("at").GetDateTime());
        Assert.Equal(guest.Team, Id(match.GetProperty("summary").GetProperty("opponent")));
        Assert.True(match.GetProperty("canWithdraw").GetBoolean());
        await RefusedAsync("SCRIM_NOT_FOUND", GetAsync(hostOverlap, null));
        await RefusedAsync("SCRIM_NOT_FOUND", GetAsync(guestOverlap, null));
        await GetAsync(guestRightAfter, null);
        await GetAsync(guestNextDay, null);
        Assert.Empty((await GetAsync(otherOverlap, other.Captain)).GetProperty("requests").EnumerateArray());
        Assert.Single((await GetAsync(otherNextDay, other.Captain)).GetProperty("requests").EnumerateArray());

        // Neither side books itself again at that time.
        await RefusedAsync("SCRIM_TEAM_BUSY", RequestAsync(otherOverlap, guest));
        await RefusedAsync("SCRIM_TEAM_BUSY", ProposeAsync(host, Evening.AddMinutes(90)));
        await RefusedAsync("SCRIM_TAKEN", RequestAsync(scrim, other));
        var busy = Assert.Single((await GetAsync(otherOverlap, guest.Captain)).GetProperty("viewerTeams").EnumerateArray());
        Assert.True(busy.GetProperty("busy").GetBoolean());

        // The opponent gives up: the scrim looks for another team. Then the host gives up too.
        await RefusedAsync("TEAM_MEMBER_REQUIRED", Consumer.SendAsync("Scrims", "Withdraw", new { publicId = scrim }, host.Captain));
        await Consumer.SendAsync("Scrims", "Withdraw", new { publicId = scrim }, guest.Captain);
        Assert.Contains(scrim, Ids(await Consumer.SendAsync("Scrims", "Search")));
        await RequestAsync(scrim, other);
        await RefusedAsync("TEAM_MEMBER_REQUIRED", Consumer.SendAsync("Scrims", "Cancel", new { publicId = scrim }, guest.Captain));
        await Consumer.SendAsync("Scrims", "Cancel", new { publicId = scrim }, host.Captain);
        await RefusedAsync("SCRIM_NOT_FOUND", GetAsync(scrim, null));
    }

    [IntegrationFact]
    public async Task The_profile_page_lists_the_scrims_and_answers_the_requests()
    {
        var host = await CreateTeamAsync("Ironwolves");
        var guest = await CreateTeamAsync("Solstice");
        var (coach, _) = await LoadPlayerAsync();
        await JoinAsync(host.Team, "coach", coach, host.Captain);
        var scrim = await ProposedAsync(host, Evening);
        await RequestAsync(scrim, guest);

        var asked = await AgendaAsync(guest.Captain);
        Assert.Equal(("Ironwolves contre Solstice", "Demande envoyée", false), OutingOf(asked));
        Assert.Empty(asked.GetProperty("requests").EnumerateArray());
        Assert.Equal(("Ironwolves cherche un adversaire", "Pas encore d'adversaire", false), OutingOf(await AgendaAsync(host.Captain)));

        // Whoever cannot answer is not asked to.
        Assert.Empty((await AgendaAsync(coach)).GetProperty("requests").EnumerateArray());
        var request = Assert.Single((await AgendaAsync(host.Captain)).GetProperty("requests").EnumerateArray());
        Assert.Equal("Solstice veut jouer contre Ironwolves", request.GetProperty("title").GetProperty("fr").GetString());
        Assert.Equal($"/teams/{guest.Team}", request.GetProperty("path").GetString());
        Assert.Equal(Evening, request.GetProperty("begin").GetDateTime());
        await RefusedAsync("TEAM_RANK_REQUIRED", AnswerAsync(Id(request), coach));

        await AnswerAsync(Id(request), host.Captain);
        var confirmed = await AgendaAsync(host.Captain);
        Assert.Equal(("Ironwolves contre Solstice", "Match confirmé", true), OutingOf(confirmed));
        Assert.Empty(confirmed.GetProperty("requests").EnumerateArray());
        Assert.True(OutingOf(await AgendaAsync(coach)).Confirmed);
        await RefusedAsync("SCRIM_REQUEST_NOT_FOUND", AnswerAsync(Id(request), host.Captain));

        // Nothing planned, or no sheet at all: an empty agenda, not an error.
        Assert.Empty((await AgendaAsync(Guid.NewGuid())).GetProperty("outings").EnumerateArray());
    }

    [IntegrationFact]
    public async Task Two_hosts_never_book_the_same_team_at_once()
    {
        var guest = await CreateTeamAsync("Wanted");
        var bookings = new List<Func<Task<bool>>>();
        for (var i = 0; i < 4; i++)
        {
            var host = await CreateTeamAsync($"Host {i}");
            var request = RequestOf(await RequestAsync(await ProposedAsync(host, Evening.AddMinutes(10 * i)), guest));
            bookings.Add(async () =>
            {
                try
                {
                    await ReviewAsync(request, true, host.Captain);
                    return true;
                }
                catch (RpcException ex) when (ex.Code is "SCRIM_REQUEST_NOT_FOUND" or "SCRIM_TEAM_BUSY")
                {
                    return false;
                }
            });
        }

        var accepted = await Task.WhenAll(bookings.Select(b => Task.Run(b)));

        Assert.Single(accepted, a => a);
        Assert.Single(Ids(await Consumer.SendAsync("Scrims", "ListMine", caller: guest.Captain)));
    }

    [IntegrationFact]
    public async Task A_disbanded_team_leaves_no_match_behind()
    {
        var gone = await CreateTeamAsync("Gone soon");
        var other = await CreateTeamAsync("Still there");
        var hosted = await ProposedAsync(gone, Evening);
        await ReviewAsync(RequestOf(await RequestAsync(hosted, other)), true, gone.Captain);
        var visited = await ProposedAsync(other, Evening.AddDays(1));
        await ReviewAsync(RequestOf(await RequestAsync(visited, gone)), true, other.Captain);
        var asked = await ProposedAsync(other, Evening.AddDays(2));
        await RequestAsync(asked, gone);

        var sheet = await Consumer.SendAsync("Teams", "Get", publicId: gone.Team);
        await Consumer.SendAsync(
            "Teams",
            "Disband",
            new { teamPublicId = gone.Team, confirmation = $"Gone soon#{sheet.GetProperty("discriminator").GetString()}" },
            gone.Captain);

        await RefusedAsync("SCRIM_NOT_FOUND", GetAsync(hosted, null));
        Assert.False((await GetAsync(visited, null)).GetProperty("summary").TryGetProperty("opponent", out _));
        Assert.Empty((await GetAsync(asked, other.Captain)).GetProperty("requests").EnumerateArray());
    }

    [IntegrationFact]
    public async Task A_slot_is_checked()
    {
        var host = await CreateTeamAsync("Checked");

        await RefusedAsync("SCRIM_DATES", ProposeAsync(host, DateTime.UtcNow.AddHours(-1)));
        await RefusedAsync("SCRIM_DATES", ProposeAsync(host, Evening, hours: 13));
        await RefusedAsync("SCRIM_DATES", ProposeAsync(host, Evening, hours: 0));
        await RefusedAsync("SCRIM_FORMAT", ProposeAsync(host, Evening, format: "bo2"));
        for (var day = 0; day < 10; day++)
            await ProposeAsync(host, Evening.AddDays(day));
        await RefusedAsync("SCRIM_LIMIT", ProposeAsync(host, Evening.AddDays(11)));
    }

    private async Task<(Guid Captain, Guid Team)> CreateTeamAsync(string name)
    {
        var (captain, _) = await LoadPlayerAsync();
        return (captain, Id(await Consumer.SendAsync("Teams", "Create", new { entitled = name }, captain)));
    }

    private Task<JsonElement> ProposeAsync((Guid Captain, Guid Team) host, DateTime begin, int hours = 2, string format = "bo3") =>
        Consumer.SendAsync("Scrims", "Create", new { teamPublicId = host.Team, begin, end = begin.AddHours(hours), format }, host.Captain);

    private async Task<Guid> ProposedAsync((Guid Captain, Guid Team) host, DateTime begin) =>
        Id((await ProposeAsync(host, begin)).GetProperty("summary"));

    private Task<JsonElement> RequestAsync(Guid scrim, (Guid Caller, Guid Team) guest) =>
        Consumer.SendAsync("ScrimRequests", "Create", new { scrimPublicId = scrim, teamPublicId = guest.Team }, guest.Caller);

    private Task<JsonElement> ReviewAsync(Guid request, bool accept, Guid caller) =>
        Consumer.SendAsync("ScrimRequests", "Review", new { publicId = request, accept }, caller);

    private Task<JsonElement> AgendaAsync(Guid caller) => Consumer.SendAsync("Agenda", "ListMine", caller: caller);

    private Task<JsonElement> AnswerAsync(Guid request, Guid caller) =>
        Consumer.SendAsync("Agenda", "Answer", new { publicId = request, accept = true }, caller);

    private static (string? Title, string? Status, bool Confirmed) OutingOf(JsonElement agenda)
    {
        var outing = Assert.Single(agenda.GetProperty("outings").EnumerateArray());
        return (
            outing.GetProperty("title").GetProperty("fr").GetString(),
            outing.GetProperty("status").GetProperty("fr").GetString(),
            outing.GetProperty("confirmed").GetBoolean());
    }

    private Task<JsonElement> GetAsync(Guid scrim, Guid? caller) => Consumer.SendAsync("Scrims", "Get", caller: caller, publicId: scrim);

    private static Guid RequestOf(JsonElement scrim) =>
        Assert.Single(scrim.GetProperty("viewerTeams").EnumerateArray()).GetProperty("requestPublicId").GetGuid();

    private static async Task RefusedAsync(string code, Task<JsonElement> call) =>
        Assert.Equal(code, (await Assert.ThrowsAsync<RpcException>(() => call)).Code);
}
