// <copyright file="IceAngelDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the data of the Ice Angel and <see cref="AddIceAngelUpdatePlugIn"/>.
/// </summary>
[TestFixture]
internal class IceAngelDataTest
{
    private const byte DeviasNumber = 2;

    /// <summary>
    /// Tests that a new database contains the Ice Angel and its spawn area in Devias.
    /// </summary>
    [Test]
    public async Task NewDatabaseContainsIceAngelAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var gameConfiguration = await CreateConfigurationAsync(contextProvider).ConfigureAwait(false);

        AssertIceAngel(gameConfiguration);
    }

    /// <summary>
    /// Tests that the update adds the Ice Angel and its spawn area to an existing database which lacks them,
    /// and that applying it a second time doesn't change anything.
    /// </summary>
    [Test]
    public async Task UpdateAddsIceAngelAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var gameConfiguration = await CreateConfigurationAsync(contextProvider).ConfigureAwait(false);
        var devias = GetDevias(gameConfiguration);
        foreach (var spawn in devias.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == IceAngel.MonsterNumber).ToList())
        {
            devias.MonsterSpawns.Remove(spawn);
        }

        gameConfiguration.Monsters.Remove(gameConfiguration.Monsters.Single(m => m.Number == IceAngel.MonsterNumber));

        var update = new AddIceAngelUpdatePlugIn();
        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);
        AssertIceAngel(gameConfiguration);

        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);
        AssertIceAngel(gameConfiguration);
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider contextProvider)
    {
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    private static GameMapDefinition GetDevias(GameConfiguration gameConfiguration)
    {
        return gameConfiguration.Maps.Single(map => map.Number == DeviasNumber);
    }

    private static void AssertIceAngel(GameConfiguration gameConfiguration)
    {
        var monster = gameConfiguration.Monsters.Single(m => m.Number == IceAngel.MonsterNumber);
        float Attribute(AttributeSystem.AttributeDefinition definition) =>
            monster.Attributes.Single(a => a.AttributeDefinition?.Id == definition.Id).Value;
        Assert.That(Attribute(Stats.MinimumPhysBaseDmg), Is.EqualTo(500));
        Assert.That(Attribute(Stats.MaximumPhysBaseDmg), Is.EqualTo(500));

        var spawn = GetDevias(gameConfiguration).MonsterSpawns.Single(s => s.MonsterDefinition == monster);
        Assert.That(spawn.Quantity, Is.EqualTo(IceAngel.Spawn.Quantity));
        Assert.That(spawn.SpawnTrigger, Is.EqualTo(SpawnTrigger.Automatic));
        Assert.That((spawn.X1, spawn.X2, spawn.Y1, spawn.Y2), Is.EqualTo((IceAngel.Spawn.X1, IceAngel.Spawn.X2, IceAngel.Spawn.Y1, IceAngel.Spawn.Y2)));
    }
}
