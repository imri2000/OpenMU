// <copyright file="SpawnIceAngelChatCommandArgs.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;

/// <summary>
/// Arguments used by <see cref="SpawnIceAngelChatCommandPlugIn"/>.
/// </summary>
public class SpawnIceAngelChatCommandArgs : ArgumentsBase
{
    /// <summary>
    /// Gets or sets the number of monsters to create; one when it's left out.
    /// </summary>
    [Argument("count", false)]
    public int Count { get; set; }
}
