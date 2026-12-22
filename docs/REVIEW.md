# Source review and decisions awaiting approval

The six linked TradingView pages match the requested titles and authors. Each displays **Open-source script** and a Source code tab. The observations below come from descriptions and release notes. None is a code audit. The initial GitHub commit contains only README.md. No exact source revision, header or imported library has been inspected. Complexity reflects the described behavior and may change.

## Source and license checklist

[TradingView publishing documentation](https://www.tradingview.com/pine-script-docs/writing/publishing/) specifies [MPL 2.0](https://www.mozilla.org/en-US/MPL/2.0/) by default unless the source specifies another license. This is the provisional status for **each** entry. Adaptive RSI also mentions MPL 2.0 and upstream work in its description. A listing badge alone cannot establish the exact terms.

For each ID archive an authorized untouched export locally. Record URL, author, publication revision, retrieval date, Pine version, filename, SHA-256, license text, credits, imported library versions and their terms. Resolve any missing or conflicting rights before porting. Preserve notices and identify changes. If MPL applies, keep covered modified files under MPL when distributing, provide the license or access to it, and tell executable recipients where to obtain the corresponding covered source. Review which translated files are covered before sharing. [TradingView publication rules](https://www.tradingview.com/support/solutions/43000590599-script-publishing-rules/) additionally govern republication there. No blanket license is assigned to the project.

## Recommended order and open questions

### 1 · [Volume Divergence Scanner](https://www.tradingview.com/script/PM4Iopoz-Volume-Divergence-Scanner/) · vms_raccoon · Moderate

A single volume stream, RSI, event pairing and spacing make this a useful first test of persistent state. The August 12 release reorganized inputs. Which revision should be frozen? Which market and volume type should anchor the comparison? Should strategies receive separate spike and divergence events as well as combined signals?

### 2 · [WiselyWealth Tri-Momentum Divergence & Risk Suite](https://www.tradingview.com/script/BYhrSKT3-WiselyWealth-Tri-Momentum-Divergence-Risk-Suite/) · TaninWiselyWealth · High

Adds confirmed pivots, votes from RSI, MACD histogram and Williams %R, ATR levels and sizing. Which capital, currency, instrument multiplier and quantity increment should be used for reference tests? Should the strategy receive individual votes and price levels as well as the final direction? Preserve the source sizing formula and flag any unit mismatch. Sizing is informational only.

### 3 · [Artemis Adaptive RSI](https://www.tradingview.com/script/QJzSNz0S-Artemis-Adaptive-RSI/) · a_jabbaroff · Very high

The described 60-candidate optimizer, filtering and regime changes require a long, reproducible history. Verify when returns become knowable and how ties resolve. Which start date and optimizer presets should anchor comparisons? Are selected parameters, thresholds and regime codes needed alongside RSI and triggers? Check credits to Adaptive Modern RSI [GBB].

### 4 · [SMT Divergence Oscillator](https://www.tradingview.com/script/dpLQ4XvF-SMT-Divergence-Oscillator-josseliani/) · josseliani · Very high

Introduces synchronization, inversion and adaptive bands. Default synthetic USD uses six currency feeds. Which provider and NT8 symbols map to each leg and custom comparison? Which session gaps should the test capture? If a leg is unavailable, show an unavailable state and document the gap. Never substitute a dollar-index feed silently.

### 5 · [Artemis Squeeze Momentum](https://www.tradingview.com/script/f1frgIl2-Artemis-Squeeze-Momentum/) · a_jabbaroff · Very high

Combines three compression tiers, flux, release, divergence, trend score and four timeframe readings. Reuse timing tests from the oscillator. Is the listed v1.4.0 update the target? Which timeframe combinations and themes should be captured? Should developing and confirmed higher-timeframe values be exposed separately?

### 6 · [SMT Sniper Entry Engine](https://www.tradingview.com/script/JsUS8DhM-SMT-Sniper-Entry-Engine-trade-w-samet/) · tradewsamet · Very high

Combines cross-market sweeps, reclaim, scores, staged confirmation and cooldowns. Which paired contracts, rollover settings and sessions are representative? Should pending, expired and rejected candidates be accessible separately from final UP/DOWN events? Is the July 20 update with ATR target and stop boxes the desired revision? Boxes are drawings only.

## Shared decisions and limitations

- Owner decision, 2026-12-22, all six indicators — personal use only. Preserve notices and review source terms. No distribution planned.
- Target the latest stable NinjaTrader 8 Desktop release. The [official notes](https://ninjatrader.com/support/helpGuides/nt8/8_1_9.htm) list 8.1.9.3 as of this review. Check again before building and record the actual version in each test report.
- Confirm data provider, instruments, contract months, time zone, trading hours, chart types and baseline periods. Prefer the latest accessible revisions at intake unless a specific historical revision is required. Freeze each before comparison.
- Confirm the proposed output conventions and tolerances in [Validation](VALIDATION.md). Which alert channels and dashboard placements are essential? Assume full feature coverage until a specific exception is agreed.
- See the [manual review](REFERENCES.md). NinjaScript sections reviewed. The Pine PDF still requires a smaller copy or accessible link for page-level review.
- NT8 [AddDataSeries](https://ninjatrader.com/support/helpGuides/nt8/adddataseries.htm) warns against runtime-dependent series arguments and requires matching series registration in hosts where applicable. Verify selectable symbols and intervals in a prototype after approval. Fixed configurations would require explicit agreement if they restrict original settings.
- Track decisions here with date, affected IDs, evidence, alternatives, owner decision and test impact. No approximation or feature removal has been approved.
