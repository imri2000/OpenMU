// <copyright file="VoiceChannels.razor.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Pages;

using System.Threading;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.Persistence.AdminAuth;
using MUnique.OpenMU.Web.AdminPanel.Operations;
using MUnique.OpenMU.Web.AdminPanel.Properties;
using MUnique.OpenMU.Web.AdminPanel.Services;
using MUnique.OpenMU.Web.Shared;
using MUnique.OpenMU.Web.Shared.Components.Modal;
using MUnique.OpenMU.Web.Shared.Components.Toast;

/// <summary>
/// Shows the voice channels of the in-process game servers, and lets an operator close them and remove
/// players from them. The channels are refreshed every few seconds, because they change as players
/// join and leave them.
/// </summary>
public partial class VoiceChannels : ComponentBase, IAsyncDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);

    private readonly CancellationTokenSource _disposeCts = new();

    private IReadOnlyList<VoiceChannelInfo> _channels = [];

    private bool _isWorking;

    /// <summary>
    /// Gets or sets the voice chat service.
    /// </summary>
    [Inject]
    public VoiceChatManagementService VoiceChat { get; set; } = null!;

    /// <summary>
    /// Gets or sets the toast service.
    /// </summary>
    [Inject]
    public IToastService ToastService { get; set; } = null!;

    /// <summary>
    /// Gets or sets the modal service.
    /// </summary>
    [Inject]
    public IModalService ModalService { get; set; } = null!;

    /// <summary>
    /// Gets or sets the logger.
    /// </summary>
    [Inject]
    public ILogger<VoiceChannels> Logger { get; set; } = null!;

    [Inject]
    private AdminOperationExecutor Executor { get; set; } = null!;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        this.VoiceChat.AvailabilityChanged -= this.OnAvailabilityChanged;
        await this._disposeCts.CancelAsync().ConfigureAwait(false);
        this._disposeCts.Dispose();
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();
        this._channels = this.VoiceChat.GetChannels();
        this.VoiceChat.AvailabilityChanged += this.OnAvailabilityChanged;
        _ = this.RefreshPeriodicallyAsync(this._disposeCts.Token);
    }

    private async Task RefreshPeriodicallyAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(RefreshInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!this._isWorking)
                {
                    await this.InvokeAsync(this.RefreshAsync).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The page was closed.
        }
        catch (Exception exception)
        {
            this.Logger.LogError(exception, "The voice channels could not be refreshed.");
        }
    }

    private void OnAvailabilityChanged(object? sender, EventArgs e)
    {
        _ = this.InvokeAsync(this.RefreshAsync);
    }

    private Task RefreshAsync()
    {
        this._channels = this.VoiceChat.GetChannels();
        this.StateHasChanged();
        return Task.CompletedTask;
    }

    private async Task CloseChannelAsync(VoiceChannelInfo channel)
    {
        if (!await this.ModalService.ShowQuestionAsync(
                Resources.VoiceCloseChannel,
                string.Format(Resources.VoiceConfirmCloseChannel, channel.Name))
            .ConfigureAwait(true))
        {
            return;
        }

        await this.RunOperationAsync(
            "voice_close_channel",
            new { serverId = channel.GameServerId, channel = channel.Name },
            () => this.VoiceChat.CloseChannelAsync(channel.GameServerId, channel.Name),
            string.Format(Resources.VoiceChannelClosed, channel.Name)).ConfigureAwait(true);
    }

    private async Task CloseAllChannelsAsync()
    {
        if (!await this.ModalService.ShowQuestionAsync(
                Resources.VoiceCloseAllChannels,
                Resources.VoiceConfirmCloseAllChannels)
            .ConfigureAwait(true))
        {
            return;
        }

        await this.RunOperationAsync(
            "voice_close_all_channels",
            new { },
            async () => await this.VoiceChat.CloseAllChannelsAsync().ConfigureAwait(false) > 0,
            Resources.VoiceAllChannelsClosed).ConfigureAwait(true);
    }

    private async Task RemoveMemberAsync(VoiceChannelInfo channel, string characterName)
    {
        if (!await this.ModalService.ShowQuestionAsync(
                Resources.VoiceRemoveFromChannel,
                string.Format(Resources.VoiceConfirmRemoveFromChannel, characterName, channel.Name))
            .ConfigureAwait(true))
        {
            return;
        }

        await this.RunOperationAsync(
            "voice_remove_member",
            new { serverId = channel.GameServerId, channel = channel.Name, character = characterName },
            () => this.VoiceChat.RemoveMemberAsync(channel.GameServerId, channel.Name, characterName),
            string.Format(Resources.VoiceRemovedFromChannel, characterName, channel.Name)).ConfigureAwait(true);
    }

    /// <summary>
    /// Runs an action as an audited operation. A refused action means that the channel or member
    /// was already gone, e.g. because the players left in the meantime.
    /// </summary>
    private async Task RunOperationAsync(string operation, object arguments, Func<ValueTask<bool>> action, string successMessage)
    {
        if (this._isWorking)
        {
            return;
        }

        this._isWorking = true;
        try
        {
            var succeeded = await this.Executor.ExecuteAsync(
                AdminRoles.Operator,
                operation,
                arguments,
                _ => action(),
                this._disposeCts.Token,
                result => result).ConfigureAwait(true);
            if (succeeded)
            {
                this.ToastService.ShowSuccess(successMessage);
            }
            else
            {
                this.ToastService.ShowError(Resources.VoiceChannelAlreadyGone);
            }
        }
        catch (AdminOperationException exception)
        {
            this.ToastService.ShowError(exception.Message);
        }
        catch (Exception exception)
        {
            this.Logger.LogError(exception, "A voice chat administration operation failed.");
            this.ToastService.ShowError(Resources.VoiceOperationFailed);
        }
        finally
        {
            this._isWorking = false;
            await this.RefreshAsync().ConfigureAwait(true);
        }
    }
}
