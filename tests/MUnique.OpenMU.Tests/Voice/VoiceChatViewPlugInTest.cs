// <copyright file="VoiceChatViewPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Voice;

using System.IO;
using System.IO.Pipelines;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;
using Nito.AsyncEx;
using VoiceChannelJoinResult = MUnique.OpenMU.GameLogic.Voice.VoiceChannelJoinResult;

/// <summary>
/// Tests for the <see cref="VoiceChatViewPlugIn"/>. The byte layout is the contract with the game client.
/// </summary>
[TestFixture]
public class VoiceChatViewPlugInTest
{
    /// <summary>
    /// Tests the layout of the join result: C1 25 F5 0F, the result, and the name in 20 bytes.
    /// </summary>
    [Test]
    public async Task JoinResultHasTheLayoutOfTheClientAsync()
    {
        var (view, output) = CreateView();

        await view.ShowVoiceChannelResultAsync(VoiceChannelJoinResult.ChannelFull, "Lobby").ConfigureAwait(false);

        var data = output.ToArray();
        Assert.That(data[..5], Is.EqualTo(new byte[] { 0xC1, 25, 0xF5, 0x0F, 3 }));
        Assert.That(Encoding.UTF8.GetString(data, 5, 5), Is.EqualTo("Lobby"));
        Assert.That(data, Has.Length.EqualTo(25));
    }

    /// <summary>
    /// Tests the layout of the member list: C2 with the length, F5 11, the count, and per member the id
    /// (little endian) and the name in 10 bytes.
    /// </summary>
    [Test]
    public async Task MemberListHasTheLayoutOfTheClientAsync()
    {
        var (view, output) = CreateView();
        var first = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var second = await PlayerTestHelper.CreatePlayerAsync(first.GameContext).ConfigureAwait(false);
        first.Id = 0x0102;
        first.SelectedCharacter!.Name = "Alpha";
        second.Id = 7;
        second.SelectedCharacter!.Name = "Beta";

        await view.ShowVoiceChannelMembersAsync([first, second]).ConfigureAwait(false);

        var data = output.ToArray();
        Assert.That(data, Has.Length.EqualTo(6 + (2 * 12)));
        Assert.That(data[..6], Is.EqualTo(new byte[] { 0xC2, 0, 30, 0xF5, 0x11, 2 }));
        Assert.That(data[6..8], Is.EqualTo(new byte[] { 0x02, 0x01 }));
        Assert.That(Encoding.UTF8.GetString(data, 8, 5), Is.EqualTo("Alpha"));
        Assert.That(data[18..20], Is.EqualTo(new byte[] { 7, 0 }));
        Assert.That(Encoding.UTF8.GetString(data, 20, 4), Is.EqualTo("Beta"));
    }

    /// <summary>
    /// Tests the layout of the relayed audio: C2 with the length, F5 13, the speaker id and the sequence
    /// (little endian), and the audio as it was sent.
    /// </summary>
    [Test]
    public async Task VoiceDataHasTheLayoutOfTheClientAsync()
    {
        var (view, output) = CreateView();

        await view.PlayVoiceDataAsync(0x0102, 0x0304, new byte[] { 2, 0xAA, 0xBB }).ConfigureAwait(false);

        var data = output.ToArray();
        Assert.That(data, Is.EqualTo(new byte[] { 0xC2, 0, 12, 0xF5, 0x13, 0x02, 0x01, 0x04, 0x03, 2, 0xAA, 0xBB }));
    }

    private static (VoiceChatViewPlugIn View, MemoryStream Output) CreateView()
    {
        var manager = new PlugInManager(null, new NullLoggerFactory(), null, null);
        var gameContext = new Mock<IGameServerContext>();
        gameContext.Setup(c => c.PersistenceContextProvider).Returns(new Mock<IPersistenceContextProvider>().Object);
        gameContext.Setup(c => c.Configuration).Returns(new GameConfiguration());
        gameContext.Setup(c => c.PlugInManager).Returns(manager);
        gameContext.Setup(c => c.FeaturePlugIns).Returns(new FeaturePlugInContainer(manager));
        gameContext.Setup(c => c.LoggerFactory).Returns(new NullLoggerFactory());

        var output = new MemoryStream();
        var writer = PipeWriter.Create(output, new StreamPipeWriterOptions(leaveOpen: true));
        var connection = new Mock<IConnection>();
        connection.SetupGet(c => c.Connected).Returns(true);
        connection.SetupGet(c => c.Output).Returns(writer);
        connection.SetupGet(c => c.OutputLock).Returns(new AsyncLock());
        var player = new RemotePlayer(gameContext.Object, connection.Object, new ClientVersion(106, 3, ClientLanguage.Invariant));
        return (new VoiceChatViewPlugIn(player), output);
    }
}
