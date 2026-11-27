// <copyright file="VoiceChannelJoinRequestHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Voice;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Voice;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for the request of a player to join a voice channel.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VoiceChannelJoinRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.VoiceChannelJoinRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("CECD1B43-2CC9-44E4-BE59-F95065F209A4")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
[BelongsToGroup(ChatCommandGroupHandlerPlugIn.GroupKey)]
internal class VoiceChannelJoinRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly VoiceChatAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => VoiceChannelJoinRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length < VoiceChannelJoinRequest.Length || player.SelectedCharacter is null)
        {
            return;
        }

        VoiceChannelJoinRequest request = packet;
        await this._action.JoinAsync(player, request.ChannelName).ConfigureAwait(false);
    }
}
