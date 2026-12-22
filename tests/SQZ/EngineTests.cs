// Standalone test executable. Do not install into NinjaTrader.
using System;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Linq;
using ArtemisPort;

class EngineTests
{
    static void Require(bool ok, string msg)
    {
        if (!ok) throw new Exception(msg);
    }
    static void EdgeCases()
    {
        Require(Engine.Cross(2 + 1e-11, 2, 1, 2) == 0, "near-tied crossover");
        Require(Engine.Cross(2 + 1e-8, 2, 2 + 1e-11, 2) == 1, "prior tie");
        Require(Engine.Cross(-2 - 1e-8, -2, -2 - 1e-11, -2) == -1, "prior tie down");
        var cfg = new Settings();
        var balanced = new Engine(cfg);
        Reading neutral = default(Reading);
        for (int i = 0; i < 100; ++i)
            neutral = balanced.Step(i, new Candle(100.10, 100.11, 100.09, 100.10, 500), true);
        Require(neutral.BiasValid && neutral.Bias == 0 && neutral.Strength == 0, "centered price");
        var e = new Engine(cfg);
        var flat = new Candle(100, 100, 100, 100, double.NaN);
        for (int i = 0; i < 120; ++i)
        {
            Reading x = e.Step(i, flat, true);
            Require(!x.MomValid && x.Trade == 0 && x.VolumePass && !x.VolumeAvailable, "flat bars");
        }
        var gap = e.Step(120, new Candle(2, 4, 1, double.NaN, 4), true);
        Require(!gap.PriceValid && !gap.SignalValid && gap.Cross == 0, "bad OHLC");
        Require(!e.Step(121, flat, true).FluxValid, "gap reset");
        var frames = new Frame[4];
        for (int i = 0; i < 4; ++i)
            frames[i] = new Frame { Valid = true, Eligible = true, Bias = -1, Strength = 2 };
        Reading before = default(Reading);
        for (int i = 0; i < 128; ++i)
        {
            var b = new Candle(i, i + 2, i - 1, i + 1, i);
            var x = e.Step(i, b, true, frames);
            Require(x.Alignment == -1 && x.JustAligned == (i == 0), "alignment edge");
            if (i == 127) Require(x.MtfDivergence == 1 && x.Bias == 1 && x.MtfReady, "MTF warning");
            before = x;
        }
        frames[0] = default(Frame);
        var after = e.Step(128, new Candle(128, 130, 127, 129, 100), true, frames);
        Require(after.Alignment == 0 && !after.MtfReady && after.MtfDivergence == 1, "three votes");
        Require(before.Frame(0).Bias == -1, "frame value copy");
        Console.WriteLine("Flat prices, missing volume, gaps, MTF votes and snapshot isolation passed.");
    }

    static void FramesAndTicks()
    {
        string[] presets = { "Scalp", "Intraday", "Swing", "Position", "Crypto", "Forex" };
        string[] first = { "1m", "5m", "15m", "1h", "5m", "15m" };
        for (int k = 0; k < presets.Length; ++k)
        {
            var feed = new Feed(new Settings(), presets[k], 60, false);
            var closed = new Feed(new Settings(), presets[k], 60, false);
            Reading expected = default(Reading);
            for (int i = 0; i < 110; ++i)
            {
                var b = new Candle(i, i + 3, i - 1, i + 2, 400);
                for (int j = 1; j <= 7; j++)
                {
                    feed.Secondary(j, i, b, true);
                    closed.Secondary(j, i, b, true);
                }
                if (i > 0)
                {
                    Require(feed.FinalizePrevious(i), "missing close");
                    Require(!feed.FinalizePrevious(i), "double close");
                    Require(feed.Closed.Equals(expected), "changed frame snapshot");
                }
                feed.Primary(i, new Candle(i, i, i, i, 0), false);
                Reading r = feed.Primary(i, b, false);
                expected = closed.Primary(i, b, true);
                Require(!r.Confirmed && r.Frame(0).Label == first[k], "preset");
                if (i > 60)
                {
                    Require(r.MtfReady && r.Alignment == 1, "frame vote");
                    Require(r.Frame(0).Closed == (k != 0), "matching primary frame");
                }
            }
        }
        var daily = new Feed(new Settings(), "Swing", 86400, true);
        var row = daily.Primary(0, new Candle(1, 2, 0, 1, 0), true);
        Require(!row.Frame(2).Eligible && row.Frame(3).Eligible && !row.MtfReady, "lower TF");
        daily.Primary(0, new Candle(1, 2, 0, 2, 5), false);
        Require(!daily.Closed.HasBar && !daily.Latest.Confirmed, "reopened candle");
        Console.WriteLine("All presets, lower timeframe suppression and delayed confirmation passed.");
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        EdgeCases();
        FramesAndTicks();
        var fields = typeof(Reading).GetFields(BindingFlags.Instance | BindingFlags.Public);
        for (int mode = 0; mode < 2; ++mode)
        {
            Settings cfg = mode == 0 ? new Settings() : new Settings {
                MomLen = 13, MomSigLen = 5, FluxLen = 15, FluxHA = true, SdfOn = true,
                RegimeAdaptive = true, VolConfOn = false, SqzPredictLook = 5, SqzTightMult = 1, SqzLooseMult = .5 };
            var engine = new Engine(cfg);
            var ticks = new Engine(cfg);
            using (var file = new StreamWriter(args[mode + 1]))
            {
                file.WriteLine(string.Join(",", fields.Select(f => f.Name)));
                int index = 0;
                foreach (string line in File.ReadLines(args[0]).Skip(1))
                {
                    double[] x = line.Split(',').Select(s => double.Parse(s)).ToArray();
                    var b = new Candle(x[0], x[1], x[2], x[3], x[4]);
                    ticks.Step(index, new Candle(x[0], x[0], x[0], x[0], 0), false);
                    var live = ticks.Step(index, b, false);
                    Require(!live.Confirmed && live.Regular == 0 && live.Hidden == 0, "early divergence");
                    var closed = ticks.Step(index, b, true);
                    var r = engine.Step(index, b, true);
                    Require(r.Equals(closed), "tick rollback " + index);
                    file.WriteLine(string.Join(",", fields.Select(f => {
                        object v = f.GetValue(r);
                        if (!(v is double)) return v.ToString();
                        double y = (double)v;
                        Require(!double.IsInfinity(y) && !double.IsNaN(y), f.Name);
                        return y.ToString("R");
                    })));
                    index++;
                }
            }
        }
    }
}
