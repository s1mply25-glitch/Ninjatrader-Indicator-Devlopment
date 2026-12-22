# Phase 1 tracker

Personal use only. Target the latest stable NinjaTrader 8 Desktop release. See [confirmed decisions](docs/REVIEW.md#shared-decisions-and-limitations).

Planning inventory complete for six public listings. [NinjaScript review](docs/REFERENCES.md) complete for planning. Pine PDF review pending due to the transfer limit. Owner approval pending. No Pine revision archived, code generated, NT8 build attempted or runtime behavior verified.

Each row requires its own source manifest, feature inventory, shared calculation code, visual and non-visual classes, output dictionary, fixtures and evidence report. The order below is provisional. Every row must pass the common criteria below **and** its specific checks. Detailed dependencies and questions are in [Review](docs/REVIEW.md).

|Order / ID|Objective|Additional dependency|Specific acceptance checks|
|---|---|---|---|
|1 VDS|Volume Divergence Scanner · combine spike and RSI events|Volume feed and settings revision|Match both event orders, final BUY/SELL bars, window and cooldown boundaries at limit and ±1 bar|
|2 TRI|WiselyWealth Tri-Momentum Divergence & Risk Suite · confirm votes and risk levels|Capital, units and rounding fixtures|Match all three votes, vote threshold, confirmation bars, ATR levels and capped quantity|
|3 ARSI|Artemis Adaptive RSI · reproduce rolling selection|Long history, warm-up and tie examples|Match candidate choices, threshold changes, regime transitions and divergence timing, including first eligible score|
|4 SMT-O|SMT Divergence Oscillator · compare synchronized markets|Pair, synthetic basket and session mappings|Match oscillator and signals for direct and synthetic comparisons, inverse mode if present, missing constituent and session gap|
|5 SQZ|Artemis Squeeze Momentum · reproduce compression and timeframe agreement|Timeframe mapping and dashboard references|Match each compression tier, release, flux, score, divergences and four timeframe states across rollovers|
|6 SMT-E|SMT Sniper Entry Engine · reproduce staged confirmation|Paired bars, confirmation settings and box revision|Match accepted, invalidated and expired sequences, cooldown and final signal timing, plus box levels if present|

### Progress by deliverable

— means unstarted. Listing means title, author and open status checked. Replace cells with dated evidence links or a failure explanation. V/N tracks the two variants independently.

|ID|Source|Core|Generated V/N|NT8 compile V/N|History|Visual / strategy checks|Replay|Real time|Equivalence|
|---|---|---|---|---|---|---|---|---|---|
|VDS|Listing|—|— / —|— / —|—|—|—|—|—|
|TRI|Listing|—|— / —|— / —|—|—|—|—|—|
|ARSI|Listing|—|— / —|— / —|—|—|—|—|—|
|SMT-O|Listing|—|— / —|— / —|—|—|—|—|—|
|SQZ|Listing|—|— / —|— / —|—|—|—|—|—|
|SMT-E|Listing|—|— / —|— / —|—|—|—|—|—|

### Common acceptance criteria

1. Resolve the manual review, owner approval and per-script source, rights and configuration questions. Map 100% of inputs, outputs, visuals and alerts to implementation and tests or explicitly recorded gaps.
2. Compile both classes together in the recorded NT8 build with zero errors. Review warnings. Verify defaults and settings after a reload.
3. Pass the [validation matrix](docs/VALIDATION.md) with zero undefined outputs, zero mismatched directional values or event timestamps and all continuous values within agreed tolerances. Both wrappers must agree on every comparison row.
4. Inspect every visual feature and verify zero non-visual chart effects. Record historical, replay and real-time discrepancies separately. Mark missing cases unverified and accepted differences partial, with exact scope. Claim equivalence only for tested configurations with no unresolved differences.
