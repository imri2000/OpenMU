// <copyright file="VoiceChannelJoinResult.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Voice;

/// <summary>
/// The result of a request to join or to leave a voice channel.
/// </summary>
public enum VoiceChannelJoinResult
{
    /// <summary>
    /// The player is in the channel now.
    /// </summary>
    Joined,

    /// <summary>
    /// The player isn't in the channel anymore.
    /// </summary>
    Left,

    /// <summary>
    /// The voice chat isn't available on this server.
    /// </summary>
    NotAvailable,

    /// <summary>
    /// The channel has as many members as allowed.
    /// </summary>
    ChannelFull,

    /// <summary>
    /// The name is too short or too long, or contains characters which aren't allowed.
    /// </summary>
    InvalidName,
}
