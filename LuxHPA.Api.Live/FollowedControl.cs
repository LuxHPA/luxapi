// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Client;
using Microsoft.Extensions.Logging;

namespace LuxHPA.Api.Live;

/// <summary>
/// The control of the music server of a LuxDSP, with what the music server offers, read each time one connects or new
/// settings may have named another. The owner uses it from one thread
/// </summary>
public sealed class FollowedControl
{
    #region Fields

    /// <summary>
    /// The API of LuxDSP
    /// </summary>
    private readonly MusicClient _client;

    /// <summary>
    /// Runs an action on the thread of the owner
    /// </summary>
    private readonly Action<Action> _post;

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// The revision of the settings of LuxDSP that name the music server of <see cref="State"/>
    /// </summary>
    private long _settings;

    /// <summary>
    /// <see cref="Info"/> is read, or being read
    /// </summary>
    private bool _informed;

    /// <summary>
    /// Counts the readings of <see cref="Info"/>: one started before the last is over, and its answer dropped
    /// </summary>
    private int _readings;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the control, unknown until <see cref="Take"/>
    /// </summary>
    /// <param name="client">The API of LuxDSP</param>
    /// <param name="post">Runs an action on the thread of the owner</param>
    /// <param name="logger">The log</param>
    public FollowedControl(MusicClient client, Action<Action> post, ILogger logger)
    {
        this._client = client;
        this._post = post;
        this._logger = logger;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Forgets the control, as the owner opens everything again
    /// </summary>
    public void Clear()
    {
        this.ReadAgain();
        this.State = null;
        this.Info = null;
    }

    /// <summary>
    /// The state of LuxDSP is read again: the next <see cref="Take"/> reads again what the music server offers, and
    /// <see cref="Info"/> stays until then
    /// </summary>
    public void ReadAgain()
    {
        this._readings++;
        this._informed = false;
    }

    /// <summary>
    /// Takes the state of the control. What a connected music server offers is read again after each failure, and stays
    /// the one read last until the answer
    /// </summary>
    /// <param name="state">The state</param>
    /// <param name="settings">The revision of the settings that name the music server</param>
    /// <param name="cancellationToken">Stops the reading</param>
    /// <returns>True when the state changed, or what the music server offers is read again</returns>
    public bool Take(ControlState state, long settings, CancellationToken cancellationToken)
    {
        bool reads = state == ControlState.Connected && (settings != this._settings || !this._informed);

        this._settings = settings;
        if (state == this.State && !reads)
            return false;
        this.State = state;
        if (state != ControlState.Connected)
            this.Info = null;
        this._informed = reads;
        int reading = ++this._readings;
        if (reads)
            _ = Task.Run(() => this.ReadAsync(reading, cancellationToken), cancellationToken);
        return true;
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Reads what the music server offers until LuxDSP answers, another reading starts or the owner stops
    /// </summary>
    /// <param name="reading">The count of the reading</param>
    /// <param name="cancellationToken">Stops the reading</param>
    /// <returns>A task that completes with the reading</returns>
    private Task ReadAsync(int reading, CancellationToken cancellationToken)
    {
        void Tell(Action change) => this._post(() =>
        {
            if (reading != this._readings)
                return;
            change();
            this.Changed?.Invoke();
        });

        return RepeatedReading.RunAsync(
            async () =>
            {
                ControlInfo info = await this._client.InfoAsync(cancellationToken);
                Tell(() => this.Info = info);
            },
            () => reading == Volatile.Read(ref this._readings),
            error =>
            {
                this._logger.LogWarning(error, "control of the music server not read");
                if (this.ForgetsOnFailure)
                    Tell(() => this.Info = null);
            },
            cancellationToken);
    }

    #endregion

    #region Properties

    /// <summary>
    /// A reading that fails forgets <see cref="Info"/>, which can be of another music server by then; otherwise it stays
    /// until the answer
    /// </summary>
    public bool ForgetsOnFailure { get; init; }

    /// <summary>
    /// The state of the control; <see langword="null"/> before the first one
    /// </summary>
    public ControlState? State { get; private set; }

    /// <summary>
    /// What the music server offers, while one is connected and once it is read
    /// </summary>
    public ControlInfo? Info { get; private set; }

    #endregion

    #region Events

    /// <summary>
    /// A reading changed <see cref="Info"/>. On the thread of the owner
    /// </summary>
    public event Action? Changed;

    #endregion
}
