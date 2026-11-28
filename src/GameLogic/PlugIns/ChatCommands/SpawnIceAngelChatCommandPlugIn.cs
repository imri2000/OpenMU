// <copyright file="SpawnIceAngelChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master create Ice Angels around himself: <c>/iceangel [count]</c>.
/// They walk and attack like spawned monsters, but don't respawn after they died.
/// </summary>
[Guid("3EADE548-D128-4D6D-9AB8-785FF98998CA")]
[PlugIn]
[Display(Name = nameof(PlugInResources.SpawnIceAngelChatCommandPlugIn_Name), Description = nameof(PlugInResources.SpawnIceAngelChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(SpawnIceAngelChatCommandArgs), CharacterStatus.GameMaster)]
public class SpawnIceAngelChatCommandPlugIn : ChatCommandPlugInBase<SpawnIceAngelChatCommandArgs>, ISupportCustomConfiguration<SpawnIceAngelChatCommandPlugIn.SpawnIceAngelConfiguration>, ISupportDefaultCustomConfiguration
{
    private const string Command = "/iceangel";

    /// <summary>
    /// The distance from the game master in which the monsters appear.
    /// </summary>
    private const int SpawnRadius = 3;

    /// <summary>
    /// Gets or sets the configuration.
    /// </summary>
    public SpawnIceAngelConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc/>
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public object CreateDefaultConfig() => new SpawnIceAngelConfiguration();

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, SpawnIceAngelChatCommandArgs arguments)
    {
        var configuration = this.Configuration ?? (SpawnIceAngelConfiguration)this.CreateDefaultConfig();
        var monsterDefinition = player.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == configuration.MonsterNumber);
        if (monsterDefinition is null)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.MonsterNotFoundByNumber), configuration.MonsterNumber).ConfigureAwait(false);
            return;
        }

        if (player.CurrentMap is not { } gameMap)
        {
            return;
        }

        var count = Math.Clamp(arguments.Count, 1, Math.Max(configuration.MaximumCount, 1));
        var area = new MonsterSpawnArea
        {
            GameMap = gameMap.Definition,
            MonsterDefinition = monsterDefinition,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            Quantity = (short)count,
            X1 = (byte)Math.Max(player.Position.X - SpawnRadius, byte.MinValue),
            X2 = (byte)Math.Min(player.Position.X + SpawnRadius, byte.MaxValue),
            Y1 = (byte)Math.Max(player.Position.Y - SpawnRadius, byte.MinValue),
            Y2 = (byte)Math.Min(player.Position.Y + SpawnRadius, byte.MaxValue),
        };

        for (var i = 0; i < count; i++)
        {
            var intelligence = new BasicMonsterIntelligence();
            var monster = new Monster(area, monsterDefinition, gameMap, player.GameContext.DropGenerator, intelligence, player.GameContext.PlugInManager, player.GameContext.PathFinderPool);
            intelligence.Npc = monster;
            monster.Initialize();
            await gameMap.AddAsync(monster).ConfigureAwait(false);
            monster.OnSpawn();
        }

        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.MonstersCreatedAroundYou), count, monsterDefinition.Designation.GetTranslation(player.Culture)).ConfigureAwait(false);
    }

    /// <summary>
    /// Configuration for the <see cref="SpawnIceAngelChatCommandPlugIn"/>.
    /// </summary>
    public class SpawnIceAngelConfiguration
    {
        /// <summary>
        /// Gets or sets the number of the monster which is created; the Ice Angel by default.
        /// </summary>
        [Display(Name = nameof(MUnique.OpenMU.GameLogic.Properties.PlugInResources.SpawnIceAngelConfiguration_MonsterNumber_Name), Description = nameof(MUnique.OpenMU.GameLogic.Properties.PlugInResources.SpawnIceAngelConfiguration_MonsterNumber_Description), ResourceType = typeof(MUnique.OpenMU.GameLogic.Properties.PlugInResources))]
        public short MonsterNumber { get; set; } = 700;

        /// <summary>
        /// Gets or sets the maximum number of monsters which one command creates.
        /// </summary>
        [Display(Name = nameof(MUnique.OpenMU.GameLogic.Properties.PlugInResources.SpawnIceAngelConfiguration_MaximumCount_Name), Description = nameof(MUnique.OpenMU.GameLogic.Properties.PlugInResources.SpawnIceAngelConfiguration_MaximumCount_Description), ResourceType = typeof(MUnique.OpenMU.GameLogic.Properties.PlugInResources))]
        public int MaximumCount { get; set; } = 10;
    }
}
