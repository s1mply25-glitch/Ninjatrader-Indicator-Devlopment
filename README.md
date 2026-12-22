# Ninjatrader-Indicator-Devlopment

## TradingView to NinjaTrader 8 · Phase 1

**Planning only. Implementation awaits approval.** The target is six indicators with two NinjaScript versions each. Nothing here is installable yet.

Start with the [six conversion briefs and questions](docs/REVIEW.md), then review the [tracker](TRACKER.md) and [output and testing plan](docs/VALIDATION.md). [AGENTS.md](AGENTS.md) sets standing instructions for this project.

## Design for a Python developer

Think of each indicator as a Python object that remembers rolling calculations between updates. Its C# counterpart in `src/Core` will take synchronized inputs and produce one set of results. The two NinjaScript classes for that indicator will each own their own instance of that same logic. Sharing code avoids formula drift. Sharing a mutable instance could mix symbols or chart settings.

- `src/Visual` will translate results into plots, markers, panels and other source features.
- `src/NonVisual` will expose named values by bar for strategies without rendering. A NinjaScript series uses bars ago, so index 0 refers to the current bar and 1 to the previous bar. Test that a strategy reading a plot-free indicator gets fresh values.
- `originals/<ID>/<revision>/` will hold untouched Pine files. Keep manifests in docs and create a new directory for each revision.
- `tests/fixtures/<ID>/` will hold permitted input data, settings and TradingView reference outputs. `tests/evidence/<ID>/<run>/` will hold logs, comparisons and screenshots. These three data directories are ignored by Git by default. Retain local backups and review rights before sharing.

The initial GitHub commit contained only the project title. The layout below that title is Phase 1 infrastructure. Final NT8 import layout and installation steps depend on compilation in the target Windows environment.
