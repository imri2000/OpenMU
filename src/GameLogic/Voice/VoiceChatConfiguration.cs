// <copyright file="VoiceChatConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Voice;

/// <summary>
/// The configuration of the voice chat in named voice channels.
/// </summary>
public class VoiceChatConfiguration
{
    /// <summary>
    /// Gets or sets the maximum number of players in one voice channel.
    /// Every message of a speaker is sent to all other members, so the traffic of a channel grows with the
    /// square of its members. At most 255, because the member list carries the count in a byte.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.VoiceChatConfiguration_MaximumMembersPerChannel_Name), Description = nameof(PlugInResources.VoiceChatConfiguration_MaximumMembersPerChannel_Description))]
    public int MaximumMembersPerChannel { get; set; } = 20;

    /// <summary>
    /// Gets or sets the minimum number of characters of a channel name.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.VoiceChatConfiguration_MinimumChannelNameLength_Name), Description = nameof(PlugInResources.VoiceChatConfiguration_MinimumChannelNameLength_Description))]
    public int MinimumChannelNameLength { get; set; } = 3;

    /// <summary>
    /// Gets or sets the maximum number of bytes of encoded audio in one voice message.
    /// Two Opus frames of 20 milliseconds at the usual 24 kbit/s take about 130 bytes.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.VoiceChatConfiguration_MaximumMessageSize_Name), Description = nameof(PlugInResources.VoiceChatConfiguration_MaximumMessageSize_Description))]
    public int MaximumMessageSize { get; set; } = 600;

    /// <summary>
    /// Gets or sets the maximum number of bytes of encoded audio per second which one speaker may send.
    /// What is above is dropped. 8000 bytes are 64 kbit/s, well above what a voice needs.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.VoiceChatConfiguration_MaximumBytesPerSecond_Name), Description = nameof(PlugInResources.VoiceChatConfiguration_MaximumBytesPerSecond_Description))]
    public int MaximumBytesPerSecond { get; set; } = 8000;
}
