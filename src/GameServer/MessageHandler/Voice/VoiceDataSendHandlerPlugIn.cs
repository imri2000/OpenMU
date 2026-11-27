// <copyright file="VoiceDataSendHandlerPlugIn.cs" company="MUnique">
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
/// Handler for the audio which a player speaks in his voice channel.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VoiceDataSendHandlerPlugIn_Name), Description = nameof(PlugInResources.VoiceDataSendHandlerPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("39442997-6EAB-4C2F-8E13-9BDD17286A9D")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
[BelongsToGroup(ChatCommandGroupHandlerPlugIn.GroupKey)]
internal class VoiceDataSendHandlerPlugIn : ISubPacketHandlerPlugIn
{
    /// <summary>
    /// The index of the encoded audio in the message, after the header, the sub code and the sequence.
    /// </summary>
    private const int OpusDataIndex = 7;

    private readonly VoiceChatAction _action = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => VoiceDataSend.SubCode;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (packet.Length <= OpusDataIndex)
        {
            return;
        }

        VoiceDataSend message = packet;
        var length = Math.Min(message.Header.Length, packet.Length);
        if (length <= OpusDataIndex)
        {
            return;
        }

        await this._action.SpeakAsync(player, message.Sequence, packet[OpusDataIndex..length]).ConfigureAwait(false);
    }
}
