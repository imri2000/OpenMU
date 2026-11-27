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
            channel = this._channels.GetOrAdd(channelName, static name => new VoiceChannel(name));
            if (channel != previousChannel)
            {
                if (channel.Members.Count >= maximumMembers)
                {
                    return VoiceChannelJoinResult.ChannelFull;
                }

                if (previousChannel is null)
                {
                    player.PlayerLeftWorld += this.OnPlayerLeftWorldAsync;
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
            if (!this._channelOfPlayer.TryRemove(player, out channel))
            {
                return null;
            }

            player.PlayerLeftWorld -= this.OnPlayerLeftWorldAsync;
            this.RemoveMember(channel, player);
        }

        await ShowMembersAsync(channel).ConfigureAwait(false);
        return channel;
    }

    private static async ValueTask ShowMembersAsync(VoiceChannel channel)
    {
        var members = channel.Members;
        foreach (var member in members)
        {
            await member.InvokeViewPlugInAsync<IVoiceChatViewPlugIn>(p => p.ShowVoiceChannelMembersAsync(members)).ConfigureAwait(false);
        }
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

    private async ValueTask OnPlayerLeftWorldAsync(Player player)
    {
        await this.LeaveAsync(player).ConfigureAwait(false);
    }
}
