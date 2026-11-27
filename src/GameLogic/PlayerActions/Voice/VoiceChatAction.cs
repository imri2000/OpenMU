// <copyright file="VoiceChatAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Voice;

using System.Runtime.CompilerServices;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Voice;

/// <summary>
/// The actions of the voice chat: joining and leaving a voice channel, and speaking in it.
/// </summary>
public class VoiceChatAction
{
    /// <summary>
    /// The maximum number of bytes of a channel name. It's the length of the name field of the messages.
    /// </summary>
    internal const int MaximumChannelNameBytes = 20;

    /// <summary>
    /// The rate limiter of each speaker. Weak, so it doesn't keep players which left alive.
    /// </summary>
    private readonly ConditionalWeakTable<Player, VoiceRateLimiter> _rateLimiters = new();

    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="VoiceChatAction"/> class.
    /// </summary>
    /// <param name="timeProvider">The time provider; the system time, if <c>null</c>.</param>
    public VoiceChatAction(TimeProvider? timeProvider = null)
    {
        this._timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Lets the player join the voice channel with the name.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="channelName">The name of the channel.</param>
    /// <returns>The result.</returns>
    public async ValueTask<VoiceChannelJoinResult> JoinAsync(Player player, string channelName)
    {
        var name = channelName.Trim();
        var result = VoiceChannelJoinResult.NotAvailable;
        if (VoiceChatFeaturePlugIn.Get(player.GameContext) is { } plugIn)
        {
            var configuration = plugIn.Configuration ?? new VoiceChatConfiguration();
            result = IsValidName(name, configuration)
                ? await plugIn.Channels.JoinAsync(player, name, GetMaximumMembers(configuration)).ConfigureAwait(false)
                : VoiceChannelJoinResult.InvalidName;
        }

        if (result != VoiceChannelJoinResult.Joined)
        {
            await player.InvokeViewPlugInAsync<IVoiceChatViewPlugIn>(p => p.ShowVoiceChannelResultAsync(result, name)).ConfigureAwait(false);
        }

        return result;
    }

    /// <summary>
    /// Lets the player leave the voice channel he's in.
    /// </summary>
    /// <param name="player">The player.</param>
    public async ValueTask LeaveAsync(Player player)
    {
        // Even when the voice chat got deactivated in the meantime, the player can still leave.
        if (VoiceChatFeaturePlugIn.Get(player.GameContext) is not { } plugIn
            || await plugIn.Channels.LeaveAsync(player).ConfigureAwait(false) is not { } channel)
        {
            return;
        }

        await player.InvokeViewPlugInAsync<IVoiceChatViewPlugIn>(p => p.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.Left, channel.Name)).ConfigureAwait(false);
    }

    /// <summary>
    /// Relays the audio of the player to the other members of his voice channel.
    /// Audio which is too big, or which exceeds the allowed rate, is dropped.
    /// </summary>
    /// <param name="player">The speaking player.</param>
    /// <param name="sequence">The number of the message of the speaker.</param>
    /// <param name="opusData">The encoded audio.</param>
    /// <returns><c>true</c>, if the audio was relayed.</returns>
    public async ValueTask<bool> SpeakAsync(Player player, ushort sequence, ReadOnlyMemory<byte> opusData)
    {
        if (VoiceChatFeaturePlugIn.Get(player.GameContext) is not { } plugIn
            || plugIn.Channels.GetChannelOf(player) is not { } channel)
        {
            return false;
        }

        var configuration = plugIn.Configuration ?? new VoiceChatConfiguration();
        if (opusData.IsEmpty
            || opusData.Length > configuration.MaximumMessageSize
            || !this._rateLimiters.GetValue(player, _ => new VoiceRateLimiter(this._timeProvider)).TryTake(opusData.Length, configuration.MaximumBytesPerSecond))
        {
            return false;
        }

        var speakerId = player.Id;
        foreach (var member in channel.Members)
        {
            if (member != player)
            {
                await member.InvokeViewPlugInAsync<IVoiceChatViewPlugIn>(p => p.PlayVoiceDataAsync(speakerId, sequence, opusData)).ConfigureAwait(false);
            }
        }

        return true;
    }

    /// <summary>
    /// Checks the name of a channel: letters, digits, spaces, hyphens and underscores, of the configured
    /// minimum length, and short enough for the messages.
    /// </summary>
    private static bool IsValidName(string name, VoiceChatConfiguration configuration)
    {
        var minimumLength = Math.Max(1, configuration.MinimumChannelNameLength);
        return name.Length >= minimumLength
               && Encoding.UTF8.GetByteCount(name) <= MaximumChannelNameBytes
               && name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_');
    }

    /// <summary>
    /// Gets the maximum number of members of a channel. The member list carries the count in a byte.
    /// </summary>
    private static int GetMaximumMembers(VoiceChatConfiguration configuration)
    {
        return Math.Clamp(configuration.MaximumMembersPerChannel, 1, byte.MaxValue);
    }
}
