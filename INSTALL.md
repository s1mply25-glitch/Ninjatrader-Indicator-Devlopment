# Install Artemis Squeeze Momentum for NinjaTrader 8 Desktop

Use GitHub’s **Code → Download ZIP** and extract the archive to a separate working folder. Do not use NinjaTrader's Import NinjaScript Add-On command for this ZIP. No Python installation is needed for the indicators.

1. Back up your NinjaTrader custom scripts. Close NinjaTrader Desktop. Locate its user data folder, usually `Documents\NinjaTrader 8\bin\Custom`. Use your actual Documents location if redirected.
2. Copy these four files. Do not copy the entire project into Custom. If older files with the same class names exist, back them up outside Custom and avoid duplicate definitions.

|From the extracted folder|Destination relative to Custom|
|---|---|
|[src/Core/ArtemisEngine.cs](src/Core/ArtemisEngine.cs)|ArtemisEngine.cs|
|[src/Core/ArtemisFeed.cs](src/Core/ArtemisFeed.cs)|ArtemisFeed.cs|
|[src/Visual/ArtemisSqueeze.cs](src/Visual/ArtemisSqueeze.cs)|Indicators/ArtemisSqueeze.cs|
|[src/NonVisual/ArtemisSqueezeData.cs](src/NonVisual/ArtemisSqueezeData.cs)|Indicators/ArtemisSqueezeData.cs|

3. Start NinjaTrader. In Control Center open **New → NinjaScript Editor**, open the indicator and press **F5** to compile. NinjaTrader compiles the custom project together. Record the exact build, file, error code and line if anything fails. Native compilation is still unverified.
4. After a successful compile, open a standard time-based chart and select **Indicators → ArtemisSqueeze**. Allow space for the two panels. Review the Alerts settings before using real-time data. Start with a 5-minute chart and the Intraday preset with enough history for at least 45 complete 4-hour bars. Default Swing also needs daily history. The indicator registers 1, 5, 15, 60 and 240 minute, daily and weekly data. Missing history can leave readings unavailable.
5. Use **ArtemisSqueezeData** from a strategy for plot-free output. Read [the strategy example, output dictionary and timing notes](docs/SQZ.md) before use. The default calculation mode is OnEachTick. A live bar's final divergence is known on the first update of the next bar. Never presume the displayed chart bar was actionable earlier.
6. Compare the same source, chart data and settings with TradingView. Check crosses, releases and higher-timeframe rollovers first. [Validation checklist](docs/VALIDATION.md). This package has no trade execution logic.

Do not place original Pine files, tests, templates or Python scripts in NinjaTrader. To remove the indicators, first remove any references from charts and scripts, then move the four files outside Custom with NinjaTrader closed and recompile.
