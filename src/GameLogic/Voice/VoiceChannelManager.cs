// <copyright file="VoiceChannelManager.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Voice;

using System.Collections.Concurrent;
using MUnique.OpenMU.GameLogic.Views;
using Nito.AsyncEx;

/// <summary>
/// The voice channels of a game server. A player is in at most one channel; a channel exists while it has
/// members. The members of a channel are told whenever its member list changes.
/// </summary>
/// <remarks>
/// The channels live in memory only, they are never stored in the database. A channel is removed as soon as
/// its last member leaves it, leaves the world or disconnects, or when it's closed by an administrator.
/// </remarks>
public sealed class VoiceChannelManager
{
    private readonly ConcurrentDictionary<string, VoiceChannel> _channels = new(StringComparer.OrdinalIgnoreCase);

    private readonly ConcurrentDictionary<Player, VoiceChannel> _channelOfPlayer = new();

    /// <summary>
    /// Serializes the changes of the memberships, so that a channel which becomes empty can't be removed
    /// while somebody joins it. The changes are rare, relaying the audio doesn't take it.
    /// It's never held while the views are invoked.
    /// </summary>
    private readonly AsyncLock _lock = new();

    /// <summary>
    /// Gets the channels which have members, ordered by their name.
    /// </summary>
    public IReadOnlyList<VoiceChannel> Channels => this._channels.Values.OrderBy(channel => channel.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>
    /// Gets the channel the player is in.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The channel; <c>null</c>, if the player is in none.</returns>
    public VoiceChannel? GetChannelOf(Player player)
    {
        return this._channelOfPlayer.TryGetValue(player, out var channel) ? channel : null;
    }

    /// <summary>
    /// Gets the channel with the name.
    /// </summary>
    /// <param name="name">The name; the case doesn't matter.</param>
    /// <returns>The channel; <c>null</c>, if no channel with the name has members.</returns>
    public VoiceChannel? GetChannel(string name)
    {
        return this._channels.TryGetValue(name, out var channel) ? channel : null;
    }

    /// <summary>
    /// Adds the player to the channel with the name, creating it if needed, and removes him from the channel
    /// he was in before. When he joined, he gets the result, and the members of both channels get their new
    /// member lists.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="channelName">The valid name of the channel.</param>
    /// <param name="maximumMembers">The maximum number of members of a channel, at least 1.</param>
    /// <returns><see cref="VoiceChannelJoinResult.Joined"/> or <see cref="VoiceChannelJoinResult.ChannelFull"/>.</returns>
    public async ValueTask<VoiceChannelJoinResult> JoinAsync(Player player, string channelName, int maximumMembers)
    {
        VoiceChannel channel;
        VoiceChannel? previousChannel;
        using (await this._lock.LockAsync().ConfigureAwait(false))
        {
            this._channelOfPlayer.TryGetValue(player, out previousChannel);
            if (this._channels.TryGetValue(channelName, out var existingChannel))
            {
                channel = existingChannel;
                if (channel != previousChannel && channel.Members.Count >= maximumMembers)
                {
                    return VoiceChannelJoinResult.ChannelFull;
                }
            }
            else
            {
                // Only added here, under the lock and with its first member, so that no empty channel stays behind.
                channel = new VoiceChannel(channelName);
                this._channels[channelName] = channel;
            }

            if (channel != previousChannel)
            {
                if (previousChannel is null)
                {
                    player.PlayerLeftWorld += this.OnPlayerGoneAsync;
                    player.PlayerDisconnected += this.OnPlayerGoneAsync;
                }
                else
                {
                    this.RemoveMember(previousChannel, player);
                }

                channel.Add(player);
                this._channelOfPlayer[player] = channel;
            }
        }

        await player.InvokeViewPlugInAsync<IVoiceChatViewPlugIn>(p => p.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Joined, channel.Name)).ConfigureAwait(false);
        await ShowMembersAsync(channel).ConfigureAwait(false);
        if (previousChannel is not null && previousChannel != channel)
        {
            await ShowMembersAsync(previousChannel).ConfigureAwait(false);
        }

        return VoiceChannelJoinResult.Joined;
    }

    /// <summary>
    /// Removes the player from the channel he's in. The remaining members get their new member list.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The channel which the player left; <c>null</c>, if he was in none.</returns>
    public async ValueTask<VoiceChannel?> LeaveAsync(Player player)
    {
        VoiceChannel? channel;
        using (await this._lock.LockAsync().ConfigureAwait(false))
        {
            channel = this.RemovePlayer(player);
        }

        if (channel is not null)
        {
            await ShowMembersAsync(channel).ConfigureAwait(false);
        }

        return channel;
    }

    /// <summary>
    /// Removes a member from a channel on behalf of an administrator. He's told that he left the channel,
    /// and the remaining members get their new member list.
    /// </summary>
    /// <param name="channelName">The name of the channel; the case doesn't matter.</param>
    /// <param name="characterName">The name of the member's character.</param>
    /// <returns><c>true</c>, if the character was a member of the channel.</returns>
    public async ValueTask<bool> RemoveMemberAsync(string channelName, string characterName)
    {
        Player? player;
        VoiceChannel? channel;
        using (await this._lock.LockAsync().ConfigureAwait(false))
        {
            player = this.GetChannel(channelName)?.Members
                .FirstOrDefault(member => string.Equals(member.SelectedCharacter?.Name, characterName, StringComparison.Ordinal));
            channel = player is null ? null : this.RemovePlayer(player);
        }

        if (player is null || channel is null)
        {
            return false;
        }

        await ShowLeftAsync(player, channel).ConfigureAwait(false);
        await ShowMembersAsync(channel).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Closes a channel on behalf of an administrator: all its members are removed and told that they left it.
    /// </summary>
    /// <param name="channelName">The name of the channel; the case doesn't matter.</param>
    /// <returns><c>true</c>, if the channel existed.</returns>
    public async ValueTask<bool> CloseAsync(string channelName)
    {
        IReadOnlyList<Player> members;
        VoiceChannel? channel;
        using (await this._lock.LockAsync().ConfigureAwait(false))
        {
            channel = this.GetChannel(channelName);
            members = channel is null ? [] : this.RemoveAllMembers(channel);
        }

        if (channel is null)
        {
            return false;
        }

        foreach (var member in members)
        {
            await ShowLeftAsync(member, channel).ConfigureAwait(false);
        }

        return true;
    }

    /// <summary>
    /// Closes all channels on behalf of an administrator.
    /// </summary>
    /// <returns>The number of closed channels.</returns>
    public async ValueTask<int> CloseAllAsync()
    {
        var closed = new List<(VoiceChannel Channel, IReadOnlyList<Player> Members)>();
        using (await this._lock.LockAsync().ConfigureAwait(false))
        {
            foreach (var channel in this._channels.Values.ToArray())
            {
                closed.Add((channel, this.RemoveAllMembers(channel)));
            }
        }

        foreach (var (channel, members) in closed)
        {
            foreach (var member in members)
            {
                await ShowLeftAsync(member, channel).ConfigureAwait(false);
            }
        }

        return closed.Count;
    }

    private static async ValueTask ShowMembersAsync(VoiceChannel channel)
    {
        var members = channel.Members;
        foreach (var member in members)
        {
            await member.InvokeViewPlugInAsync<IVoiceChatViewPlugIn>(p => p.ShowVoiceChannelMembersAsync(members)).ConfigureAwait(false);
        }
    }

    private static async ValueTask ShowLeftAsync(Player player, VoiceChannel channel)
    {
        await player.InvokeViewPlugInAsync<IVoiceChatViewPlugIn>(p => p.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Left, channel.Name)).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes the player from his channel. Must be called under the lock.
    /// </summary>
    private VoiceChannel? RemovePlayer(Player player)
    {
        if (!this._channelOfPlayer.TryRemove(player, out var channel))
        {
            return null;
        }

        player.PlayerLeftWorld -= this.OnPlayerGoneAsync;
        player.PlayerDisconnected -= this.OnPlayerGoneAsync;
        this.RemoveMember(channel, player);
        return channel;
    }

    /// <summary>
    /// Removes all members of the channel, and with that the channel. Must be called under the lock.
    /// </summary>
    private IReadOnlyList<Player> RemoveAllMembers(VoiceChannel channel)
    {
        var members = channel.Members;
        foreach (var member in members)
        {
            this.RemovePlayer(member);
        }

        // Also when it had no members anymore, so that it's gone in any case.
        this._channels.TryRemove(new KeyValuePair<string, VoiceChannel>(channel.Name, channel));
        return members;
    }

    private void RemoveMember(VoiceChannel channel, Player player)
    {
        channel.Remove(player);
        if (channel.Members.Count == 0)
        {
            // Only this instance: a new channel with the same name can't exist yet, but this keeps it obvious.
            this._channels.TryRemove(new KeyValuePair<string, VoiceChannel>(channel.Name, channel));
        }
    }

    /// <summary>
    /// Removes the player from his channel when he leaves the world or disconnects. Disconnecting without
    /// leaving the world first can happen when the teardown of the player fails half way, or when his character
    /// is handed over to offline leveling; the channel would keep him as a member otherwise.
    /// </summary>
    private async ValueTask OnPlayerGoneAsync(Player player)
    {
        await this.LeaveAsync(player).ConfigureAwait(false);
    }
}
