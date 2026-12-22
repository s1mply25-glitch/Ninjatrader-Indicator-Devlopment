# Artemis Squeeze Momentum • SQZ

## Source record

Pine v6, version 1.4.0, © a_jabbaroff. [Publication](https://www.tradingview.com/script/f1frgIl2-Artemis-Squeeze-Momentum/). No Pine imports. [Mozilla Public License 2.0](https://mozilla.org/MPL/2.0/). The source credits LazyBear's squeeze momentum, John Carter's TTM Squeeze methodology and EliCobra's broader work. The C# files are modified translations for NinjaTrader 8 Desktop. Preserve notices.


## Port decisions

- Keep the calculations independent of the chart. Two adapters feed one engine design. A separate engine instance handles each requested timeframe. Only primary bars advance divergence anchors and the dashboard record.
- On a developing bar always recompute from the prior committed state. Confirm a live bar on the first update of the next bar in tick mode, including the close-only divergence logic. Never treat that later confirmation as known before it arrived.
- The source has independent regular and hidden anchors. A passing divergence consumes its anchor even if the corresponding display toggle is off. Preserve this and the source's separate alert conditions.
- Use zero with validity metadata at the public boundary. Do not insert placeholder zeros into rolling calculations. Invalid OHLC breaks the calculation run. Missing volume follows Pine's permissive volume gate. Keep the source's sample standard deviation and sorted multipliers.

## Strategy access

Use **ArtemisSqueezeData** for a strategy. It registers data but has no plots, rendering, alerts, bar coloring or chart interactions. The visual version **ArtemisSqueeze** has the same snapshot API. These are copies of a C# struct named `ArtemisPort.Reading`, comparable to a Python record with named fields. Modifying your copy leaves the indicator's state unchanged.

Read once from the strategy's primary OnBarUpdate after indicator initialization. The following snippets illustrate where the pieces belong in an existing no-order test harness. They depend on NinjaTrader's generated factory signature, which still requires native compilation.

```csharp
// Fields on the strategy
private NinjaTrader.NinjaScript.Indicators.ArtemisSqueezeData sqz;
private int seen = -1;

// In the existing OnStateChange method
if (State == State.Configure)
{
    AddDataSeries(BarsPeriodType.Minute, 1);
    AddDataSeries(BarsPeriodType.Minute, 5);
    AddDataSeries(BarsPeriodType.Minute, 15);
    AddDataSeries(BarsPeriodType.Minute, 60);
    AddDataSeries(BarsPeriodType.Minute, 240);
    AddDataSeries(BarsPeriodType.Day, 1);
    AddDataSeries(BarsPeriodType.Week, 1);
}
else if (State == State.DataLoaded)
{
    sqz = ArtemisSqueezeData(
        20, 3, 30, false,                       // momentum, signal, flux, HA
        true, 3, 5.0, 0.5, 0.75, 1.0,          // release and tiers
        40, true, 20,                           // threshold and volume
        25, true, true, false, 10.0, 0.3, true, // divergence and filter
        true, 14, 25.0, 20.0, false, "Swing");   // regime and timeframe preset
}

// In OnBarUpdate
if (BarsInProgress != 0 || sqz == null) return;
var r = sqz.LastConfirmed;
if (!r.HasBar || !r.Confirmed || r.Index == seen) return;
seen = r.Index;
if (r.TradeValid && r.Trade != 0)
    Print("Bar " + r.Index + " direction " + r.Trade + " momentum " + r.Mom);
```

Use the normal NT8 strategy namespaces, including NinjaTrader.Data. Use a single primary chart with the seven additional series registered as shown. If an existing host has other series, verify their mapping in NT8 before use. Keep the host's Calculate mode consistent with the indicator. The parent controls update cadence. No automatic orders are included.

- `Latest` is the latest processed primary bar and can be provisional. `LastConfirmed` is the most recent finalized primary snapshot. In live OnEachTick processing, bar N is finalized on the first primary update of bar N+1. A session's last bar can remain provisional until the next tick. In ordinary historical processing or OnBarClose, the current bar is treated as closed. A reopened last historical bar invalidates its confirmed snapshot.
- `ReadBar(0)` reads the latest bar and `ReadBar(1)` the previous bar. The lookback is 0–255. Out-of-range, missing and pre-load requests return a zero-initialized record with HasBar false. Check this before using any fields. The fixed buffer keeps strategy memory independent of chart length.
- In tick mode, a confirmed primary value can include developing higher-timeframe inputs. Inspect each frame separately. Log Index and process each confirmed event only once. The event fields are bar values and may be read repeatedly.

## Output dictionary

Directional outputs use 1 for bullish or upward, −1 for bearish or downward, 0 for neutral or unavailable. Other integer fields are explicitly categorical, counts or indices. Invalid numbers are exposed as zero, flags as false. Use the associated flags to distinguish missing data from genuine zeros. For processed bars, absent anchor indices use −1. Skip the entire record when HasBar is false. Validity is grouped by shared calculation, with no numeric status enum.

|Fields|Meaning and validity|
|---|---|
|HasBar, Index, Confirmed, PriceValid|Snapshot present, absolute primary index starting at zero, primary closed, acceptable price input. A price failure resets the next calculation run.|
|Mom, MomValid|Regression endpoint in normalized momentum points. First possible value after 2 × MomLen − 1 bars with a usable channel.|
|Signal, SignalValid|Simple average of the last MomSigLen finite momentum readings. Can remain available across an invalid momentum point.|
|Flux, FluxValid|Wilder-smoothed directional pressure in percentage points. First possible after FluxLen + floor(FluxLen / 2) bars.|
|Overflow, OverflowValid|Signed excess beyond ±25, present only outside that interval.|
|Cross, CrossValid|Momentum through its signal, requiring both values on current and prior bars.|
|MomZero, FluxZero|Directional zero-crossing events requiring the respective valid current and prior values.|
|VolAvg, VolAvgValid, VolumeAvailable, VolumePass|SMA of finite volume in feed units, readiness of that average, positive current and average volume, then the effective gate. The gate passes when disabled, volume is unavailable, or volume is strictly above average.|
|Threshold, TradeValid, Trade|Active positive momentum threshold, readiness of cross and flux, and mean-reversion trigger. Buy requires an upward cross below −Threshold with negative flux. Sell reverses those tests. Both require VolumePass.|
|BiasValid, Bias, Strength, BiasChanged|Momentum and flux available, sign of momentum, 0 neutral / 1 weak / 2 strong, and entry into a non-neutral bias or strength. Momentum breaks disagreement ties.|
|SqueezeValid, Deviation, Atr, Tier|Sample deviation of closes and Wilder ATR in price units over MomLen. Tier is 0 none, 1 loose, 2 mid, 3 tight.|
|EnterLoose, EnterMid, EnterTight, Released|First bar entering each nested tier and exit from all compression. Multiple entries may occur together.|
|ReleaseSlope, SlopeValid, Prediction|Momentum minus its lookback value on release, valid only when both are available. Prediction requires enabled predictor and strict slope threshold breach.|
|DiValid, Plus, Minus, AdxValid, Adx|DMI readiness, positive and negative directional indices, ADX readiness and trend strength in index points. Raw indices remain available when regime classification is disabled.|
|RegimeValid, Regime, RegimeChanged|Enabled and ADX ready, source category (2 uptrend, −2 downtrend, 1 range, 0 transition), and state-change event. The first valid regime can differ from warm-up category 0.|
|ScoreValid, Score, ScoreTier, ScoreChanged|Momentum and flux ready, rounded 0–100 score, source category (−2 below 25, −1 from 25, 0 from 40, 1 from 60, 2 from 75) and category-change event. Pine uses a downward arrow at exactly 40 despite the neutral tier.|
|Regular, Hidden|Confirmed, filter-passing divergence events by direction, independent of drawing switches. Regular requires the sensitivity zone. Hidden uses every confirmed signal cross. Zero until a suitable earlier anchor exists.|
|RegularBar, RegularSignal, HiddenBar, HiddenSignal|Prior anchor index and signal-line height for the corresponding nonzero event.|
|LastDivBar, LastDivDirection, LastDivHidden|Most recent divergence enabled by DivRegOn or DivHidOn, its direction and hidden flag. The dashboard hides it after 50 bars. This is remembered state, not a fresh event.|
|Frame(i)|Preset slot 0 through 3. Label is its period. Eligible means at least the chart interval on a supported time chart. Valid requires both Mom and Flux. Closed identifies a confirmed sample. Bias and Strength follow primary rules. Invalid slots have zero values.|
|MtfReady, Alignment, JustAligned|All four readings valid, unanimous four-way direction and entry into alignment. Direct flips between unanimous directions are still aligned.|
|MtfDivergence, JustDiverged|Chart direction when at least three slots oppose it and entry into disagreement. Three valid votes suffice even if MtfReady is false.|

## Settings and chart behavior

All 66 inputs, defaults, bounds, source increments and choices are in [the input inventory](../tools/sqz/inputs.json). NT8 validates numeric ranges. Pine step sizes are guidance and are not enforced as increments. Duplicate display names have group-specific prefixes. The plot-free version exposes 26 relevant factory inputs in source order. Its 40 presentation and alert properties are inert, hidden, and excluded from strategy construction.

- Visual layers include the zero line, momentum and signal ribbon, flux and overflow, compression, release marker and direction, two confluence gauges, crossover dots, countertrend arrows, both divergence styles, price coloring, 13 themes, dashboard and four-frame table. Native graphics, fonts, hover descriptions and alert messages differ. Overlapping tables shift sideways when space allows. Enlarge a small pane if text clips. Divergences draw when their terminal bar is visible. No Pine drawing-object FIFO is imposed on historical markers.
- The 22 visual alert switches cover 24 conditions. Momentum alerts use zero crosses, swing alerts use signal crosses. Regular and hidden alerts each cover both directions. Alerts are local NT8 alerts on confirmed real-time bars with Alert1.wav. Multiple conditions can fire. Review enabled defaults before attaching.
- The six preset mappings are Scalp (1m, 5m, 15m, 1h), Intraday and Crypto (5m, 15m, 1h, 4h), Swing and Forex (15m, 1h, 4h, 1D), Position (1h, 4h, 1D, 1W). Lower periods are excluded. Equal primary intervals use the primary computation. Non-time charts have no MTF votes. Use ordinary time bars. Remove-last-bar chart types and custom synthetic bars are unverified.
- All seven fixed series load even with a hidden table because alerts and strategy fields depend on them. Only selected eligible secondary engines calculate. Short history can leave weekly or daily slots unready. Primary and secondary sessions, provider rollovers and TradingView session boundaries may differ. The most recently processed secondary value persists until another arrives. A valid reading does not establish feed freshness.
- TradingView uses request.security with lookahead off. NT8 processes a historical primary bar **before** secondary bars with identical timestamps. Consequently a higher-timeframe update may appear one primary bar later. No future bars are read to mask this. Live secondary updates are sampled as they arrive. Tick mode uses developing secondary values, so their Closed flag normally stays false in live data. They can change on reload. Tick Replay has multi-series limitations. Validate with Playback and separate live observation.

## Maintenance and verification

Use Python 3 to run `python3 tools/sqz/build.py` from the project root after changing adapter templates or the settings inventory. Core formulas are handwritten C# in src/Core. The generator keeps the lifecycle, parameter ordering and strategy API synchronized. A `struct` holds a value copy, so tick calculations start from the last committed values without cloning an entire series.

Run `sh tests/SQZ/test.sh` with Python 3, Mono and mcs available. MCS and MONO may override the executable paths. The test generates temporary data locally. The independent Python reference is a second translation of the formulas, not TradingView output.

- Defaults and a second configuration with HA, odd lengths, sorted multipliers, adaptive threshold, disabled volume gate and smart filtering each exercised 4,096 synthetic bars and 33 fields. Settings and random seed are in the tests. Additional checks cover repeated ticks, reopens, invalid prices, zero or missing volume, flat prices, snapshot isolation, frame selection, lower periods and all six presets. The alternate case produced no passing regular divergences. Confirm this path on real fixtures.
- Review changes include unique setting names, visible transparent Data Box plots, allocating the history ring only after data loads, preventing stale confirmation after reopening, and nine-decimal signal comparisons. The implementation uses nearest rounding with ties away from zero at comparison boundaries. The original explicit 1e−10 denominator guards remain. Exact ties, built-in DMI seeding and odd-length flux smoothing need native reference comparison.
- No actual NinjaTrader build, TradingView export comparison, visual inspection in NT8, hosted strategy test, Playback or real-time test has been performed. The local adapter compile check uses .NET Framework 4.8 reference assemblies, WPF and SharpDX with **stand-ins** for platform types. It cannot verify NinjaTrader APIs, cache generation or runtime behavior. Follow [VALIDATION.md](VALIDATION.md) before treating this as equivalent.

### Official references

[NT8 lifecycle](https://ninjatrader.com/support/helpGuides/nt8/onstatechange.htm) · [Static data series](https://ninjatrader.com/support/helpGuides/nt8/adddataseries.htm) · [Multi-series ordering](https://ninjatrader.com/support/helpGuides/nt8/multi-time_frame__instruments.htm) · [Update](https://ninjatrader.com/support/helpGuides/nt8/update.htm) · [Rendering](https://ninjatrader.com/support/helpGuides/nt8/onrender.htm) · [Data Box](https://ninjatrader.com/support/helpGuides/nt8/showtransparentplotsindatabox.htm) · [Alerts](https://ninjatrader.com/support/helpGuides/nt8/alert.htm) · [Property names](https://ninjatrader.com/support/helpGuides/nt8/displayattribute.htm) · [Pine float comparisons](https://www.tradingview.com/pine-script-docs/language/type-system/#float) · [Execution model](https://www.tradingview.com/pine-script-docs/language/execution-model/)

### Test record for the delivered sources

|Run|Bars|Field mismatches|Largest absolute numeric difference|Trades / predicted releases / regular / hidden|
|---|---:|---:|---:|---|
|Default synthetic|4,096|0 of 135,168|7.35 × 10⁻¹²|76 / 63 / 64 / 74|
|Alternate synthetic|4,096|0 of 135,168|1.39 × 10⁻¹¹|81 / 90 / 0 / 43|

The 33 fields and comparison tolerances are defined in [parity.py](../tests/SQZ/parity.py). A separate local simulation of the data adapter using stand-ins exercised 1,000 updates, early reads, the ring buffer bounds and delayed confirmation. The simulation does not exercise the NT8 scheduler. The independent review also identified the need for a centered-price regression case. The C# tests cover that case, tie handling and reopened candles. None of these checks establishes profitability or platform equivalence.
