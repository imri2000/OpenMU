// <copyright file="IceAngel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Properties;

/// <summary>
/// The data of the Ice Angel: a winged swordswoman in white and grey which roams the icy fields of Devias.
/// </summary>
/// <remarks>
/// It isn't a monster of the original game. Only the open source client (MuMain) knows its number and its model;
/// other clients show an unknown monster instead. Shared by the Devias initializer and
/// <see cref="Updates.AddIceAngelUpdatePlugIn"/>, which adds it to existing databases.
/// </remarks>
internal static class IceAngel
{
    /// <summary>
    /// The number of the monster, which the client knows it by.
    /// </summary>
    internal const short MonsterNumber = 700;

    /// <summary>
    /// The number of its spawn area in Devias, which follows the numbers of <see cref="Version075.Maps.Devias.MonsterSpawnLayout"/>.
    /// </summary>
    internal const short SpawnNumber = 257;

    /// <summary>
    /// Gets the spawn area in the north east of Devias, among the Elite Yetis.
    /// </summary>
    internal static FieldMonsterSpawn Spawn { get; } = new(SpawnNumber, MonsterNumber, 190, 220, 160, 200, 3);

    /// <summary>
    /// Creates the monster definition and adds it to the game configuration.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The created monster definition.</returns>
    internal static MonsterDefinition CreateMonster(IContext context, GameConfiguration gameConfiguration)
    {
        var monster = context.CreateNew<MonsterDefinition>();
        gameConfiguration.Monsters.Add(monster);
        monster.Number = MonsterNumber;
        monster.Designation = LocalizedString.FromResource(() => MonsterNames.IceAngel);
        monster.MoveRange = 3;
        monster.AttackRange = 1;
        monster.ViewRange = 6;
        monster.MoveDelay = new TimeSpan(400 * TimeSpan.TicksPerMillisecond);
        monster.AttackDelay = new TimeSpan(1400 * TimeSpan.TicksPerMillisecond);
        monster.RespawnDelay = new TimeSpan(30 * TimeSpan.TicksPerSecond);
        monster.Attribute = 2;
        monster.NumberOfMaximumItemDrops = 1;
        var attributes = new Dictionary<AttributeDefinition, float>
        {
            { Stats.Level, 85 },
            { Stats.MaximumHealth, 30000 },
            { Stats.MinimumPhysBaseDmg, 500 },
            { Stats.MaximumPhysBaseDmg, 500 },
            { Stats.DefenseBase, 300 },
            { Stats.AttackRatePvm, 500 },
            { Stats.DefenseRatePvm, 180 },
            { Stats.IceResistance, 20 },
            { Stats.PoisonResistance, 10 },
            { Stats.LightningResistance, 10 },
            { Stats.FireResistance, 10 },
        };
        monster.AddAttributes(attributes, context, gameConfiguration);
        monster.SetGuid(monster.Number);
        return monster;
    }
}
