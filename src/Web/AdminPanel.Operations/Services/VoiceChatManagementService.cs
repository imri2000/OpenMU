// <copyright file="VoiceChatManagementService.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Services;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Voice;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Provides the administration panel with access to the voice channels of the in-process game servers.
/// </summary>
/// <remarks>
/// The voice channels are runtime state of the game servers, which isn't transported over the public
/// administration API. Therefore this service only sees game servers which provide their local
/// <see cref="IGameServerContext"/>, like in the all-in-one deployment.
/// </remarks>
public sealed class VoiceChatManagementService : IDisposable
{
    private readonly IReadOnlyList<(IGameServer Server, IGameServerContext Context)> _servers;

    private readonly IReadOnlyList<PlugInManager> _plugInManagers;

    /// <summary>
    /// Initializes a new instance of the <see cref="VoiceChatManagementService"/> class.
    /// </summary>
    /// <param name="serverProvider">The provider of manageable servers.</param>
    public VoiceChatManagementService(IServerProvider serverProvider)
    {
        this._servers = serverProvider.Servers
            .OfType<IGameServer>()
            .Where(server => server is IGameServerContextProvider)
            .OrderBy(server => server.Id)
            .Select(server => (server, ((IGameServerContextProvider)server).Context))
            .ToList();
        this._plugInManagers = this._servers.Select(s => s.Context.PlugInManager).Distinct().ToList();
        foreach (var manager in this._plugInManagers)
        {
            manager.PlugInActivated += this.OnPlugInStateChanged;
            manager.PlugInDeactivated += this.OnPlugInStateChanged;
        }
    }

    /// <summary>
    /// Occurs when the voice chat got activated or deactivated on a game server.
    /// </summary>
    public event EventHandler? AvailabilityChanged;

    /// <summary>
    /// Gets a value indicating whether the voice chat is active on at least one in-process game server.
    /// </summary>
    public bool IsActive => this._servers.Any(s => VoiceChatFeaturePlugIn.Get(s.Context) is not null);

    /// <summary>
    /// Gets the voice channels of all game servers on which the voice chat is active.
    /// </summary>
    /// <returns>The channels, ordered by game server and name.</returns>
    public IReadOnlyList<VoiceChannelInfo> GetChannels()
    {
        var result = new List<VoiceChannelInfo>();
        foreach (var (server, context) in this._servers)
        {
            if (VoiceChatFeaturePlugIn.Get(context) is not { } plugIn)
            {
                continue;
            }

            foreach (var channel in plugIn.Channels.Channels)
            {
                var members = channel.Members
                    .Select(member => member.SelectedCharacter?.Name)
                    .OfType<string>()
                    .ToList();
                result.Add(new VoiceChannelInfo(server.Id, server.Description, channel.Name, members));
            }
        }

        return result;
    }

    /// <summary>
    /// Closes a voice channel; its members are told that they left it.
    /// </summary>
    /// <param name="gameServerId">The game server identifier.</param>
    /// <param name="channelName">The name of the channel.</param>
    /// <returns><c>true</c>, if the channel existed.</returns>
    public ValueTask<bool> CloseChannelAsync(int gameServerId, string channelName)
    {
        return this.GetChannels(gameServerId) is { } channels
            ? channels.CloseAsync(channelName)
            : ValueTask.FromResult(false);
    }

    /// <summary>
    /// Closes all voice channels of all game servers.
    /// </summary>
    /// <returns>The number of closed channels.</returns>
    public async ValueTask<int> CloseAllChannelsAsync()
    {
        var closed = 0;
        foreach (var (_, context) in this._servers)
        {
            if (VoiceChatFeaturePlugIn.Get(context) is { } plugIn)
            {
                closed += await plugIn.Channels.CloseAllAsync().ConfigureAwait(false);
            }
        }

        return closed;
    }

    /// <summary>
    /// Removes a player from a voice channel; he's told that he left it.
    /// </summary>
    /// <param name="gameServerId">The game server identifier.</param>
    /// <param name="channelName">The name of the channel.</param>
    /// <param name="characterName">The name of the member's character.</param>
    /// <returns><c>true</c>, if the character was a member of the channel.</returns>
    public ValueTask<bool> RemoveMemberAsync(int gameServerId, string channelName, string characterName)
    {
        return this.GetChannels(gameServerId) is { } channels
            ? channels.RemoveMemberAsync(channelName, characterName)
            : ValueTask.FromResult(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var manager in this._plugInManagers)
        {
            manager.PlugInActivated -= this.OnPlugInStateChanged;
            manager.PlugInDeactivated -= this.OnPlugInStateChanged;
        }
    }

    private VoiceChannelManager? GetChannels(int gameServerId)
    {
        var context = this._servers.FirstOrDefault(s => s.Server.Id == gameServerId).Context;
        return context is null ? null : VoiceChatFeaturePlugIn.Get(context)?.Channels;
    }

    private void OnPlugInStateChanged(object? sender, PlugInEventArgs e)
    {
        if (e.PlugInType == typeof(VoiceChatFeaturePlugIn))
        {
            this.AvailabilityChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
