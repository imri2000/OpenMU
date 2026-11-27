// <copyright file="VoiceChatViewPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;
using JoinResultType = MUnique.OpenMU.Network.Packets.ServerToClient.VoiceChannelJoinResult.VoiceChannelJoinResultType;
using VoiceChannelJoinResult = MUnique.OpenMU.GameLogic.Voice.VoiceChannelJoinResult;

/// <summary>
/// The default implementation of the <see cref="IVoiceChatViewPlugIn"/> which sends the voice chat messages
/// to the game client.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.VoiceChatViewPlugIn_Name), Description = nameof(PlugInResources.VoiceChatViewPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("ED81A2BF-DFBC-491D-ACA6-4D3114BAF908")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public class VoiceChatViewPlugIn : IVoiceChatViewPlugIn
{
    private readonly RemotePlayer _player;

    /// <summary>
    /// Initializes a new instance of the <see cref="VoiceChatViewPlugIn"/> class.
    /// </summary>
    /// <param name="player">The player.</param>
    public VoiceChatViewPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc/>
    public async ValueTask ShowVoiceChannelResultAsync(VoiceChannelJoinResult result, string channelName)
    {
        await this._player.Connection.SendVoiceChannelJoinResultAsync(Convert(result), channelName).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async ValueTask ShowVoiceChannelMembersAsync(IReadOnlyList<Player> members)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        int Write()
        {
            var size = VoiceChannelMembersRef.GetRequiredSize(members.Count);
            var packet = new VoiceChannelMembersRef(connection.Output.GetSpan(size)[..size])
            {
                MemberCount = (byte)members.Count,
            };

            for (int i = 0; i < members.Count; i++)
            {
                var target = packet[i];
                target.Id = members[i].Id;
                target.Name = members[i].Name;
            }

            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async ValueTask PlayVoiceDataAsync(ushort speakerId, ushort sequence, ReadOnlyMemory<byte> opusData)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        int Write()
        {
            var size = VoiceDataRef.GetRequiredSize(opusData.Length);
            var packet = new VoiceDataRef(connection.Output.GetSpan(size)[..size])
            {
                SpeakerId = speakerId,
                Sequence = sequence,
            };

            opusData.Span.CopyTo(packet.OpusData);
            return size;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }

    private static JoinResultType Convert(VoiceChannelJoinResult result) => result switch
    {
        VoiceChannelJoinResult.Joined => JoinResultType.Joined,
        VoiceChannelJoinResult.Left => JoinResultType.Left,
        VoiceChannelJoinResult.ChannelFull => JoinResultType.ChannelFull,
        VoiceChannelJoinResult.InvalidName => JoinResultType.InvalidName,
        _ => JoinResultType.NotAvailable,
    };
}
