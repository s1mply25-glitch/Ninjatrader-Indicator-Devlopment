# Output contract and test protocol

## Proposed public values

These are conventions for the future ports. Exact names and signal definitions depend on the original files. No output is implemented yet.

|Kind|Meaning|Startup, missing or invalid|
|---|---|---|
|Direction|Integer 1 positive, −1 negative, 0 neutral. Define the underlying condition for each series.|0|
|Event|Directional value only on the update or bar where the source event becomes known. Document duration and reset.|0|
|State|Direction that persists while its source condition holds. Keep non-directional categories such as compression tier in a separate documented code list.|0 with validity false|
|Measurement|Finite original units such as oscillator points, score, price or quantity. Keep magnitude separate from direction.|0.0 with validity false|
|Valid per output|1 when usable, 0 otherwise. A genuine neutral or zero can be valid.|0|
|Status per output|0 initializing, 1 insufficient history, 2 required input unavailable, 3 invalid calculation, 4 usable|Use the applicable code|
|Confirmed where relevant|1 when final under the original timing rules, 0 when provisional or unavailable|0|

Initialize fields before first use. Never index a bar that does not exist. On every update assign safe defaults before any early exit, then publish each valid result independently. Before a bar exists use initialized scalar defaults and guard series access. Check every required series for sufficient history, timestamp alignment and finite inputs. Guard zero denominators, overflow and non-finite results. Honor any explicit source fallback internally. Keep internal missing values distinct from public zeros so a placeholder cannot contaminate a rolling average. Test recovery and prevent stale signals. For conflicting directions preserve separate events and document precedence from source before combining.

For each exported series record name, type, units, range, exact Pine expression or line reference, direction mapping, event duration, reset, first valid bar, invalid behavior, associated flags, update cadence and whether history can change. Also inventory input types, ranges, defaults, grouping, alert conditions, chart placement, styles, offsets, color rules and object lifetimes.

## Reproducible checks for every ID

1. **Freeze inputs.** Record source and port hashes, NT8 build, provider, symbols, rollover adjustments, session template, time zone, chart type, intervals, history start, date range, settings and calculation mode. Capture authorized TradingView exports and screenshots. If internal values require instrumentation, use a separate permitted copy. Compare underlying OHLCV and secondary bars first. Normalize timestamps to UTC accounting for bar-open versus bar-close labels. Record unmatched bars and downstream effects separately.
2. **Create cases.** Use defaults and at least one non-default preset, with at least 1,000 comparable bars after warm-up per preset as an initial target. Extend until each signal type and tracker boundary is exercised. Include startup through first valid value, flat prices, zero volume, missing input, invalid arithmetic, session breaks, secondary lag, reload and recovery. Synthetic edge tests alone cannot establish TradingView parity.
3. **Build and consume.** Compile in the NinjaScript Editor on the recorded Windows NT8 build. Save logs. Use a no-order test strategy to read every output without adding a chart indicator. Verify [Update()](https://ninjatrader.com/support/helpGuides/nt8/update.htm) behavior for public values, hosted series registration and [BarsInProgress](https://ninjatrader.com/support/helpGuides/nt8/barsinprogress.htm) ordering. Test two instances with different settings for interference.
4. **Compare history.** Join by instrument, interval and timestamp. Require exact flags, categories, directions, counts and event bars. Proposed continuous tolerance is absolute error ≤ 1e-8 + 1e-6 × |reference| using unrounded data. Require exact tick-rounded levels and discrete quantities. Record export precision, first mismatch, maximum error, total mismatches and missing rows. Never relax tolerance silently.
5. **Compare visuals.** Capture both platforms at matching settings and scale. Check each plot, color transition, marker anchor, label, offset, dashboard, alert and cleanup after reload. Inspect the non-visual version for zero plots, drawings, panels, coloring and UI alerts. Compare both versions’ calculations on the same inputs.
6. Apply the [manual-specific tests](REFERENCES.md). **Observe time.** Review Pine [execution](https://www.tradingview.com/pine-script-docs/language/execution-model/) and [repainting](https://www.tradingview.com/pine-script-docs/concepts/repainting/) against NT8 [Calculate](https://ninjatrader.com/support/helpGuides/nt8/calculate.htm). Ordinary historical bars lack the original tick path. Run Playback separately from a simultaneous real-time, no-order observation. Capture at least one full session of each and extend for missing events. Compare intrabar changes, close, next bar, higher-timeframe rollover and post-reload history. Log the drawn pivot bar separately from the later confirmation bar. Never backdate a strategy event. Preserve and label original repainting, including any historical-only lookahead.
7. **Report.** Save inputs, expected and observed outputs, screenshots, build log, run metadata, discrepancy explanations and untested cases. Record independent results in the tracker. If feeds or live observations are unavailable, leave the relevant checks open.
