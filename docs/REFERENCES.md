# Manual review and test implications

## NinjaScript_Complete_Knowledge_Base.pdf

Reviewed relevant sections of the 248-page upload. Page numbers are PDF positions. Both uploads have the same SHA-256 digest, `10d2c9160100b59a401262f565fc1c1c93a55302d40a2c8908d673096bc0aa63`.

|PDF pages|Planning decision|Test to add|
|---|---|---|
|5–6|Set defaults first, register secondary series during configuration and allocate data-dependent state after loading. Keep state across the historical to real-time transition.|Compare the last historical bar and first live bar for lost state or duplicate events. Reload and check cleanup.|
|19, 22|Route each update by its [BarsInProgress](https://ninjatrader.com/support/helpGuides/nt8/barsinprogress.htm) index. Check that each required series exists and has enough bars before indexing it.|Run with a late secondary feed, identical timestamps, and the same instrument selected twice. Confirm that a stale secondary reading cannot produce a new signal unless the Pine source explicitly carries it forward.|
|22, 225|The example on page 22 conditionally adds a second symbol but then accesses index 1 unconditionally. It also skips assignment on zero denominator. Do not copy those assumptions.|When the second series is absent or the denominator is zero, verify the status, validity and neutral fallbacks, then check recovery.|
|230|Choose calculation frequency from the source behavior. NT8 [Calculate](https://ninjatrader.com/support/helpGuides/nt8/calculate.htm) warns that OnPriceChange can miss same-price volume updates.|For VDS replay two trades at the same price with different sizes. If intrabar volume matters, evaluate OnEachTick and verify the hosting strategy uses a compatible frequency.|

Page 22 also uses a configurable symbol in AddDataSeries. The [official NT8 guidance](https://ninjatrader.com/support/helpGuides/nt8/adddataseries.htm) warns against runtime-dependent arguments. For SMT-O, SMT-E and SQZ, map required instruments and periods in advance and verify the host registers matching series. Keep arbitrary symbol and timeframe selection open until proven on the target build.

## Pine_Script_v6_User_Manual.pdf

Both uploads exceed the 32 MiB transfer limit. PDF review is pending. The following checks use TradingView's official online documentation.

- [Execution model](https://www.tradingview.com/pine-script-docs/language/execution-model/) — Pine normally restores the previous confirmed state before recalculating an open bar. A C# field retains its last assignment. Separate committed bar state from temporary tick calculations and inventory any Pine varip exceptions. Test that repeated updates do not advance a cooldown, optimizer or rolling sample count multiple times per bar unless the source requires it.
- [Repainting](https://www.tradingview.com/pine-script-docs/concepts/repainting/) — Record the expression offset, gaps and lookahead settings of each cross-timeframe request. Compare values just before and after a higher-timeframe close, then reload. Distinguish the earlier bar where a pivot is drawn from the later bar when a strategy can know it.

These are design checks. No indicator source, compilation or runtime result is established by this review.
