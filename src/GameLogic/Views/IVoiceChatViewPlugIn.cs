// <copyright file="IVoiceChatViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views;

using MUnique.OpenMU.GameLogic.Voice;

/// <summary>
/// The view of the voice chat in named voice channels.
/// </summary>
public interface IVoiceChatViewPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the result of a request to join or to leave a voice channel.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="channelName">The name of the channel.</param>
    ValueTask ShowVoiceChannelResultAsync(VoiceChannelJoinResult result, string channelName);

    /// <summary>
    /// Shows the members of the voice channel of the player, including the player.
    /// </summary>
    /// <param name="members">The members.</param>
    ValueTask ShowVoiceChannelMembersAsync(IReadOnlyList<Player> members);

    /// <summary>
    /// Plays the audio which another member of the voice channel sent.
    /// </summary>
    /// <param name="speakerId">The id of the speaking player.</param>
    /// <param name="sequence">The number of the message of the speaker.</param>
    /// <param name="opusData">The encoded audio, as the speaker sent it.</param>
    ValueTask PlayVoiceDataAsync(ushort speakerId, ushort sequence, ReadOnlyMemory<byte> opusData);
}
