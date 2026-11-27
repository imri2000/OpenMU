// <copyright file="VoiceRateLimiter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Voice;

/// <summary>
/// Limits the audio which one speaker sends, so that a client can't flood a channel.
/// </summary>
/// <remarks>
/// A token bucket: it holds the bytes of one second, and refills continuously at the allowed rate. So a speaker
/// can't exceed the rate on average, but a delayed burst of messages, as TCP delivers them after a hiccup, passes.
/// </remarks>
public sealed class VoiceRateLimiter
{
    private readonly TimeProvider _timeProvider;

    private readonly object _sync = new();

    private long _lastTimestamp;

    private double _availableBytes = double.NaN;

    /// <summary>
    /// Initializes a new instance of the <see cref="VoiceRateLimiter"/> class.
    /// </summary>
    /// <param name="timeProvider">The time provider.</param>
    public VoiceRateLimiter(TimeProvider timeProvider)
    {
        this._timeProvider = timeProvider;
    }

    /// <summary>
    /// Takes the bytes of a message from the bucket, if they are available.
    /// </summary>
    /// <param name="byteCount">The number of bytes of the message.</param>
    /// <param name="bytesPerSecond">The allowed bytes per second.</param>
    /// <returns><c>true</c>, if the message may be sent; <c>false</c>, if it exceeds the rate.</returns>
    public bool TryTake(int byteCount, int bytesPerSecond)
    {
        lock (this._sync)
        {
            var now = this._timeProvider.GetTimestamp();
            if (double.IsNaN(this._availableBytes))
            {
                this._availableBytes = bytesPerSecond;
            }
            else
            {
                var elapsedSeconds = this._timeProvider.GetElapsedTime(this._lastTimestamp, now).TotalSeconds;
                this._availableBytes = Math.Min(bytesPerSecond, this._availableBytes + (elapsedSeconds * bytesPerSecond));
            }

            this._lastTimestamp = now;
            if (this._availableBytes < byteCount)
            {
                return false;
            }

            this._availableBytes -= byteCount;
            return true;
        }
    }
}
