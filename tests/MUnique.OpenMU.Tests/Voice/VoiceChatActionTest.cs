// <copyright file="VoiceChatActionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Voice;

using Moq;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Voice;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Voice;

/// <summary>
/// Tests for the <see cref="VoiceChatAction"/> and the <see cref="VoiceChannelManager"/>.
/// </summary>
[TestFixture]
public class VoiceChatActionTest
{
    private static readonly ReadOnlyMemory<byte> Audio = new byte[] { 3, 1, 2, 3 };

    /// <summary>
    /// Tests that nobody can join a channel while the voice chat is deactivated.
    /// </summary>
    [Test]
    public async Task JoiningWithoutVoiceChatIsNotAvailableAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);

        var result = await new VoiceChatAction().JoinAsync(player, "Lobby").ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(VoiceChannelJoinResult.NotAvailable));
        GetView(player).Verify(v => v.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.NotAvailable, "Lobby"), Times.Once);
    }

    /// <summary>
    /// Tests that names which differ in case lead into the same channel, which keeps the name of its creator,
    /// and that every member gets the member list.
    /// </summary>
    [Test]
    public async Task PlayersJoinTheSameChannelRegardlessOfCaseAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();

        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        var result = await action.JoinAsync(second, "lobby").ConfigureAwait(false);

        var channel = GetChannels(first).GetChannelOf(second);
        Assert.That(result, Is.EqualTo(VoiceChannelJoinResult.Joined));
        Assert.That(channel, Is.SameAs(GetChannels(first).GetChannelOf(first)));
        Assert.That(channel!.Members, Is.EqualTo(new[] { first, second }));
        GetView(second).Verify(v => v.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Joined, "Lobby"), Times.Once);
        GetView(first).Verify(v => v.ShowVoiceChannelMembersAsync(It.Is<IReadOnlyList<Player>>(m => m.Count == 2)), Times.Once);
        GetView(second).Verify(v => v.ShowVoiceChannelMembersAsync(It.Is<IReadOnlyList<Player>>(m => m.Count == 2)), Times.Once);
    }

    /// <summary>
    /// Tests that names which are too short, too long or contain other characters are refused.
    /// </summary>
    /// <param name="name">The name.</param>
    [TestCase("ab")]
    [TestCase("bad!name")]
    [TestCase("123456789012345678901")]
    [TestCase("   ")]
    public async Task InvalidNamesAreRefusedAsync(string name)
    {
        var (player, _, _) = await CreatePlayersAsync().ConfigureAwait(false);

        var result = await new VoiceChatAction().JoinAsync(player, name).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(VoiceChannelJoinResult.InvalidName));
        Assert.That(GetChannels(player).GetChannelOf(player), Is.Null);
    }

    /// <summary>
    /// Tests that a full channel can't be joined.
    /// </summary>
    [Test]
    public async Task FullChannelIsRefusedAsync()
    {
        var (first, second, _) = await CreatePlayersAsync(new VoiceChatConfiguration { MaximumMembersPerChannel = 1 }).ConfigureAwait(false);
        var action = new VoiceChatAction();

        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        var result = await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(VoiceChannelJoinResult.ChannelFull));
        Assert.That(GetChannels(first).GetChannel("Lobby")!.Members, Is.EqualTo(new[] { first }));
    }

    /// <summary>
    /// Tests that joining another channel leaves the previous one, whose members get their new list.
    /// </summary>
    [Test]
    public async Task JoiningAnotherChannelLeavesThePreviousOneAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        await action.JoinAsync(first, "Hunting").ConfigureAwait(false);

        Assert.That(GetChannels(first).GetChannel("Lobby")!.Members, Is.EqualTo(new[] { second }));
        Assert.That(GetChannels(first).GetChannel("Hunting")!.Members, Is.EqualTo(new[] { first }));
        GetView(second).Verify(v => v.ShowVoiceChannelMembersAsync(It.Is<IReadOnlyList<Player>>(m => m.Count == 1 && m[0] == second)), Times.Once);
    }

    /// <summary>
    /// Tests that the last member who leaves removes the channel, and gets the result.
    /// </summary>
    [Test]
    public async Task LeavingTheLastMemberRemovesTheChannelAsync()
    {
        var (player, _, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(player, "Lobby").ConfigureAwait(false);

        await action.LeaveAsync(player).ConfigureAwait(false);

        Assert.That(GetChannels(player).GetChannel("Lobby"), Is.Null);
        Assert.That(GetChannels(player).GetChannelOf(player), Is.Null);
        GetView(player).Verify(v => v.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Left, "Lobby"), Times.Once);
    }

    /// <summary>
    /// Tests that a player who leaves the world, e.g. by disconnecting, leaves his channel.
    /// </summary>
    [Test]
    public async Task LeavingTheWorldLeavesTheChannelAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        await first.SetSelectedCharacterAsync(null).ConfigureAwait(false);

        Assert.That(GetChannels(second).GetChannel("Lobby")!.Members, Is.EqualTo(new[] { second }));
        Assert.That(GetChannels(second).GetChannelOf(first), Is.Null);
    }

    /// <summary>
    /// Tests that the channel is removed when its last member disconnects.
    /// </summary>
    [Test]
    public async Task DisconnectingTheLastMemberRemovesTheChannelAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        await first.DisconnectAsync().ConfigureAwait(false);
        await second.DisconnectAsync().ConfigureAwait(false);

        Assert.That(GetChannels(first).GetChannel("Lobby"), Is.Null);
        Assert.That(GetChannels(first).Channels, Is.Empty);
        Assert.That(GetChannels(first).GetChannelOf(first), Is.Null);
        Assert.That(GetChannels(first).GetChannelOf(second), Is.Null);
    }

    /// <summary>
    /// Tests that the channels are listed by name, and only while they have members.
    /// </summary>
    [Test]
    public async Task ChannelsAreListedWhileTheyHaveMembersAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Hunting").ConfigureAwait(false);

        Assert.That(GetChannels(first).Channels.Select(c => c.Name), Is.EqualTo(new[] { "Hunting", "Lobby" }));

        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        Assert.That(GetChannels(first).Channels.Select(c => c.Name), Is.EqualTo(new[] { "Lobby" }));
    }

    /// <summary>
    /// Tests that closing a channel removes it with all its members, who are told that they left it.
    /// </summary>
    [Test]
    public async Task ClosingAChannelRemovesAllMembersAsync()
    {
        var (first, second, third) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(third, "Hunting").ConfigureAwait(false);

        var closed = await GetChannels(first).CloseAsync("lobby").ConfigureAwait(false);

        Assert.That(closed, Is.True);
        Assert.That(GetChannels(first).GetChannel("Lobby"), Is.Null);
        Assert.That(GetChannels(first).GetChannelOf(first), Is.Null);
        Assert.That(GetChannels(first).GetChannelOf(second), Is.Null);
        Assert.That(GetChannels(first).GetChannel("Hunting")!.Members, Is.EqualTo(new[] { third }));
        GetView(first).Verify(v => v.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Left, "Lobby"), Times.Once);
        GetView(second).Verify(v => v.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Left, "Lobby"), Times.Once);
        Assert.That(await GetChannels(first).CloseAsync("Lobby").ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// Tests that a player who was in a closed channel can join again, and that a closed channel doesn't
    /// remove him from his next one when he leaves the world.
    /// </summary>
    [Test]
    public async Task MembersOfAClosedChannelCanJoinAgainAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await GetChannels(first).CloseAsync("Lobby").ConfigureAwait(false);

        var result = await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);
        await first.SetSelectedCharacterAsync(null).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(VoiceChannelJoinResult.Joined));
        Assert.That(GetChannels(second).GetChannel("Lobby")!.Members, Is.EqualTo(new[] { second }));
    }

    /// <summary>
    /// Tests that closing all channels removes every channel and member.
    /// </summary>
    [Test]
    public async Task ClosingAllChannelsRemovesEverythingAsync()
    {
        var (first, second, third) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(third, "Hunting").ConfigureAwait(false);

        var closed = await GetChannels(first).CloseAllAsync().ConfigureAwait(false);

        Assert.That(closed, Is.EqualTo(2));
        Assert.That(GetChannels(first).Channels, Is.Empty);
        foreach (var player in new[] { first, second, third })
        {
            Assert.That(GetChannels(first).GetChannelOf(player), Is.Null);
        }

        GetView(third).Verify(v => v.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Left, "Hunting"), Times.Once);
    }

    /// <summary>
    /// Tests that removing a member takes only him out of the channel, tells him so, and gives the others
    /// their new member list.
    /// </summary>
    [Test]
    public async Task RemovingAMemberTakesOnlyHimOutAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        var removed = await GetChannels(first).RemoveMemberAsync("Lobby", first.SelectedCharacter!.Name).ConfigureAwait(false);

        Assert.That(removed, Is.True);
        Assert.That(GetChannels(first).GetChannel("Lobby")!.Members, Is.EqualTo(new[] { second }));
        Assert.That(GetChannels(first).GetChannelOf(first), Is.Null);
        GetView(first).Verify(v => v.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Left, "Lobby"), Times.Once);
        GetView(second).Verify(v => v.ShowVoiceChannelMembersAsync(It.Is<IReadOnlyList<Player>>(m => m.Count == 1 && m[0] == second)), Times.Once);
        Assert.That(await GetChannels(first).RemoveMemberAsync("Lobby", first.SelectedCharacter.Name).ConfigureAwait(false), Is.False);
        Assert.That(await GetChannels(first).RemoveMemberAsync("Nowhere", second.SelectedCharacter!.Name).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// Tests that removing the last member removes the channel.
    /// </summary>
    [Test]
    public async Task RemovingTheLastMemberRemovesTheChannelAsync()
    {
        var (first, _, _) = await CreatePlayersAsync().ConfigureAwait(false);
        await new VoiceChatAction().JoinAsync(first, "Lobby").ConfigureAwait(false);

        await GetChannels(first).RemoveMemberAsync("Lobby", first.SelectedCharacter!.Name).ConfigureAwait(false);

        Assert.That(GetChannels(first).Channels, Is.Empty);
    }

    /// <summary>
    /// Tests that the audio of a speaker reaches the other members, but not the speaker himself.
    /// </summary>
    [Test]
    public async Task AudioReachesTheOtherMembersAsync()
    {
        var (first, second, third) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(third, "Lobby").ConfigureAwait(false);

        var relayed = await action.SpeakAsync(first, 7, Audio).ConfigureAwait(false);

        Assert.That(relayed, Is.True);
        GetView(first).Verify(v => v.PlayVoiceDataAsync(It.IsAny<ushort>(), It.IsAny<ushort>(), It.IsAny<ReadOnlyMemory<byte>>()), Times.Never);
        GetView(second).Verify(v => v.PlayVoiceDataAsync(first.Id, 7, It.Is<ReadOnlyMemory<byte>>(d => d.Length == Audio.Length)), Times.Once);
        GetView(third).Verify(v => v.PlayVoiceDataAsync(first.Id, 7, It.Is<ReadOnlyMemory<byte>>(d => d.Length == Audio.Length)), Times.Once);
    }

    /// <summary>
    /// Tests that the audio of a player who is in no channel goes nowhere.
    /// </summary>
    [Test]
    public async Task AudioOutsideOfAChannelIsDroppedAsync()
    {
        var (first, second, _) = await CreatePlayersAsync().ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        var relayed = await action.SpeakAsync(first, 1, Audio).ConfigureAwait(false);

        Assert.That(relayed, Is.False);
        GetView(second).Verify(v => v.PlayVoiceDataAsync(It.IsAny<ushort>(), It.IsAny<ushort>(), It.IsAny<ReadOnlyMemory<byte>>()), Times.Never);
    }

    /// <summary>
    /// Tests that empty and oversized messages are dropped.
    /// </summary>
    /// <param name="size">The size of the message.</param>
    [TestCase(0)]
    [TestCase(11)]
    public async Task EmptyAndOversizedAudioIsDroppedAsync(int size)
    {
        var (first, second, _) = await CreatePlayersAsync(new VoiceChatConfiguration { MaximumMessageSize = 10 }).ConfigureAwait(false);
        var action = new VoiceChatAction();
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        var relayed = await action.SpeakAsync(first, 1, new byte[size]).ConfigureAwait(false);

        Assert.That(relayed, Is.False);
    }

    /// <summary>
    /// Tests that a speaker can't send more than the allowed bytes per second, and can again once the time passed.
    /// </summary>
    [Test]
    public async Task AudioAboveTheRateIsDroppedAsync()
    {
        var (first, second, _) = await CreatePlayersAsync(new VoiceChatConfiguration { MaximumBytesPerSecond = 100 }).ConfigureAwait(false);
        var time = new ManualTimeProvider();
        var action = new VoiceChatAction(time);
        await action.JoinAsync(first, "Lobby").ConfigureAwait(false);
        await action.JoinAsync(second, "Lobby").ConfigureAwait(false);

        var withinRate = await action.SpeakAsync(first, 1, new byte[60]).ConfigureAwait(false);
        var aboveRate = await action.SpeakAsync(first, 2, new byte[60]).ConfigureAwait(false);
        time.Advance(TimeSpan.FromSeconds(1));
        var afterASecond = await action.SpeakAsync(first, 3, new byte[60]).ConfigureAwait(false);

        Assert.That(new[] { withinRate, aboveRate, afterASecond }, Is.EqualTo(new[] { true, false, true }));
    }

    private static async ValueTask<(Player First, Player Second, Player Third)> CreatePlayersAsync(VoiceChatConfiguration? configuration = null)
    {
        var first = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var context = first.GameContext;
        context.FeaturePlugIns.AddPlugIn(new VoiceChatFeaturePlugIn { Configuration = configuration ?? new VoiceChatConfiguration() }, true);
        var second = await PlayerTestHelper.CreatePlayerAsync(context).ConfigureAwait(false);
        var third = await PlayerTestHelper.CreatePlayerAsync(context).ConfigureAwait(false);
        first.Id = 1;
        second.Id = 2;
        third.Id = 3;
        first.SelectedCharacter!.Name = "First";
        second.SelectedCharacter!.Name = "Second";
        third.SelectedCharacter!.Name = "Third";
        return (first, second, third);
    }

    private static VoiceChannelManager GetChannels(Player player)
    {
        return VoiceChatFeaturePlugIn.Get(player.GameContext)!.Channels;
    }

    private static Mock<IVoiceChatViewPlugIn> GetView(Player player)
    {
        return Mock.Get(player.ViewPlugIns.GetPlugIn<IVoiceChatViewPlugIn>()!);
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => this._timestamp;

        public void Advance(TimeSpan duration) => this._timestamp += duration.Ticks;
    }
}
