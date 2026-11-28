// <copyright file="VoiceChannelInfo.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Services;

/// <summary>
/// A voice channel as the administration panel shows it.
/// </summary>
/// <param name="GameServerId">The identifier of the game server which hosts the channel.</param>
/// <param name="GameServerDescription">The description of the game server.</param>
/// <param name="Name">The name of the channel.</param>
/// <param name="Members">The character names of the members, in the order in which they joined.</param>
public sealed record VoiceChannelInfo(int GameServerId, string GameServerDescription, string Name, IReadOnlyList<string> Members);
