// <copyright file="SpawnIceAngelChatCommandPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.Pathfinding;
using MonsterAttribute = MUnique.OpenMU.Persistence.BasicModel.MonsterAttribute;
using MonsterDefinition = MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition;

/// <summary>
/// Tests for the <see cref="SpawnIceAngelChatCommandPlugIn"/>.
/// </summary>
[TestFixture]
public class SpawnIceAngelChatCommandPlugInTest
{
    /// <summary>
    /// The number of the test monster. <c>CombatHandler</c> caches the combat stats of a monster
    /// definition statically by its number, so it must not be shared with the monsters of other tests.
    /// </summary>
    private const short TestMonsterNumber = 31700;

    /// <summary>
    /// Tests that the command creates the requested number of monsters around the game master.
    /// </summary>
    [Test]
    public async ValueTask CreatesMonstersAroundTheGameMasterAsync()
    {
        var player = await CreateGameMasterAsync().ConfigureAwait(false);
        var plugIn = CreatePlugIn(maximumCount: 10);

        await plugIn.HandleCommandAsync(player, "/iceangel 3").ConfigureAwait(false);

        var monsters = GetMonstersAround(player);
        Assert.That(monsters, Has.Count.EqualTo(3));
        Assert.That(monsters.Select(m => m.Definition.Number), Is.All.EqualTo(TestMonsterNumber));
    }

    /// <summary>
    /// Tests that the command creates one monster when no count is given, and at most the configured maximum.
    /// </summary>
    [Test]
    public async ValueTask CountIsLimitedAsync()
    {
        var player = await CreateGameMasterAsync().ConfigureAwait(false);
        var plugIn = CreatePlugIn(maximumCount: 2);

        await plugIn.HandleCommandAsync(player, "/iceangel").ConfigureAwait(false);
        Assert.That(GetMonstersAround(player), Has.Count.EqualTo(1));

        await plugIn.HandleCommandAsync(player, "/iceangel 50").ConfigureAwait(false);
        Assert.That(GetMonstersAround(player), Has.Count.EqualTo(3));
    }

    /// <summary>
    /// Tests that only game masters may use the command; the chat command processor checks it before the command runs.
    /// </summary>
    [Test]
    public void OnlyGameMastersMayUseTheCommand()
    {
        Assert.That(CreatePlugIn(maximumCount: 10).MinCharacterStatusRequirement, Is.EqualTo(CharacterStatus.GameMaster));
    }

    private static SpawnIceAngelChatCommandPlugIn CreatePlugIn(int maximumCount) => new()
    {
        Configuration = new SpawnIceAngelChatCommandPlugIn.SpawnIceAngelConfiguration
        {
            MonsterNumber = TestMonsterNumber,
            MaximumCount = maximumCount,
        },
    };

    private static async ValueTask<Player> CreateGameMasterAsync()
    {
        var gameConfiguration = PlayerTestHelper.CreateGameConfiguration();
        var monsters = new List<MonsterDefinition> { CreateMonsterDefinition() };
        Mock.Get(gameConfiguration).Setup(c => c.Monsters).Returns(monsters.Cast<DataModel.Configuration.MonsterDefinition>().ToList());
        var mapInitializer = new MapInitializer(gameConfiguration, new Microsoft.Extensions.Logging.Abstractions.NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        var gameContext = new GameContext(gameConfiguration, new Persistence.InMemory.InMemoryPersistenceContextProvider(), mapInitializer, new Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory(), new PlugIns.PlugInManager(null, new Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory(), null, null), NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;
        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        player.SelectedCharacter!.CharacterStatus = CharacterStatus.GameMaster;
        player.Position = new Point(100, 100);
        return player;
    }

    private static MonsterDefinition CreateMonsterDefinition()
    {
        var definition = new MonsterDefinition
        {
            Id = Guid.NewGuid(),
            Number = TestMonsterNumber,
            Designation = "Test Angel",
            ObjectKind = NpcObjectKind.Monster,
        };
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.Level, Value = 1 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.MinimumPhysBaseDmg, Value = 0 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.MaximumPhysBaseDmg, Value = 0 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.DefenseBase, Value = 0 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.MaximumHealth, Value = 1 });
        definition.Attributes.Add(new MonsterAttribute { AttributeDefinition = Stats.AttackRatePvm, Value = 0 });
        return definition;
    }

    private static List<Monster> GetMonstersAround(Player player)
    {
        return player.CurrentMap!.GetAttackablesInRange(player.Position, 5).OfType<Monster>().ToList();
    }
}
