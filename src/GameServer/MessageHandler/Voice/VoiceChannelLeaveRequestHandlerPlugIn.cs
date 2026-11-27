// <copyright file="VoiceChannelLeaveRequestHandlerPlugIn.cs" company="MUnique">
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
/// Handler for the request of a player to leave his voice channel.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VoiceChannelLeaveRequestHandlerPlugIn_Name), Description = nameof(PlugInResources.VoiceChannelLeaveRequestHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("592EC4DB-339B-4505-8E90-17BF2AD2AC5B")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
[BelongsToGroup(ChatCommandGroupHandlerPlugIn.GroupKey)]
internal class VoiceChannelLeaveRequestHandlerPlugIn : ISubPacketHandlerPlugIn
{
    private readonly VoiceChatAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => VoiceChannelLeaveRequest.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        await this._action.LeaveAsync(player).ConfigureAwait(false);
    }
}
