using System.Text.Json;
using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Tests;
using LeagueOfLegends.Database.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LeagueOfLegends.Tests.Integration;

/// <summary>
/// Walks through the screens as two players would, so every query and write runs on SQL Server.
/// </summary>
[Collection(ConsumerCollection.Name)]
public class TeamLifecycleTests(ConsumerFixture consumer) : ConsumerScenario(consumer)
{
    [IntegrationFact]
    public async Task Player_sheet_is_saved_and_found()
    {
        var (caller, player) = await LoadPlayerAsync();

        var sheet = await Consumer.SendAsync("Players", "Update", new
        {
            gameName = "Hide on bush",
            tagLine = "kr1",
            idRegion = 4,
            idPrimaryLane = MidLane,
            secondaryLaneIds = new[] { JungleLane },
            solo = new { tier = "challenger", lp = 1247 },
            champions = new[] { new { idChampion = 2, kind = "main" } },
            presentationIrl = "<p>Éowyn</p><script>x</script>",
        }, caller, player);
        Assert.Equal("KR1", sheet.GetProperty("tagLine").GetString());
        Assert.Equal("<p>Éowyn</p>", sheet.GetProperty("presentationIrl").GetString());

        var found = await Consumer.SendAsync("Players", "Search", new
        {
            query = "Hide#KR1",
            idRegion = 4,
            idLane = MidLane,
            minSoloTier = "diamond",
            lookingForTeam = true,
            beforeCreationDate = DateTime.UtcNow.AddMinutes(1),
            beforePublicId = Guid.NewGuid(),
            take = 5,
        });
        Assert.Equal([player], Ids(found.GetProperty("items")));

        var feed = await Consumer.SendAsync("HomeFeed", "Get");
        Assert.Contains(player, Ids(feed.GetProperty("latestPlayers")));
        Assert.NotEqual(0, (await Consumer.SendAsync("Players", "Options")).GetProperty("champions").GetArrayLength());
    }

    [IntegrationFact]
    public async Task Player_media_follow_their_lifecycle()
    {
        var (caller, player) = await LoadPlayerAsync();

        foreach (var resource in new[] { "PlayerPictures", "PlayerVideos", "PlayerStreams" })
        {
            var created = Id(await Consumer.SendAsync(resource, "Create", new { url = "https://example.test/a", caption = "é", share = false }, caller));
            Assert.Empty(Ids(await Consumer.SendAsync(resource, "List", new { playerPublicId = player })));
            await Consumer.SendAsync(resource, "Update", new { share = true }, caller, created);
            Assert.Equal([created], Ids(await Consumer.SendAsync(resource, "List", new { playerPublicId = player })));
            await Consumer.SendAsync(resource, "Delete", null, caller, created);
            Assert.Empty(Ids(await Consumer.SendAsync(resource, "List", new { playerPublicId = player }, caller)));
        }
    }

    /// <summary>
    /// The player leaves something in every table of the game, so that every foreign key is met on SQL Server.
    /// </summary>
    [IntegrationFact]
    public async Task Deleted_account_takes_everything_but_the_team()
    {
        var (captain, captainId) = await LoadPlayerAsync();
        var (coach, _) = await LoadPlayerAsync();
        var (player, playerId) = await LoadPlayerAsync();
        await Consumer.SendAsync("Players", "Update", new
        {
            gameName = "Gone",
            tagLine = "kr1",
            idRegion = 4,
            idPrimaryLane = MidLane,
            secondaryLaneIds = new[] { JungleLane },
            champions = new[] { new { idChampion = 2, kind = "main" } },
        }, captain, captainId);
        await Consumer.SendAsync("Players", "Update", new { gameName = "Next", tagLine = "kr1", idRegion = 4 }, player, playerId);
        var team = Id(await Consumer.SendAsync("Teams", "Create", new { entitled = "Orphans", tag = "orp" }, captain));
        var empty = Id(await Consumer.SendAsync("Teams", "Create", new { entitled = "Emptied", tag = "emp" }, captain));
        await JoinAsync(team, "coach", coach, captain);
        await JoinAsync(team, "player", player, captain);
        var kept = Id(await Consumer.SendAsync("GamePosts", "Create", new { teamPublicId = team, body = "<p>kept</p>" }, player));
        await Consumer.SendAsync("GamePosts", "Moderate", new { publicId = kept, approve = true }, captain);
        await Consumer.SendAsync("GamePosts", "Create", new { teamPublicId = team, body = "<p>gone</p>" }, captain);
        await Consumer.SendAsync("TeamLinks", "Create", new { teamPublicId = empty, url = "https://example.test/1", label = "One" }, captain);
        await Consumer.SendAsync("LfgAds", "Create", new { body = "Orphans need a jungler", teamPublicId = team }, captain);
        foreach (var resource in new[] { "PlayerPictures", "PlayerVideos", "PlayerStreams" })
            await Consumer.SendAsync(resource, "Create", new { url = "https://example.test/a", caption = "é", share = true }, captain);

        var export = (await AccountDataAsync(AccountDataBus.ExportAction, captain)).GetRawText();
        foreach (var expected in new[] { "Gone", "jungle", "Orphans", "gone", "need a jungler", "example.test" })
            Assert.Contains(expected, export, StringComparison.Ordinal);
        Assert.DoesNotContain("kept", export, StringComparison.Ordinal);
        var led = (await AccountDataAsync(AccountDataBus.LeadershipsAction, captain)).EnumerateArray()
            .ToDictionary(l => l.GetProperty("group").GetString()!, l => l.TryGetProperty("successor", out var next) ? next.GetString() : null);
        Assert.Equal("Next", led["Orphans"]);
        Assert.Null(led["Emptied"]);

        await Consumer.PublishUserDeletedAsync(captain, PlatformStub.UserOf(captain));

        for (var attempt = 0; attempt < 50 && (await AccountDataAsync(AccountDataBus.ExportAction, captain)).ValueKind != JsonValueKind.Null; attempt++)
            await Task.Delay(200);
        Assert.Equal(JsonValueKind.Null, (await AccountDataAsync(AccountDataBus.ExportAction, captain)).ValueKind);
        var sheet = await Consumer.SendAsync("Teams", "Get", null, player, team);
        Assert.Equal("captain", sheet.GetProperty("viewerRank").GetString());
        Assert.Equal(2, sheet.GetProperty("members").GetArrayLength());
        Assert.Equal([kept], Ids((await WallAsync(team)).GetProperty("items")));
        await Assert.ThrowsAsync<RpcException>(() => Consumer.SendAsync("Teams", "Get", publicId: empty));
        await Assert.ThrowsAsync<RpcException>(() => Consumer.SendAsync("Players", "Get", publicId: captainId));
    }

    [IntegrationFact]
    public async Task Team_lives_from_creation_to_disband()
    {
        var (captain, captainId) = await LoadPlayerAsync();
        var (recruit, recruitId) = await LoadPlayerAsync();
        var created = await Consumer.SendAsync("Teams", "Create", new { entitled = "Fellowship", tag = "fel", crest = new { emblem = 14, color = 2 } }, captain);
        var team = Id(created);
        Assert.Equal("captain", created.GetProperty("viewerRank").GetString());
        Assert.Equal((14, 2), Crest(created));
        Assert.Equal([team], Ids(await Consumer.SendAsync("Teams", "ListPostable", caller: captain)));
        await Consumer.SendAsync("Teams", "Update", new { sentence = "<p>We <strong>play</strong> to win</p>" }, captain, team);
        var card = await Consumer.SendAsync("LinkCards", "Get", new { path = $"/teams/{team}" });
        Assert.Equal("Fellowship", card.GetProperty("title").GetString());
        Assert.Equal("We play to win", card.GetProperty("line").GetProperty("en").GetString());
        Assert.EndsWith("/lol-crests/14-2.webp", card.GetProperty("imageUrl").GetString(), StringComparison.Ordinal);
        Assert.Equal(["FEL", "1 joueur"], card.GetProperty("facts").EnumerateArray().Select(f => f.EnumerateObject().Last().Value.GetString()));

        // Application, then roster.
        var application = Id(await Consumer.SendAsync(
            "TeamApplications", "Create", new { teamPublicId = team, message = "Hi", soughtRank = "player", idLane = JungleLane }, recruit));
        Assert.Equal([application], Ids(await Consumer.SendAsync("TeamApplications", "ListMine", caller: recruit)));
        Assert.Equal([application], Ids(await Consumer.SendAsync("TeamApplications", "List", new { teamPublicId = team }, captain)));
        await Consumer.SendAsync("TeamApplications", "Review", new { publicId = application, accept = true }, captain);
        await Consumer.SendAsync("Teams", "SetRoster", new { teamPublicId = team, playerPublicId = recruitId, idLane = MidLane, rosterKind = "main" }, captain);
        var sheet = await Consumer.SendAsync("Teams", "Get", publicId: team);
        var member = Assert.Single(sheet.GetProperty("members").EnumerateArray(), m => m.GetProperty("playerPublicId").GetGuid() == recruitId);
        Assert.Equal("main", member.GetProperty("rosterKind").GetString());
        Assert.Equal("mid", member.GetProperty("laneCode").GetString());
        var joined = await Consumer.SendAsync("Teams", "ListByPlayer", new { playerPublicId = recruitId });
        Assert.Equal([team], Ids(joined));
        Assert.Equal((14, 2), Crest(joined[0]));

        var found = await Consumer.SendAsync("Teams", "Search", new
        {
            query = "Fellow",
            minMembers = 2,
            idMissingLane = JungleLane,
            openRoster = true,
            beforeCreationDate = DateTime.UtcNow.AddMinutes(1),
            beforePublicId = Guid.NewGuid(),
        });
        Assert.Equal([team], Ids(found.GetProperty("items")));
        Assert.Equal((14, 2), Crest(found.GetProperty("items")[0]));

        // Wall: a player's post waits for the captain.
        var post = Id(await Consumer.SendAsync("GamePosts", "Create", new { teamPublicId = team, body = "<p>gg</p>" }, recruit));
        Assert.Empty(Ids((await WallAsync(team)).GetProperty("items")));
        Assert.Equal([post], Ids((await Consumer.SendAsync("GamePosts", "ListPending", new { teamPublicId = team }, captain)).GetProperty("items")));
        await Consumer.SendAsync("GamePosts", "Moderate", new { publicId = post, approve = true }, captain);
        Assert.Equal([post], Ids((await WallAsync(team)).GetProperty("items")));
        await Consumer.SendAsync("GamePosts", "Update", new { publicId = post, body = "<p>wp</p>" }, recruit);
        await Consumer.SendAsync("GamePosts", "Delete", new { publicId = post }, recruit);

        // A moderator has no sheet here, and still removes what a stranger cannot.
        var (stranger, _) = await LoadPlayerAsync();
        var insult = Id(await Consumer.SendAsync("GamePosts", "Create", new { teamPublicId = team, body = "<p>insult</p>" }, captain));
        var refused = await Assert.ThrowsAsync<RpcException>(() => Consumer.SendAsync("GamePosts", "Delete", new { publicId = insult }, stranger));
        Assert.Equal("FORBIDDEN", refused.Code);
        await Consumer.SendAsync("GamePosts", "Delete", new { publicId = insult, rule = "harassment", explanation = "Insults a player" }, PlatformStub.Moderator);
        Assert.Empty(Ids((await WallAsync(team)).GetProperty("items")));

        // Links.
        var first = Id(await Consumer.SendAsync("TeamLinks", "Create", new { teamPublicId = team, url = "https://example.test/1", label = "One" }, captain));
        var second = Id(await Consumer.SendAsync("TeamLinks", "Create", new { teamPublicId = team, url = "https://example.test/2", label = "Two" }, captain));
        await Consumer.SendAsync("TeamLinks", "Reorder", new { teamPublicId = team, publicIds = new[] { second, first } }, captain);
        await Consumer.SendAsync("TeamLinks", "Update", new { label = "Deux" }, captain, second);
        Assert.Equal([second, first], Ids(await Consumer.SendAsync("TeamLinks", "List", new { teamPublicId = team })));
        await Consumer.SendAsync("TeamLinks", "Delete", null, captain, first);

        // Recruitment ad, published to the realtime queue.
        var posted = await Consumer.SendAsync("LfgAds", "Create", new { body = "Need a jungler", teamPublicId = team, idLane = JungleLane }, captain);
        var ad = Id(posted);
        Assert.Equal((14, 2), Crest(posted, "teamCrest"));
        Assert.Contains(ad, Ids(await Consumer.SendAsync("LfgAds", "ListRecent", new { kind = "team" })));
        Assert.Contains(ad, Ids(await Consumer.SendAsync("LfgAds", "ListBefore", new { kind = "team", beforeCreationDate = DateTime.UtcNow.AddMinutes(1), beforePublicId = Guid.NewGuid() })));
        Assert.Equal([ad], Ids((await Consumer.SendAsync("LfgAds", "Search", new { kind = "team", query = "jungler", idLane = JungleLane })).GetProperty("items")));

        refused = await Assert.ThrowsAsync<RpcException>(() => Consumer.SendAsync("LfgAds", "Delete", new { publicId = ad }, stranger));
        Assert.Equal("FORBIDDEN", refused.Code);
        await Consumer.SendAsync("LfgAds", "Report", new { publicId = ad }, stranger);
        Assert.Contains("Reports.Create", await Consumer.PlatformCallsAsync());
        await Consumer.SendAsync("LfgAds", "Delete", new { publicId = ad, rule = "harassment", explanation = "Insults a player" }, PlatformStub.Moderator);
        var deleted = Assert.Single((await Consumer.SendAsync("LfgAds", "ListRecent", new { kind = "team" })).EnumerateArray(), a => Id(a) == ad);
        Assert.True(deleted.GetProperty("isDeleted").GetBoolean());
        Assert.Equal("", deleted.GetProperty("body").GetString());
        Assert.Empty(Ids((await Consumer.SendAsync("LfgAds", "Search", new { kind = "team", query = "jungler" })).GetProperty("items")));

        // Handover, departure, end.
        var updated = await Consumer.SendAsync("Teams", "Update", new { sentence = "Hello", tag = "FEL" }, captain, team);
        Assert.Equal((14, 2), Crest(updated));
        var refusedCrest = await Assert.ThrowsAsync<RpcException>(
            () => Consumer.SendAsync("Teams", "Update", new { crest = new { emblem = 49, color = 1 } }, captain, team));
        Assert.Equal("VALIDATION", refusedCrest.Code);
        updated = await Consumer.SendAsync("Teams", "Update", new { crest = (object?)null }, captain, team);
        Assert.False(updated.TryGetProperty("crest", out var removed) && removed.ValueKind != JsonValueKind.Null);
        await Consumer.SendAsync("Teams", "TransferCaptaincy", new { teamPublicId = team, playerPublicId = recruitId }, captain);
        await Consumer.SendAsync("Teams", "SetRank", new { teamPublicId = team, playerPublicId = captainId, rank = "coach" }, recruit);
        await Consumer.SendAsync("Teams", "Leave", new { teamPublicId = team, playerPublicId = captainId }, captain);
        await Consumer.SendAsync("Teams", "Disband", new { teamPublicId = team, confirmation = $"Fellowship#{created.GetProperty("discriminator").GetString()}" }, recruit);
        var gone = await Assert.ThrowsAsync<RpcException>(() => Consumer.SendAsync("Teams", "Get", publicId: team));
        Assert.Equal("TEAM_NOT_FOUND", gone.Code);
        Assert.Contains("Users.Sanctions", await Consumer.PlatformCallsAsync());
        Assert.Contains("Conversations.DELETE_GUILD", await Consumer.PlatformCallsAsync());
    }

    [IntegrationFact]
    public async Task A_player_cannot_take_the_account_of_another()
    {
        var (victim, attacker) = (Guid.NewGuid(), Guid.NewGuid());
        var claim = new { platformUserId = 1, platformUserPublicId = PlatformStub.UserOf(victim) };

        var stolen = await Consumer.SendAsync("Players", "Load", claim, attacker);
        Assert.Equal(PlatformStub.UserOf(attacker), PlatformUser(stolen));

        // A sheet linked to the wrong account before the check existed gives it back to its owner, sheet or not.
        await LinkAsync(attacker, PlatformStub.UserOf(victim));
        Assert.Equal(PlatformStub.UserOf(victim), PlatformUser(await Consumer.SendAsync("Players", "Load", claim, victim)));
        Assert.Equal(PlatformStub.UserOf(attacker), PlatformUser(await Consumer.SendAsync("Players", "Load", claim, attacker)));

        await LinkAsync(victim, null);
        await LinkAsync(attacker, PlatformStub.UserOf(victim));
        Assert.Equal(PlatformStub.UserOf(victim), PlatformUser(await Consumer.SendAsync("Players", "Load", claim, victim)));
    }

    private Task<JsonElement> AccountDataAsync(string action, Guid caller) =>
        Consumer.SendAsync(AccountDataBus.Resource, action, caller: caller, type: BusServiceTypeEnum.INFRA);

    private Task<JsonElement> WallAsync(Guid team) => Consumer.SendAsync("GamePosts", "ListTeamWall", new
    {
        teamPublicId = team,
        beforeCreationDate = DateTime.UtcNow.AddMinutes(1),
        beforePublicId = Guid.NewGuid(),
    });

    private async Task LinkAsync(Guid caller, Guid? platformUser)
    {
        await using var scope = Consumer.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LeagueOfLegendsDbContext>().Players
            .Where(p => p.IdKeycloak == caller)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.PlatformUserPublicId, platformUser));
    }

    private static (int Emblem, int Color) Crest(JsonElement team, string property = "crest")
    {
        var crest = team.GetProperty(property);
        return (crest.GetProperty("emblem").GetInt32(), crest.GetProperty("color").GetInt32());
    }

    private static Guid PlatformUser(JsonElement sheet) => sheet.GetProperty("platformUserPublicId").GetGuid();
}
