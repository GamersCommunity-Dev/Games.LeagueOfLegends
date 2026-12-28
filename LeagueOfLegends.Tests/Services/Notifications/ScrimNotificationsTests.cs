using GamersCommunity.Core.Notifications;
using GamersCommunity.Core.Tests;
using LeagueOfLegends.Consumer.Integration;
using LeagueOfLegends.Consumer.Services;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LeagueOfLegends.Tests.Services.Notifications;

public sealed class ScrimNotificationsTests : IGameNotifier, IDisposable
{
    private readonly LeagueOfLegendsDbContext _context = new(
        new DbContextOptionsBuilder<LeagueOfLegendsDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly Dictionary<string, Guid> _members = TeamRankCodes.All.ToDictionary(code => code, _ => Guid.NewGuid());
    private readonly List<GameNotification> _sent = [];

    public ScrimNotificationsTests()
    {
        foreach (var (code, i) in TeamRankCodes.All.Select((code, i) => (code, i + 1)))
        {
            _context.TeamRanks.Add(new TeamRank { Id = i, Code = code });
            _context.Players.Add(new Player { Id = i, PlatformUserPublicId = _members[code] });
            _context.TeamMembers.Add(new TeamMember { Id = i, IdTeam = 1, IdPlayer = i, IdTeamRank = i });
        }

        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    Task IGameNotifier.NotifyAsync(GameNotification notification, CancellationToken ct)
    {
        _sent.Add(notification);
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData(ScrimNoticeKind.Requested, ScrimNotifications.RequestReceived)]
    [InlineData(ScrimNoticeKind.Confirmed, ScrimNotifications.ScrimUpdated)]
    [InlineData(ScrimNoticeKind.Refused, ScrimNotifications.ScrimUpdated)]
    [InlineData(ScrimNoticeKind.PlayedByAnother, ScrimNotifications.ScrimUpdated)]
    [InlineData(ScrimNoticeKind.Cancelled, ScrimNotifications.ScrimUpdated)]
    [InlineData(ScrimNoticeKind.OpponentWithdrew, ScrimNotifications.ScrimUpdated)]
    public async Task Tells_the_captain_and_the_manager(ScrimNoticeKind notice, string kind)
    {
        await SendAsync(new ScrimNotice(notice, 1, "Redwood", Guid.NewGuid()));

        var sent = Assert.Single(_sent);
        Assert.Equal(kind, sent.Kind);
        Assert.Equal(
            new HashSet<Guid> { _members[TeamRankCodes.Captain], _members[TeamRankCodes.Manager] },
            sent.Recipients.ToHashSet());
        Assert.Empty(GameNotificationValidator.Validate(sent, GameManifestFile.Load()));
    }

    [Fact]
    public async Task Tells_the_whole_team_but_who_did_it()
    {
        await SendAsync(new ScrimNotice(ScrimNoticeKind.Confirmed, 1, "Redwood", Guid.NewGuid(), WholeTeam: true), actor: 1);

        Assert.Equal(_members.Values.Except([_members[TeamRankCodes.Captain]]).ToHashSet(), Assert.Single(_sent).Recipients.ToHashSet());
    }

    [Fact]
    public async Task A_team_without_anybody_to_tell_gets_nothing()
    {
        await SendAsync(new ScrimNotice(ScrimNoticeKind.Requested, 2, "Redwood", Guid.NewGuid()));

        Assert.Empty(_sent);
    }

    [Theory]
    [InlineData("gold", "gold", null, "platinum", "gold")]
    [InlineData("emerald", "iron", null, "challenger")]
    [InlineData(null, null, null)]
    public void Average_tier_ignores_unranked_players(string? expected, params string?[] tiers) =>
        Assert.Equal(expected, ScrimViews.AverageTier(tiers));

    private Task SendAsync(ScrimNotice notice, int? actor = null) =>
        new ScrimNotifications(_context, this).SendAsync([notice], actor, default);
}
