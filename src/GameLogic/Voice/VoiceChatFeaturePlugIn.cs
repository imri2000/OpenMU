// <copyright file="VoiceChatFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Voice;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The voice chat: players join voice channels by name, and everybody in a channel hears the others,
/// wherever they are on the game server. The game client sends the encoded audio over its game connection,
/// and the server relays it to the other members without looking into it.
/// </summary>
/// <remarks>
/// The original game had no voice chat; it's a feature of the open source client. A channel spans one game
/// server, because the audio is relayed by the game server the players are connected to.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.VoiceChatFeaturePlugIn_Name), Description = nameof(PlugInResources.VoiceChatFeaturePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("2660CDC7-5DF8-4B1E-9C7E-EA6903395BF1")]
public class VoiceChatFeaturePlugIn : IFeaturePlugIn, IDisabledByDefault, ISupportCustomConfiguration<VoiceChatConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    public VoiceChatConfiguration? Configuration { get; set; }

    /// <summary>
    /// Gets the voice channels of the game context.
    /// </summary>
    public VoiceChannelManager Channels { get; } = new();

    /// <summary>
    /// Gets the voice chat plugin of the game context.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The plugin; <c>null</c>, if the voice chat is deactivated.</returns>
    public static VoiceChatFeaturePlugIn? Get(IGameContext gameContext)
    {
        return gameContext.FeaturePlugIns.GetPlugIn<VoiceChatFeaturePlugIn>();
    }

    /// <inheritdoc />
    public object CreateDefaultConfig()
    {
        return new VoiceChatConfiguration();
    }
}
