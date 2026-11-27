// <copyright file="VoiceChannel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Voice;

/// <summary>
/// A named voice channel: everybody in it hears the others.
/// </summary>
/// <remarks>
/// The members are replaced as a whole when they change, which is rare. So relaying the audio, which happens
/// many times per second, reads them without a lock and without allocating.
/// Changes are made by the <see cref="VoiceChannelManager"/> only, under its lock.
/// </remarks>
public sealed class VoiceChannel
{
    private volatile Player[] _members = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="VoiceChannel"/> class.
    /// </summary>
    /// <param name="name">The name, as the player who created the channel wrote it.</param>
    public VoiceChannel(string name)
    {
        this.Name = name;
    }

    /// <summary>
    /// Gets the name, as the player who created the channel wrote it.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the members, in the order in which they joined.
    /// </summary>
    public IReadOnlyList<Player> Members => this._members;

    /// <summary>
    /// Adds a member.
    /// </summary>
    /// <param name="player">The player.</param>
    internal void Add(Player player)
    {
        this._members = [.. this._members, player];
    }

    /// <summary>
    /// Removes a member.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the player was a member.</returns>
    internal bool Remove(Player player)
    {
        var members = this._members;
        if (Array.IndexOf(members, player) < 0)
        {
            return false;
        }

        this._members = members.Where(member => member != player).ToArray();
        return true;
    }
}
