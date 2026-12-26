// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Localization;
using LuxHPA.Api.Json;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// Describes the signal path of a player, step by step, in the language in use. An application that shows some of it in
/// a way of its own derives from it
/// </summary>
public class SignalPathDescriber
{
    #region Fields

    /// <summary>
    /// The texts of the path
    /// </summary>
    private readonly IStringLocalizer<PresentationTexts> _localizer;

    /// <summary>
    /// The labels of numbers and rates
    /// </summary>
    private readonly Formats _formats;

    #endregion

    #region Constructor

    /// <summary>
    /// Prepares the texts and the labels of the description
    /// </summary>
    /// <param name="localizer">The texts of the path</param>
    /// <param name="formats">The labels of numbers and rates</param>
    public SignalPathDescriber(IStringLocalizer<PresentationTexts> localizer, Formats formats)
    {
        this._localizer = localizer;
        this._formats = formats;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Describes a path with the live values of its stream, the chain of SoX gathered under one heading
    /// </summary>
    /// <param name="path">The path</param>
    /// <param name="playback">The playback of the player, whose values go to the device; null to show the device without
    /// them</param>
    /// <returns>The view</returns>
    public SignalPathView Describe(SignalPathPresence path, PlaybackPresence? playback)
    {
        SignalLive? live = path.Live;
        int start = path.Chain.Start;
        int end = path.Chain.End;
        List<SignalPathRow> items;
        if (end > start)
        {
            items = this.StepRows(path, 0, start, playback);
            items.Add(this.ChainRow(path, this.StepRows(path, start, end, playback)));
            items.AddRange(this.StepRows(path, end, path.Steps.Count, playback));
        }
        else
        {
            items = this.StepRows(path, 0, path.Steps.Count, playback);
        }

        bool clipping = live is not null
            && (live.Clips.Any(clip => clip.Samples > 0) || (live.Chain is not null && live.Chain.Running && live.Chain.Clipped > 0));
        return new SignalPathView(clipping, playback?.Underruns ?? 0, Route(path, (name, format) => string.Join(' ', [name, .. this.FormatParts(format, false)])), items);
    }

    /// <summary>
    /// The route of a path in the shortest notation, as «FLAC 24/96 → PCM 32/384», where only the route is shown
    /// </summary>
    /// <param name="path">The signal path</param>
    /// <returns>The two formats; null without a source or a transport</returns>
    public SignalRoute? ShortRoute(SignalPathPresence path) => Route(path, this._formats.SourceLabel);

    #endregion

    #region Protected methods

    /// <summary>
    /// Whether the path shows a step
    /// </summary>
    /// <param name="step">The step</param>
    /// <returns>True for every step</returns>
    protected virtual bool Shows(SignalStep step) => true;

    /// <summary>
    /// The name of the engine that runs the chain
    /// </summary>
    /// <param name="engine">The engine</param>
    /// <returns>The name, as <c>Vulkan · precise</c></returns>
    protected virtual string EngineName(EngineBackend engine) => engine switch
    {
        EngineBackend.CpuReference => this._localizer["settings.cpu_reference"],
        EngineBackend.Vulkan vulkan => $"{this._localizer["signalPath.vulkan"]} · {this._formats.VulkanProfileLabel(vulkan.Profile)}",
        _ => this._localizer["signalPath.cpu"],
    };

    /// <summary>
    /// The title of an element with a name of its own; a name that only repeats the kind adds nothing to it
    /// </summary>
    /// <param name="kindName">The name of the kind of the element</param>
    /// <param name="name">The name of the element</param>
    /// <returns>The title</returns>
    protected virtual string ElementTitle(string kindName, string name) =>
        name.Equals(kindName, StringComparison.CurrentCultureIgnoreCase) ? kindName : $"{kindName} · {name}";

    /// <summary>
    /// The title of an element the path has no description for: its name in the chain
    /// </summary>
    /// <param name="step">The step of the element</param>
    /// <returns>The title</returns>
    protected virtual string PlainTitle(SignalStep step) =>
        this.Named(step.Params, this._localizer.Labelled("elements.names.", SnakeCaseEnumConverter<StepKind>.Name(step.Kind)));

    /// <summary>
    /// A gain in dB with its sign
    /// </summary>
    /// <param name="db">The gain, a finite number</param>
    /// <param name="digits">The most decimals shown</param>
    /// <returns>The text</returns>
    protected virtual string SignedLabel(double db, int digits) => (db > 0 ? "+" : string.Empty) + this._formats.DbLabel(db, digits);

    /// <summary>
    /// The level of a crossfeed in dB
    /// </summary>
    /// <param name="feedDb">The level, a finite number</param>
    /// <returns>The text</returns>
    protected virtual string CrossfeedLabel(double feedDb) => this._formats.DbLabel(feedDb);

    #endregion

    #region Private methods

    /// <summary>
    /// The rows of the steps the path shows, from <paramref name="start"/> to before <paramref name="end"/>
    /// </summary>
    /// <param name="path">The path</param>
    /// <param name="start">The position of the first step</param>
    /// <param name="end">The position after the last step</param>
    /// <param name="playback">The playback of the player, or <see langword="null"/></param>
    /// <returns>The rows</returns>
    private List<SignalPathRow> StepRows(SignalPathPresence path, int start, int end, PlaybackPresence? playback)
    {
        List<SignalPathRow> rows = new List<SignalPathRow>(end - start);
        for (int index = start; index < end; index++)
        {
            if (this.Shows(path.Steps[index]))
                rows.Add(this.StepRow(path.Steps, index, path.Live, playback));
        }
        return rows;
    }

    /// <summary>
    /// The row of a step with its live values
    /// </summary>
    /// <param name="steps">The steps of the path</param>
    /// <param name="index">The position of the step</param>
    /// <param name="live">The live values of the stream, or <see langword="null"/></param>
    /// <param name="playback">The playback of the player, or <see langword="null"/></param>
    /// <returns>The row</returns>
    private SignalPathRow StepRow(IReadOnlyList<SignalStep> steps, int index, SignalLive? live, PlaybackPresence? playback)
    {
        SignalStep step = steps[index];
        StepDescription described = this.DescribeStep(step, index > 0 ? steps[index - 1] : null);
        List<SignalPathChip> chips = new List<SignalPathChip>();
        if (live is not null)
            this.AddStreamValues(step, index, live, chips, described.Details);
        if (step.Kind == StepKind.Device && playback is not null)
            this.AddPlayerValues(playback, chips, described.Details);

        string code = step.Kind == StepKind.Decode ? CommandLine.Posix(step.Command) : string.Empty;
        return new SignalPathRow(
            index.ToString(CultureInfo.InvariantCulture),
            described.Title,
            described.Fact,
            chips,
            described.Details,
            code,
            chips.Exists(chip => chip.Danger),
            []);
    }

    /// <summary>
    /// Adds the live values of the stream to a step: the buffer of the source, the queue to the player and the clipping
    /// </summary>
    /// <param name="step">The step</param>
    /// <param name="index">The position of the step</param>
    /// <param name="live">The live values of the stream</param>
    /// <param name="chips">The chips of the step</param>
    /// <param name="details">The details of the step</param>
    private void AddStreamValues(SignalStep step, int index, SignalLive live, List<SignalPathChip> chips, List<SignalPathFact> details)
    {
        if (step.Kind == StepKind.Source)
        {
            chips.Add(new SignalPathChip(this._localizer["signalPath.bufferChip", this.Seconds(live.Front.HeldMs)]));
            details.Add(new SignalPathFact(this._localizer["signalPath.buffer"], this._localizer["signalPath.held", this.Seconds(live.Front.HeldMs), this.Seconds(live.Front.CapacityMs)]));
        }
        if (step.Kind == StepKind.Transport)
            chips.Add(new SignalPathChip(this._localizer["signalPath.queueChip", $"{this._formats.NumberLabel(live.OutputQueueMs)} ms"]));

        // The exact count of each step, else SoX's running total on the step the output clipping goes to
        StepClip? exact = live.Clips.FirstOrDefault(clip => clip.Step == index);
        ChainLive? chain = live.Chain;
        if (exact is not null)
        {
            chips.Add(new SignalPathChip(this._localizer["signalPath.clip", this._formats.NumberLabel(exact.Samples)], Danger: true));
        }
        else if (chain is not null && chain.ClipStep == index && live.Clips.Count == 0)
        {
            if (chain.Running && chain.Clipped > 0)
            {
                chips.Add(new SignalPathChip(this._localizer["signalPath.clipAbout", this._formats.CompactNumberLabel(chain.Clipped.Value)], Danger: true));
            }
            else if (chain.Running && chain.Clipped is null)
            {
                chips.Add(new SignalPathChip(this._localizer["signalPath.clipUnknown"]));
            }
            else
            {
                chips.Add(new SignalPathChip(this._localizer["signalPath.clip", "0"]));
            }
        }
    }

    /// <summary>
    /// Adds the values of the player to the device: its buffer, when its rate is known, and its underruns
    /// </summary>
    /// <param name="playback">The playback of the player</param>
    /// <param name="chips">The chips of the device</param>
    /// <param name="details">The details of the device</param>
    private void AddPlayerValues(PlaybackPresence playback, List<SignalPathChip> chips, List<SignalPathFact> details)
    {
        uint rate = 0;
        if (playback.OutputFormat is AudioFormat.Pcm pcm)
        {
            rate = pcm.SampleRateHz;
        }
        else if (playback.OutputFormat is AudioFormat.Dsd dsd)
        {
            rate = dsd.BitRateHz;
        }
        else if (playback.OutputFormat is AudioFormat.Opus opus)
        {
            rate = opus.SampleRateHz;
        }
        if (rate > 0 && playback.BufferCapacityUnits is not null)
        {
            double held = playback.BufferedUnits.Value * 1000.0 / rate;
            double capacity = playback.BufferCapacityUnits.Value.Value * 1000.0 / rate;
            chips.Add(new SignalPathChip(this._localizer["signalPath.bufferChip", this.Seconds(held)]));
            details.Add(new SignalPathFact(this._localizer["signalPath.buffer"], this._localizer["signalPath.held", this.Seconds(held), this.Seconds(capacity)]));
        }
        chips.Add(new SignalPathChip(this._localizer["signalPath.underruns", this._formats.NumberLabel(playback.Underruns)], Danger: playback.Underruns > 0));
    }

    /// <summary>
    /// The heading of the chain of SoX: its engine, its live state and its latency, with its steps under it
    /// </summary>
    /// <param name="path">The path</param>
    /// <param name="steps">The rows of the steps of the chain</param>
    /// <returns>The heading</returns>
    private SignalPathRow ChainRow(SignalPathPresence path, List<SignalPathRow> steps)
    {
        List<SignalPathChip> chips = new List<SignalPathChip>();
        ChainLive? chain = path.Live?.Chain;
        if (chain is not null)
        {
            chips.Add(new SignalPathChip(chain.Running ? this._localizer["signalPath.running"] : this._localizer["signalPath.finished"], Pulse: chain.Running));
            if (chain.Speed is not null)
                chips.Add(new SignalPathChip(this._localizer["signalPath.speed", this._formats.NumberLabel(chain.Speed.Value, chain.Speed.Value < 10 ? 1 : 0)]));
        }

        List<SignalPathFact> details = new List<SignalPathFact>();
        LatencyPresence? latency = path.Latency;
        if (latency is not null)
        {
            string value = this._localizer["signalPath.latencyValue", this._formats.NumberLabel(latency.Milliseconds, 1), this._formats.NumberLabel(latency.Samples), this._formats.RateLabel(latency.RateHz)];
            details.Add(new SignalPathFact(this._localizer["signalPath.latency"], value));
        }

        return new SignalPathRow(
            SignalPathRow.CHAIN_KEY,
            $"{this._localizer["signalPath.sox"]} · {this.EngineName(path.Engine)}",
            string.Empty,
            chips,
            details,
            CommandLine.Posix(path.Steps[path.Chain.End - 1].Command),
            false,
            steps);
    }

    /// <summary>
    /// The format at the source and at the player
    /// </summary>
    /// <param name="path">The signal path</param>
    /// <param name="label">Writes a format after the name of its container or of its signal</param>
    /// <returns>The two formats; null without a source or a transport</returns>
    private static SignalRoute? Route(SignalPathPresence path, Func<string, StepFormat, string> label)
    {
        SignalStep? source = path.Steps.FirstOrDefault(step => step.Kind == StepKind.Source);
        SignalStep? transport = path.Steps.FirstOrDefault(step => step.Kind == StepKind.Transport);
        if (source is null || transport is null)
            return null;

        return new SignalRoute(label(Text(source.Params["container"], string.Empty).ToUpperInvariant(), source.Output), label(Carried(transport.Output), transport.Output));
    }

    /// <summary>
    /// The name, the one-line fact and the parameters of a step
    /// </summary>
    /// <param name="step">The step</param>
    /// <param name="previous">The step before it, or <see langword="null"/> for the first</param>
    /// <returns>The description, without the live values</returns>
    private StepDescription DescribeStep(SignalStep step, SignalStep? previous)
    {
        JsonObject parameters = step.Params;
        switch (step.Kind)
        {
            case StepKind.Source:
                return new StepDescription(
                    this._localizer["signalPath.source"],
                    string.Join(" · ", [Text(parameters["container"]).ToUpperInvariant(), .. this.FormatParts(step.Output, true)]),
                    [new SignalPathFact(this._localizer["signalPath.container"], Text(parameters["container"]))]);
            case StepKind.Decode:
                return new StepDescription(this._localizer["signalPath.decode"], string.Join(" · ", this.FormatParts(step.Output, false)), []);
            case StepKind.Resample:
                return this.DescribeResample(parameters, previous);
            case StepKind.Headroom:
                string headroom = this.SignedDb(ParseNumber(parameters["gain_db"]), 1);
                if (parameters["automatic"]?.GetValueKind() == JsonValueKind.True)
                    headroom = $"{headroom} · {this._localizer["signalPath.auto"]}";
                return new StepDescription(this._localizer["signalPath.headroom"], headroom, []);
            case StepKind.Equalizer:
                return this.DescribeEqualizer(parameters);
            case StepKind.Fir:
                return this.DescribeFir(parameters);
            case StepKind.Gain:
                return new StepDescription(
                    this.Named(parameters, this._localizer["elements.names.gain"]),
                    $"{this.SignedDb(ParseNumber(parameters["gain_db"]), 1)} · {this.Channels(parameters["channels"])}",
                    []);
            case StepKind.Delay:
                return new StepDescription(
                    this.Named(parameters, this._localizer["elements.names.delay"]),
                    $"{this.NumberText(parameters["delay_ms"], 3)} ms · {this.Channels(parameters["channels"])}",
                    []);
            case StepKind.Crossfeed:
                return this.DescribeCrossfeed(parameters);
            case StepKind.Align:
                string delays = parameters["delays"] is JsonArray values ? string.Join(" · ", values.Select(delay => Text(delay))) : "—";
                return new StepDescription(this._localizer["signalPath.align"], delays, []);
            case StepKind.Pad:
                return new StepDescription(this._localizer["signalPath.pad"], this._localizer["signalPath.samples", this.NumberText(parameters["tail_samples"], 0)], []);
            case StepKind.Dither:
                return this.DescribeDither(parameters);
            case StepKind.Write:
                return this.DescribeWrite(parameters, step.Output);
            case StepKind.Modulate:
                return this.DescribeModulate(parameters, step.Output);
            case StepKind.Encode:
                return new StepDescription(
                    this._localizer["signalPath.encode"],
                    string.Join(" · ", ["Opus", .. this.FormatParts(step.Output, false), "VBR"]),
                    [new SignalPathFact(this._localizer["signalPath.complexity"], Text(parameters["complexity"]))]);
            case StepKind.Transport:
                return new StepDescription(
                    this._localizer["signalPath.transport"],
                    string.Join(" · ", [Carried(step.Output), .. this.FormatParts(step.Output, false)]),
                    []);
            case StepKind.Device:
                return this.DescribeDevice(parameters);
            case StepKind.Volume:
                return this.DescribeVolume(parameters);
            default:
                // An element without a description of its own: its title, then its output
                return new StepDescription(this.PlainTitle(step), string.Join(" · ", this.FormatParts(step.Output, false)), []);
        }
    }

    /// <summary>
    /// The resampler: the rate it converts from and to, its quality and its phase
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <param name="previous">The step before it, or <see langword="null"/> for the first</param>
    /// <returns>The description</returns>
    private StepDescription DescribeResample(JsonObject parameters, SignalStep? previous)
    {
        string from = "—";
        if (previous is not null)
            from = this._formats.RateLabel(previous.Output is StepFormat.Dsd dsd ? dsd.BitRateHz : ((StepFormat.Pcm)previous.Output).SampleRateHz);
        string to = this._formats.RateLabel((uint)(ParseNumber(parameters["rate_hz"]) ?? 0));
        return new StepDescription(
            this._localizer["signalPath.resample"],
            $"{from} → {to}",
            [
                new SignalPathFact(this._localizer["signalPath.quality"], this._formats.ResamplerQualityLabel(Text(parameters["quality"]))),
                new SignalPathFact(this._localizer["signalPath.phase"], this._formats.ResamplerPhaseLabel(Text(parameters["phase"]))),
            ]);
    }

    /// <summary>
    /// An EQ band: its shape, frequency, Q, gain and channels
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <returns>The description</returns>
    private StepDescription DescribeEqualizer(JsonObject parameters)
    {
        string shape = this._localizer.Labelled("elements.shapes.", Text(parameters["shape"]));
        string frequency = $"{this.NumberText(parameters["frequency_hz"], 1)} Hz";
        string q = this.NumberText(parameters["q"], 3);
        List<string> fact = [$"{shape} {frequency}", $"Q {q}"];
        List<SignalPathFact> details =
        [
            new SignalPathFact(this._localizer["signalPath.shape"], shape),
            new SignalPathFact(this._localizer["signalPath.frequency"], frequency),
            new SignalPathFact("Q", q),
        ];
        if (parameters.ContainsKey("gain_db"))
        {
            string gain = this.SignedDb(ParseNumber(parameters["gain_db"]), 1);
            fact.Add(gain);
            details.Add(new SignalPathFact(this._localizer["signalPath.gain"], gain));
        }
        details.Add(new SignalPathFact(this._localizer["signalPath.channels"], this.Channels(parameters["channels"])));
        return new StepDescription(this.Named(parameters, this._localizer["elements.names.eq"]), string.Join(" · ", fact), details);
    }

    /// <summary>
    /// A FIR convolution: its impulse, its length, its variant, its peak and its paths
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <returns>The description</returns>
    private StepDescription DescribeFir(JsonObject parameters)
    {
        string taps = this._localizer["signalPath.taps", this.NumberText(parameters["taps"], 0)];
        return new StepDescription(
            this.Named(parameters, this._localizer["elements.names.fir"]),
            $"{Text(parameters["impulse_name"])} · {taps}",
            [
                new SignalPathFact(this._localizer["signalPath.variant"], this._formats.RateLabel((uint)(ParseNumber(parameters["variant_rate_hz"]) ?? 0))),
                new SignalPathFact(this._localizer["signalPath.length"], taps),
                new SignalPathFact(this._localizer["signalPath.peakOffset"], this._localizer["signalPath.samples", this.NumberText(parameters["peak_offset_samples"], 0)]),
                new SignalPathFact(this._localizer["signalPath.routes"], this.NumberText(parameters["routes"], 0)),
            ]);
    }

    /// <summary>
    /// A crossfeed: its preset, its cutoff and its level
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <returns>The description</returns>
    private StepDescription DescribeCrossfeed(JsonObject parameters)
    {
        string preset = this._localizer.Labelled("elements.presets.", Text(parameters["preset"]));
        string cutoff = $"{this.NumberText(parameters["cutoff_hz"], 0)} Hz";
        double? feedDb = ParseNumber(parameters["feed_db"]);
        string feed = feedDb is not null && double.IsFinite(feedDb.Value) ? this.CrossfeedLabel(feedDb.Value) : "—";
        return new StepDescription(
            this.Named(parameters, this._localizer["elements.names.crossfeed"]),
            $"{preset} · {cutoff} · {feed}",
            [
                new SignalPathFact(this._localizer["signalPath.preset"], preset),
                new SignalPathFact(this._localizer["signalPath.cutoff"], cutoff),
                new SignalPathFact(this._localizer["signalPath.level"], feed),
            ]);
    }

    /// <summary>
    /// The dither: the depth and the kind of noise
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <returns>The description</returns>
    private StepDescription DescribeDither(JsonObject parameters)
    {
        JsonObject? dither = parameters["dither"] as JsonObject;
        string kind;
        switch (Text(dither?["kind"], string.Empty))
        {
            case "noise_shaping":
                kind = this._localizer["signalPath.noiseShaping", Text(dither?["filter"], string.Empty)];
                break;
            case "sloped_tpdf":
                kind = this._localizer["signalPath.slopedTpdf"];
                break;
            case "tpdf":
                kind = "TPDF";
                break;
            default:
                kind = this._localizer["signalPath.none"];
                break;
        }
        return new StepDescription(this._localizer["signalPath.dither"], $"{this._localizer["formats.bits", this.NumberText(parameters["bits"], 0)]} · {kind}", []);
    }

    /// <summary>
    /// The write of the output of SoX: whole bytes, so a depth that is not one travels in the integers that hold it
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <param name="output">The format written</param>
    /// <returns>The description</returns>
    private StepDescription DescribeWrite(JsonObject parameters, StepFormat output)
    {
        double? bits = ParseNumber(parameters["bits"]);
        List<string> fact = [Carried(output)];
        if (output is StepFormat.Pcm pcm && bits is not null && bits != pcm.Bits)
        {
            fact.Add(this._formats.RateLabel(pcm.SampleRateHz));
            fact.Add(this._localizer["formats.bitsInSlot", pcm.Bits, bits.Value]);
        }
        else
        {
            fact.AddRange(this.FormatParts(output, false));
        }
        return new StepDescription(this._localizer["signalPath.write"], string.Join(" · ", fact), []);
    }

    /// <summary>
    /// The DSD modulator: its kind or filter, its rate and its trellis
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <param name="output">The format modulated</param>
    /// <returns>The description</returns>
    private StepDescription DescribeModulate(JsonObject parameters, StepFormat output)
    {
        string modulator;
        if (Text(parameters["kind"], string.Empty) == "sdm_vulkan")
        {
            modulator = this._localizer["output.modulators.sdm_vulkan"];
        }
        else if (Text(parameters["filter"], string.Empty) == "default")
        {
            modulator = this._localizer["signalPath.defaultModulator"];
        }
        else
        {
            modulator = Text(parameters["filter"]);
        }

        List<SignalPathFact> details = new List<SignalPathFact>();
        if (parameters["trellis"] is JsonObject trellis)
            details.Add(new SignalPathFact(this._localizer["signalPath.trellis"], this._localizer["signalPath.trellisValue", Text(trellis["order"]), Text(trellis["paths"]), Text(trellis["latency"])]));

        uint rate = output is StepFormat.Dsd dsd ? dsd.BitRateHz : ((StepFormat.Pcm)output).SampleRateHz;
        return new StepDescription(this._localizer["signalPath.modulate"], $"{modulator} · {this._formats.RateLabel(rate)}", details);
    }

    /// <summary>
    /// The device of the player: its name or backend, its access, its sample format, its rate and its delay
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <returns>The description</returns>
    private StepDescription DescribeDevice(JsonObject parameters)
    {
        JsonObject? format = parameters["format"] as JsonObject;
        string? backend = parameters["backend"] is null ? null : this._formats.BackendLabel(parameters["backend"].Deserialize(ApiJsonContext.Default.OutputBackend)!);
        string access;
        switch (Text(parameters["access"], string.Empty))
        {
            case "exclusive":
                access = this._localizer["signalPath.exclusive"];
                break;
            case "shared":
                access = this._localizer["signalPath.shared"];
                break;
            default:
                access = "—";
                break;
        }

        List<SignalPathFact> details = [new SignalPathFact(this._localizer["signalPath.access"], access)];
        string sample = Text(format?["sample"], string.Empty);
        if (!string.IsNullOrEmpty(sample))
            details.Add(new SignalPathFact(this._localizer["signalPath.sampleFormat"], sample));
        double? hardwareRate = ParseNumber(format?["device_rate_hz"]);
        if (hardwareRate > 0)
            details.Add(new SignalPathFact(this._localizer["signalPath.hardwareRate"], this._formats.RateLabel((uint)hardwareRate.Value)));
        double? delay = ParseNumber(parameters["delay_us"]);
        details.Add(new SignalPathFact(this._localizer["signalPath.deviceDelay"], delay is null ? this._localizer["signalPath.undeclared"] : $"{this._formats.NumberLabel(delay.Value / 1000, 1)} ms"));

        // The standard output has "-" for a device: only the backend names it
        string name = Text(parameters["device"], string.Empty);
        return new StepDescription(this._localizer["signalPath.device"], Formats.JoinedParts(name == "-" ? null : name, backend), details);
    }

    /// <summary>
    /// The volume: its control, then the level of the device or of the player, and its silence
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <returns>The description</returns>
    private StepDescription DescribeVolume(JsonObject parameters)
    {
        JsonObject? device = parameters["device"] as JsonObject;
        bool hardware = Text(parameters["control"], string.Empty) == "hardware";
        bool hardwareSilence = hardware && parameters["player_silence"]?.GetValueKind() == JsonValueKind.True;
        string? silence = null;
        if (device?["muted"]?.GetValueKind() == JsonValueKind.True)
        {
            silence = this._localizer["signalPath.muted"];
        }
        else if (hardwareSilence)
        {
            silence = this._localizer["signalPath.playerSilence"];
        }

        List<string> fact = [this._localizer.Labelled("signalPath.volume.", Text(parameters["control"]))];
        string unit = Text(device?["unit"], string.Empty);
        if (unit == "decibels")
        {
            double? left = ParseNumber(device!["left_centi_db"]);
            double? right = ParseNumber(device["right_centi_db"]);
            fact.Add(left == right ? this.Centi(left) : $"L {this.Centi(left)} · R {this.Centi(right)}");
            if (silence is not null)
                fact.Add(silence);
        }
        else if (unit == "steps")
        {
            string left = Text(device!["left"]);
            string right = Text(device["right"]);
            fact.Add(left == right ? this._localizer["signalPath.volumeSteps", left, Text(device["minimum"]), Text(device["maximum"])] : $"L {left} · R {right}");
            if (silence is not null)
                fact.Add(silence);
        }
        else if (hardwareSilence)
        {
            fact.Add(this._localizer["signalPath.playerSilence"]);
        }
        else if (parameters["gain_db"]?.GetValueKind() == JsonValueKind.Number)
        {
            fact.Add(this.SignedDb(ParseNumber(parameters["gain_db"]), 1));
        }
        else if (!hardware && ParseNumber(parameters["left_q16_16"]) == 0 && ParseNumber(parameters["right_q16_16"]) == 0)
        {
            fact.Add(this._localizer["signalPath.muted"]);
        }
        else if (this.UnknownVolume is string unknown)
        {
            fact.Add(unknown);
        }
        return new StepDescription(this._localizer["signalPath.volumeStep"], string.Join(" · ", fact), []);
    }

    /// <summary>
    /// The rate, the sample and, when asked, the channels of a format
    /// </summary>
    /// <param name="format">The format</param>
    /// <param name="withChannels">The channel count is added</param>
    /// <returns>The parts of the description</returns>
    private List<string> FormatParts(StepFormat format, bool withChannels)
    {
        List<string> parts = new List<string>();
        ushort channels = 0;
        if (format is StepFormat.Dsd dsd)
        {
            parts.Add(this._formats.RateLabel(dsd.BitRateHz));
            parts.Add(this._localizer["formats.megahertz", this._formats.NumberLabel(dsd.BitRateHz / 1e6, 1)]);
            channels = dsd.Channels;
        }
        else if (format is StepFormat.Pcm pcm)
        {
            parts.Add(this._formats.RateLabel(pcm.SampleRateHz));
            if (pcm.SampleType == PcmSampleType.Float)
            {
                parts.Add(this._localizer["formats.float", pcm.Bits]);
            }
            else if (pcm.Bits > 0)
            {
                parts.Add(this._localizer["formats.bits", pcm.Bits]);
            }
            channels = pcm.Channels;
        }
        else if (format is StepFormat.Opus opus)
        {
            parts.Add(this._formats.RateLabel(opus.SampleRateHz));
            parts.Add(this._localizer["formats.kbps", opus.BitrateKbps]);
            channels = opus.Channels;
        }
        if (withChannels)
            parts.Add(this._localizer["signalPath.channelCount", channels]);
        return parts;
    }

    /// <summary>
    /// A JSON number with at most <paramref name="digits"/> decimals; any other value as text
    /// </summary>
    /// <param name="node">The value</param>
    /// <param name="digits">The most decimals</param>
    /// <returns>The text</returns>
    private string NumberText(JsonNode? node, int digits)
    {
        if (node is JsonValue value && value.GetValueKind() == JsonValueKind.Number)
            return this._formats.NumberLabel(value.GetValue<double>(), digits);
        return Text(node);
    }

    /// <summary>
    /// A level in dB with its sign, or a dash for a value that is not a finite number
    /// </summary>
    /// <param name="db">The level</param>
    /// <param name="digits">The decimals</param>
    /// <returns>The text</returns>
    private string SignedDb(double? db, int digits)
    {
        if (db is null || !double.IsFinite(db.Value))
            return "—";
        return this.SignedLabel(db.Value, digits);
    }

    /// <summary>
    /// A level in hundredths of a dB
    /// </summary>
    /// <param name="centi">The level; null for silence</param>
    /// <returns>The text</returns>
    private string Centi(double? centi)
    {
        return centi is null ? "−∞ dB" : this.SignedDb(centi.Value / 100, 2);
    }

    /// <summary>
    /// A duration in seconds
    /// </summary>
    /// <param name="milliseconds">The duration in milliseconds</param>
    /// <returns>The text</returns>
    private string Seconds(double milliseconds)
    {
        return $"{this._formats.NumberLabel(milliseconds / 1000, 1)} s";
    }

    /// <summary>
    /// The channels an element applies to
    /// </summary>
    /// <param name="node">The channels: <c>all</c> or a list</param>
    /// <returns>The text</returns>
    private string Channels(JsonNode? node)
    {
        if (node is JsonValue value && value.GetValueKind() == JsonValueKind.String && value.GetValue<string>() == "all")
            return this._localizer["signalPath.allChannels"];
        if (node is not JsonArray channels)
            return "—";

        List<string> names = new List<string>(channels.Count);
        foreach (JsonNode? channel in channels)
        {
            double? number = ParseNumber(channel);
            if (number == 1)
            {
                names.Add("L");
            }
            else if (number == 2)
            {
                names.Add("R");
            }
            else
            {
                names.Add(Text(channel));
            }
        }
        return string.Join(", ", names);
    }

    /// <summary>
    /// The kind of signal a format carries
    /// </summary>
    /// <param name="format">The format</param>
    /// <returns>The kind</returns>
    private static string Carried(StepFormat format)
    {
        return format switch
        {
            StepFormat.Dsd => "DSD",
            StepFormat.Opus => "Opus",
            _ => "PCM",
        };
    }

    /// <summary>
    /// A JSON value as text: a string as it is, anything else as JSON; <paramref name="missing"/> for none
    /// </summary>
    /// <param name="node">The value</param>
    /// <param name="missing">The text of an absent value</param>
    /// <returns>The text</returns>
    private static string Text(JsonNode? node, string missing = "—")
    {
        if (node is null)
            return missing;
        if (node is JsonValue value && value.GetValueKind() == JsonValueKind.String)
            return value.GetValue<string>();
        return node.ToJsonString();
    }

    /// <summary>
    /// A JSON number, or a string that holds one
    /// </summary>
    /// <param name="node">The value</param>
    /// <returns>The number, or <see langword="null"/></returns>
    private static double? ParseNumber(JsonNode? node)
    {
        if (node is not JsonValue value)
            return null;

        JsonValueKind kind = value.GetValueKind();
        if (kind == JsonValueKind.Number)
            return value.GetValue<double>();
        if (kind == JsonValueKind.String && double.TryParse(value.GetValue<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            return parsed;
        return null;
    }

    /// <summary>
    /// The title of an element: the name of its kind, with its own name when it has one
    /// </summary>
    /// <param name="parameters">The parameters of the step</param>
    /// <param name="kindName">The name of the kind</param>
    /// <returns>The name</returns>
    private string Named(JsonObject parameters, string kindName)
    {
        JsonNode? node = parameters["name"];
        if (node is JsonValue value && value.GetValueKind() == JsonValueKind.String)
        {
            string name = value.GetValue<string>();
            if (!string.IsNullOrEmpty(name))
                return this.ElementTitle(kindName, name);
        }
        return kindName;
    }

    #endregion

    #region Properties

    /// <summary>
    /// What the volume shows in place of a level nobody declares; null for nothing
    /// </summary>
    protected virtual string? UnknownVolume => null;

    #endregion

    #region Nested classes

    /// <summary>
    /// What a step is, before its live values
    /// </summary>
    /// <param name="Title">The name of the step</param>
    /// <param name="Fact">The one-line fact of the step</param>
    /// <param name="Details">The parameters and measurements shown on demand</param>
    private sealed record StepDescription(string Title, string Fact, List<SignalPathFact> Details);

    #endregion
}
