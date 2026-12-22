# Artemis Squeeze Momentum for NinjaTrader 8

A C# port of [a_jabbaroff’s TradingView indicator](https://www.tradingview.com/script/f1frgIl2-Artemis-Squeeze-Momentum/) with two ways to consume the same calculations. The chart indicator renders momentum, compression, divergence and trend signals. The data indicator exposes typed snapshots to C# strategies without drawing anything or placing orders.

**Verification status** — The standalone engine passes synthetic tests against a separate Python implementation. Native NinjaTrader compilation, chart rendering and TradingView equivalence remain unverified.

[Installation](INSTALL.md) · [Strategy example](docs/SQZ.md#strategy-access) · [Output dictionary](docs/SQZ.md#output-dictionary) · [Platform test plan](docs/VALIDATION.md)

## Engineering decisions

|Where to look|Problem and approach|
|---|---|
|[Calculation engine](src/Core/ArtemisEngine.cs)|Repeated ticks can advance a rolling indicator more than once per bar. The engine recomputes each preview from the previous committed state.|
|[Timeframe handling](src/Core/ArtemisFeed.cs)|Four timeframe readings must reflect what was available when the primary bar updated. Each bar retains its sampled values through confirmation.|
|[Strategy adapter](src/NonVisual/ArtemisSqueezeData.cs)|A zero can mean neutral or unavailable. Validity flags distinguish those cases. A 256-bar buffer bounds memory use.|
|[Chart adapter](src/Visual/ArtemisSqueeze.cs)|SharpDX draws the visible bars and dashboards. Both adapters are generated from [shared templates](tools/sqz) to keep their settings and update logic consistent.|

One timing difference remains especially important. NinjaTrader processes the historical primary bar first when timestamps coincide. A higher-timeframe signal can therefore appear one primary bar later than on TradingView.

## Reproduce the tests

From the repository root, use Python 3, Mono and the mcs compiler in a POSIX shell. No market data subscription is required.

```sh
sh tests/SQZ/test.sh
```

The [Python checker](tests/SQZ/parity.py) generates a deterministic 4,096-bar dataset and compares 33 fields under two configurations. The [C# tests](tests/SQZ/EngineTests.cs) also exercise tick rollback, missing volume, flat prices, reopened candles and all six timeframe presets.

|Configuration|Field comparisons|Mismatches|Largest absolute error|
|---|---:|---:|---:|
|Defaults|135,168|0|7.35 × 10⁻¹²|
|Alternate settings|135,168|0|1.39 × 10⁻¹¹|

These results measure agreement between two implementations on synthetic inputs. Both could share an interpretation error. The next validation step is to compare timestamped outputs on matched platform data.

## Review and attribution

Codex assisted with implementation and tests. A separate AI review caught a case where a tiny floating-point residual could turn centered momentum into a weak bullish reading. Signal comparisons now follow Pine’s nine-decimal comparison rule, with regression tests for near ties.

The original Pine v6 indicator is © a_jabbaroff, version 1.4.0. The C# translation and accompanying source are available under the [Mozilla Public License 2.0](LICENSE). The original Pine file is excluded.
