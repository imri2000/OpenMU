// <copyright file="AddIceAngelUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Ice Angel (700) and its spawn area in Devias to existing databases.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddIceAngelUpdatePlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddIceAngelUpdatePlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("0A3E83D1-9FEF-43DE-8EB9-0F4DC49450D5")]
public class AddIceAngelUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plugin name.
    /// </summary>
    internal const string PlugInName = "Add the Ice Angel";

    /// <summary>
    /// The plugin description.
    /// </summary>
    internal const string PlugInDescription = "Adds the Ice Angel (700), a winged swordswoman which only the open source client shows, and its spawn area in Devias. A customized spawn area of it is set back to the initial values.";

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Maps.FirstOrDefault(map => map.Number == Version075.Maps.Devias.Number) is not { } devias)
        {
            return ValueTask.CompletedTask;
        }

        var monster = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == IceAngel.MonsterNumber)
                      ?? IceAngel.CreateMonster(context, gameConfiguration);

        var spawn = IceAngel.Spawn;
        var id = GuidHelper.CreateGuid<MonsterSpawnArea>(devias.Number, spawn.Number);
        var area = devias.MonsterSpawns.FirstOrDefault(s => s.GetId() == id);
        if (area is null)
        {
            area = context.CreateNew<MonsterSpawnArea>();
            area.SetGuid(id);
            devias.MonsterSpawns.Add(area);
        }

        area.GameMap = devias;
        area.MonsterDefinition = monster;
        area.Quantity = spawn.Quantity;
        area.Direction = Direction.Undefined;
        area.SpawnTrigger = SpawnTrigger.Automatic;
        area.X1 = spawn.X1;
        area.X2 = spawn.X2;
        area.Y1 = spawn.Y1;
        area.Y2 = spawn.Y2;
        area.WaveNumber = 0;
        return ValueTask.CompletedTask;
    }
}
