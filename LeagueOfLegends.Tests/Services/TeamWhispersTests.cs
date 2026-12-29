using GamersCommunity.Core.Games;
using GamersCommunity.Core.Platform;
using LeagueOfLegends.Consumer.Integration;
using LeagueOfLegends.Database.Context;
using LeagueOfLegends.Database.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using Xunit;

namespace LeagueOfLegends.Tests.Services;

public sealed class TeamWhispersTests : IPlatformConversationsClient, IDisposable
{
    private readonly LeagueOfLegendsDbContext _context = new(
        new DbContextOptionsBuilder<LeagueOfLegendsDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private string? _picture;

    [Theory]
    [InlineData(14, 2, "https://front.test/lol/lol-crests/14-2.webp")]
    [InlineData(null, null, null)]
    public async Task The_channel_picture_is_the_crest_of_the_team(int? emblem, int? color, string? expected)
    {
        _picture = "untouched";
        _context.Players.Add(new Player { Id = 1, PlatformUserPublicId = Guid.NewGuid() });
        await _context.SaveChangesAsync();
        var team = new Team
        {
            Id = 1,
            PublicId = Guid.NewGuid(),
            Entitled = "Night Shift",
            Discriminator = "0001",
            IdCaptain = 1,
            CrestEmblem = emblem,
            CrestColor = color,
        };
        var registration = Options.Create(new GameRegistrationSettings { FrontUrl = "https://front.test/lol/" });

        await new TeamWhispers(_context, this, registration, Log.Logger).OnUpdatedAsync(team, default);

        Assert.Equal(expected, _picture);
    }

    public void Dispose() => _context.Dispose();

    Task IPlatformConversationsClient.EnsureManagedChannelAsync(string managedKey, string title, string? pictureUrl, Guid ownerUserPublicId, CancellationToken ct)
    {
        _picture = pictureUrl;
        return Task.CompletedTask;
    }

    Task IPlatformConversationsClient.AddManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct) => Task.CompletedTask;

    Task IPlatformConversationsClient.RemoveManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct) => Task.CompletedTask;

    Task IPlatformConversationsClient.DeleteManagedChannelAsync(string managedKey, CancellationToken ct) => Task.CompletedTask;
}
