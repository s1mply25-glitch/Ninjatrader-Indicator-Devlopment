// Artemis Squeeze Momentum 1.4.0, original Pine © a_jabbaroff.
// Modified for NinjaTrader 8. Squeeze lineage: LazyBear / John Carter.
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. See https://mozilla.org/MPL/2.0/.
using System;

namespace ArtemisPort
{
    // Input slots correspond to the literal AddDataSeries calls in both adapters.
    // There is no access to future secondary bars, even at a shared close time.
    public sealed class Feed
    {
        private static readonly int[] Seconds = { 0, 60, 300, 900, 3600, 14400, 86400, 604800 };
        private static readonly string[] Labels = { "", "1m", "5m", "15m", "1h", "4h", "1D", "1W" };
        private readonly Engine primary;
        private readonly Engine[] others = new Engine[8];
        private readonly Frame[] frames = new Frame[4];
        private readonly Frame[] sampled = new Frame[4];
        private readonly int start;
        private int identical = -1;
        private Candle lastBar;
        public Reading Latest { get; private set; }
        public Reading Closed { get; private set; }

        public Feed(Settings cfg, string preset, long chartSeconds, bool calendar)
        {
            primary = new Engine(cfg);
            switch (preset)
            {
                case "Scalp": start = 1; break;
                case "Intraday": case "Crypto": start = 2; break;
                case "Swing": case "Forex": start = 3; break;
                case "Position": start = 4; break;
                default: throw new ArgumentException("Unknown Artemis timeframe preset.");
            }
            for (int i = 0; i < 4; i++)
            {
                int slot = i + start;
                bool eligible = chartSeconds > 0 && Seconds[slot] >= chartSeconds;
                frames[i] = new Frame { Label = Labels[slot], Eligible = eligible };
                if (!eligible) continue;
                if (Seconds[slot] == chartSeconds && calendar == (slot >= 6)) identical = i;
                else others[slot] = new Engine(cfg, true);
            }
        }

        public bool Uses(int slot) { return slot == 0 || (slot > 0 && slot < 8 && others[slot] != null); }

        public void Secondary(int slot, int index, Candle bar, bool confirmed)
        {
            if (slot <= 0 || !Uses(slot)) return;
            Reading value = others[slot].Step(index, bar, confirmed);
            frames[slot - start] = Frame.From(Labels[slot], true, value);
        }

        // Complete the last tick with the same frame snapshot the bar actually saw.
        public bool FinalizePrevious(int newIndex)
        {
            if (!Latest.HasBar || Latest.Confirmed || newIndex != Latest.Index + 1) return false;
            Closed = Latest = Evaluate(Latest.Index, lastBar, true);
            return true;
        }

        public Reading Primary(int index, Candle bar, bool confirmed)
        {
            if (Latest.HasBar && (index < Latest.Index || index > Latest.Index + 1))
            {
                Closed = default(Reading);
                for (int i = 0; i < 4; ++i)
                    frames[i] = new Frame { Label = Labels[start + i], Eligible = frames[i].Eligible };
            }
            // A real-time update can reopen the last historical candle.
            if (!confirmed && Closed.HasBar && Closed.Index == index)
                Closed = default(Reading);
            lastBar = bar;
            Array.Copy(frames, sampled, 4);
            Latest = Evaluate(index, bar, confirmed);
            if (confirmed) Closed = Latest;
            return Latest;
        }

        private Reading Evaluate(int index, Candle bar, bool confirmed)
        {
            Reading r = primary.Step(index, bar, confirmed);
            if (identical >= 0) sampled[identical] = Frame.From(Labels[start + identical], true, r);
            return primary.AttachFrames(sampled);
        }
    }
}
