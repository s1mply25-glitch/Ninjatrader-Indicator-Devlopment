// Artemis Squeeze Momentum 1.4.0, original Pine © a_jabbaroff.
// Modified for NinjaTrader 8. Squeeze lineage: LazyBear / John Carter.
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. See https://mozilla.org/MPL/2.0/.
using System;

namespace ArtemisPort
{
    public sealed class Settings
    {
        public int MomLen = 20, MomSigLen = 3, FluxLen = 30, SqzPredictLook = 3;
        public bool FluxHA, SqzPredictOn = true, VolConfOn = true;
        public double SqzPredictThresh = 5, SqzTightMult = .5, SqzMidMult = .75, SqzLooseMult = 1;
        public int ConfThresh = 40, VolMaLen = 20, DivSens = 25, RegimeLen = 14;
        public bool DivRegOn = true, DivHidOn = true, SdfOn, SdfFluxConf = true;
        public double SdfMinMom = 10, SdfMinPct = .3, RegimeTrendTh = 25, RegimeRangeTh = 20;
        public bool RegimeOn = true, RegimeAdaptive;
    }

    public struct Candle
    {
        public readonly double Open, High, Low, Close, Volume;
        public Candle(double o, double h, double l, double c, double v)
        {
            Open = o; High = h; Low = l; Close = c; Volume = v;
        }
    }

    public struct Frame
    {
        private string label;
        public string Label { get { return label ?? ""; } set { label = value; } }
        public bool Eligible, Valid, Closed;
        public int Bias, Strength;
        public double Mom, Flux;

        public static Frame From(string name, bool eligible, Reading r)
        {
            Frame f = new Frame { Label = name, Eligible = eligible };
            if (eligible && r.BiasValid)
            {
                f.Valid = true;
                f.Closed = r.Confirmed;
                f.Bias = r.Bias; f.Strength = r.Strength;
                f.Mom = r.Mom; f.Flux = r.Flux;
            }
            return f;
        }
    }

    // A value copy is safe to retain. No reference to a mutable history buffer escapes.
    public struct Reading
    {
        public bool HasBar, Confirmed, PriceValid, MomValid, SignalValid, FluxValid, OverflowValid;
        public bool SqueezeValid, Released, SlopeValid, RegimeValid, AdxValid, DiValid, ScoreValid;
        public bool VolumeAvailable, VolAvgValid, VolumePass, BiasValid, TradeValid, CrossValid;
        public bool EnterLoose, EnterMid, EnterTight, ScoreChanged, RegimeChanged, BiasChanged;
        public bool JustAligned, JustDiverged, LastDivHidden, MtfReady;
        public int Index, Cross, MomZero, FluxZero, Trade, Prediction, Regular, Hidden, Threshold;
        public int Tier, Bias, Strength, Regime, ScoreTier, Alignment, MtfDivergence;
        public int RegularBar, HiddenBar, LastDivBar, LastDivDirection;
        public double Mom, Signal, Flux, Overflow, ReleaseSlope, Score, Adx, Plus, Minus, VolAvg;
        public double RegularSignal, HiddenSignal, Deviation, Atr;
        private Frame first, second, third, fourth;
        public Frame Frame(int i)
        {
            switch (i)
            {
                case 0: return first;
                case 1: return second;
                case 2: return third;
                case 3: return fourth;
                default: return default(Frame);
            }
        }

        internal void Merge(Frame[] frames, Reading prior)
        {
            first = frames[0]; second = frames[1]; third = frames[2]; fourth = frames[3];
            int bulls = 0, bears = 0;
            MtfReady = true;
            for (int i = 0; i < 4; i++)
            {
                if (!frames[i].Valid) MtfReady = false;
                else if (frames[i].Bias > 0) bulls++;
                else if (frames[i].Bias < 0) bears++;
            }
            Alignment = bulls == 4 ? 1 : bears == 4 ? -1 : 0;
            MtfDivergence = Bias > 0 && bears >= 3 ? 1 : Bias < 0 && bulls >= 3 ? -1 : 0;
            JustAligned = Alignment != 0 && prior.Alignment == 0;
            JustDiverged = MtfDivergence != 0 && prior.MtfDivergence == 0;
        }
    }

    // Wilder average seeded with the first n finite samples, as in ta.rma.
    internal struct Wilder
    {
        private double value;
        private int count;
        public double Push(double sample, int n)
        {
            if (Engine.Finite(sample))
            {
                if (count < n)
                {
                    value += sample;
                    if (++count == n) value /= n;
                }
                else value += (sample - value) / n;
            }
            return count == n ? value : double.NaN;
        }
    }

    // Previous-bar samples only. A provisional tick never moves this window.
    internal sealed class Average
    {
        private readonly double[] history;
        private int count, next;
        public Average(int length) { history = new double[length]; }
        public void Reset() { count = next = 0; }
        public void Commit(double x)
        {
            if (!Engine.Finite(x)) return;
            history[next] = x;
            next = (next + 1) % history.Length;
            count = Math.Min(count + 1, history.Length);
        }
        public double With(double sample)
        {
            int need = history.Length - (Engine.Finite(sample) ? 1 : 0);
            if (count < need) return double.NaN;
            double sum = need == history.Length ? 0 : sample;
            for (int i = 1; i <= need; i++)
                sum += history[(next + history.Length - i) % history.Length];
            return sum / history.Length;
        }
    }

    public sealed class Engine
    {
        private struct Anchor
        {
            public bool Set;
            public int Bar;
            public double Price, Signal;
        }
        private struct State
        {
            public int Count;
            public double HaO, HaC, FluxH, FluxL;
            public Wilder Up, Down, Ratio, Atr, Tr, DmPlus, DmMinus, Dx;
            public Anchor RegHigh, RegLow, HidHigh, HidLow;
        }
        private struct Point
        {
            public Candle Bar;
            public double Raw, Mom;
        }
        private readonly Settings cfg;
        private readonly bool secondary;
        private readonly Average signals, volumes;
        private readonly Point[] history;
        private readonly double tight, mid, loose, adjustment;
        private State prior, working;
        private Reading last, current;
        private int index = -1, head;

        public Engine(Settings settings, bool frameOnly = false)
        {
            cfg = settings;
            secondary = frameOnly;
            history = new Point[Math.Max(4 * cfg.MomLen, cfg.SqzPredictLook + 1) + 1];
            signals = new Average(cfg.MomSigLen);
            volumes = new Average(cfg.VolMaLen);
            tight = Math.Min(cfg.SqzTightMult, Math.Min(cfg.SqzMidMult, cfg.SqzLooseMult));
            loose = Math.Max(cfg.SqzTightMult, Math.Max(cfg.SqzMidMult, cfg.SqzLooseMult));
            mid = cfg.SqzTightMult + cfg.SqzMidMult + cfg.SqzLooseMult - tight - loose;
            adjustment = Math.Sqrt(cfg.MomLen / 20.0);
        }

        internal static bool Finite(double x) { return !double.IsNaN(x) && !double.IsInfinity(x); }
        private static double Safe(double x) { return Finite(x) ? x : 0; }
        private int At(int ago) { return (head + history.Length - ago) % history.Length; }
        // Pine v6 rounds operands for comparisons only. Do not round the series
        // passed into rolling calculations. Keep explicit 1e-10 safety guards.
        internal static double CompareValue(double value)
        {
            return Math.Round(value, 9, MidpointRounding.AwayFromZero);
        }

        internal static int Cross(double a, double b, double oldA, double oldB)
        {
            a = CompareValue(a); b = CompareValue(b);
            oldA = CompareValue(oldA); oldB = CompareValue(oldB);
            return a > b && oldA <= oldB ? 1 : a < b && oldA >= oldB ? -1 : 0;
        }

        // An index change commits once. A repeated index replaces the open bar.
        public Reading Step(int barIndex, Candle b, bool confirmed, Frame[] frames = null)
        {
            if (index != barIndex)
            {
                if (index >= 0 && barIndex == index + 1 && current.PriceValid)
                {
                    prior = working; last = current;
                    if (!secondary)
                    {
                        signals.Commit(history[head].Mom);
                        volumes.Commit(history[head].Bar.Volume);
                    }
                    head = (head + 1) % history.Length;
                }
                else
                {
                    prior = default(State); last = default(Reading);
                    signals.Reset(); volumes.Reset();
                }
                index = barIndex;
            }
            working = prior;
            current = new Reading { Index = index, HasBar = true, Confirmed = confirmed,
                LastDivBar = last.HasBar ? last.LastDivBar : -1, LastDivDirection = last.LastDivDirection,
                LastDivHidden = last.LastDivHidden, RegularBar = -1, HiddenBar = -1 };
            if (!Finite(b.Open) || !Finite(b.High) || !Finite(b.Low) || !Finite(b.Close)
                || b.High < b.Low || !Finite(b.High - b.Low))
                return current;
            if (b.Volume < 0) b = new Candle(b.Open, b.High, b.Low, b.Close, double.NaN);
            current.PriceValid = true;
            history[head] = new Point { Bar = b, Raw = double.NaN, Mom = double.NaN };
            working.Count++;
            Candle prev = prior.Count > 0 ? history[At(1)].Bar : b;
            double tr = prior.Count == 0 ? b.High - b.Low :
                Math.Max(b.High - b.Low, Math.Max(Math.Abs(b.High - prev.Close), Math.Abs(b.Low - prev.Close)));
            Momentum(b, prev, tr);
            Flux(b);
            current.BiasValid = current.MomValid && current.FluxValid;
            if (current.BiasValid)
            {
                current.Bias = Math.Sign(CompareValue(current.Mom));
                current.Strength = current.Bias == 0 ? 0 : Math.Sign(CompareValue(current.Flux)) == current.Bias ? 2 : 1;
            }
            if (secondary) return current;
            Squeeze(tr);
            Regime(b, prev, tr);
            DetectSignals(b.Volume);
            Divergences(b);
            if (frames != null && frames.Length == 4) current.Merge(frames, last);
            return current;
        }

        internal Reading AttachFrames(Frame[] frames)
        {
            if (current.PriceValid) current.Merge(frames, last);
            return current;
        }

        private void Momentum(Candle b, Candle prev, double tr)
        {
            int n = cfg.MomLen;
            if (working.Count < n) return;
            double high = b.High, low = b.Low, midSum = 0;
            for (int i = 0; i < n; i++)
            {
                Candle bar = history[At(i)].Bar;
                high = Math.Max(high, bar.High); low = Math.Min(low, bar.Low);
                midSum += (bar.High + bar.Low) / 2;
            }
            double span = Math.Max(high - low, Math.Max(Math.Abs(high - prev.Close), Math.Abs(low - prev.Close)));
            if (span < 1e-10) span = tr;
            if (span > 0)
                history[head].Raw = (b.Close - ((high + low) / 2 + midSum / n) / 2) / span * 100;
            // Endpoint of the least-squares line, with x measured backwards in bars.
            double sum = 0, covariance = 0, center = (n - 1) * .5;
            if (working.Count >= 2 * n - 1)
            {
                for (int i = 0; i < n; i++)
                {
                    double raw = history[At(i)].Raw;
                    sum += raw;
                    covariance += (center - i) * raw;
                }
                double mom = sum / n + center * covariance * 12 / (n * (n * n - 1));
                history[head].Mom = mom;
                current.MomValid = Finite(mom);
                current.Mom = Safe(mom);
            }
            if (secondary) return;
            double signal = signals.With(history[head].Mom);
            current.SignalValid = Finite(signal);
            current.Signal = Safe(signal);
        }

        private void Flux(Candle b)
        {
            working.FluxH = b.High; working.FluxL = b.Low;
            if (cfg.FluxHA)
            {
                working.HaO = prior.Count == 0 ? (b.Open + b.Close) / 2 : (prior.HaO + prior.HaC) / 2;
                working.HaC = (b.Open + b.High + b.Low + b.Close) / 4;
                working.FluxH = Math.Max(b.High, Math.Max(working.HaO, working.HaC));
                working.FluxL = Math.Min(b.Low, Math.Min(working.HaO, working.HaC));
            }
            if (prior.Count == 0) return;
            double up = working.Up.Push(Math.Max(working.FluxH - prior.FluxH, 0), cfg.FluxLen);
            double down = working.Down.Push(Math.Max(prior.FluxL - working.FluxL, 0), cfg.FluxLen);
            double ratio = up + down < 1e-10 ? 0 : (up - down) / (up + down);
            double flux = working.Ratio.Push(ratio, cfg.FluxLen / 2) * 100;
            current.FluxValid = Finite(flux);
            current.Flux = Safe(flux);
            current.OverflowValid = current.FluxValid && CompareValue(Math.Abs(flux)) > 25;
            if (current.OverflowValid) current.Overflow = flux - Math.Sign(flux) * 25;
        }

        private void Squeeze(double tr)
        {
            int n = cfg.MomLen;
            double atr = working.Atr.Push(tr, n);
            if (working.Count < n || !Finite(atr)) return;
            double mean = 0, ss = 0;
            for (int i = 0; i < n; i++)
            {
                double x = history[At(i)].Bar.Close, old = mean;
                mean += (x - mean) / (i + 1);
                ss += (x - mean) * (x - old);
            }
            double dev = Math.Sqrt(ss / (n - 1));
            if (!Finite(dev)) return;
            current.Atr = atr; current.Deviation = dev; current.SqueezeValid = true;
            double observed = CompareValue(dev);
            current.Tier = observed < CompareValue(atr * tight * adjustment) ? 3 :
                observed < CompareValue(atr * mid * adjustment) ? 2 :
                observed < CompareValue(atr * loose * adjustment) ? 1 : 0;
            current.EnterTight = current.Tier == 3 && last.Tier < 3;
            current.EnterMid = current.Tier >= 2 && last.Tier < 2;
            current.EnterLoose = current.Tier > 0 && last.Tier == 0;
            current.Released = last.Tier > 0 && current.Tier == 0;
            if (!current.Released || !current.MomValid || working.Count <= cfg.SqzPredictLook) return;
            double slope = current.Mom - history[At(cfg.SqzPredictLook)].Mom;
            current.SlopeValid = Finite(slope);
            current.ReleaseSlope = Safe(slope);
            if (cfg.SqzPredictOn && current.SlopeValid && CompareValue(Math.Abs(slope)) > CompareValue(cfg.SqzPredictThresh))
                current.Prediction = Math.Sign(slope);
        }

        private void Regime(Candle b, Candle prev, double tr)
        {
            if (prior.Count == 0) return;
            int n = cfg.RegimeLen;
            double up = b.High - prev.High, down = prev.Low - b.Low;
            double denominator = working.Tr.Push(tr, n);
            double p = working.DmPlus.Push(up > down && up > 0 ? up : 0, n);
            double m = working.DmMinus.Push(down > up && down > 0 ? down : 0, n);
            if (!(denominator > 0)) return;
            double plus = 100 * p / denominator, minus = 100 * m / denominator;
            if (!Finite(plus) || !Finite(minus)) return;
            current.DiValid = true;
            current.Plus = plus; current.Minus = minus;
            double dx = plus + minus == 0 ? 0 : Math.Abs(plus - minus) / (plus + minus);
            double adx = working.Dx.Push(dx, n) * 100;
            if (!Finite(adx)) return;
            current.Adx = adx; current.AdxValid = true;
            current.RegimeValid = cfg.RegimeOn;
            if (!cfg.RegimeOn) return;
            current.Regime = CompareValue(adx) > CompareValue(cfg.RegimeTrendTh) ?
                (CompareValue(plus) > CompareValue(minus) ? 2 : -2) :
                CompareValue(adx) < CompareValue(cfg.RegimeRangeTh) ? 1 : 0;
            current.RegimeChanged = current.Regime != last.Regime;
        }

        private void DetectSignals(double volume)
        {
            current.CrossValid = current.MomValid && last.MomValid && current.SignalValid && last.SignalValid;
            if (current.CrossValid)
                current.Cross = Cross(current.Mom, current.Signal, last.Mom, last.Signal);
            if (current.MomValid && last.MomValid) current.MomZero = Cross(current.Mom, 0, last.Mom, 0);
            if (current.FluxValid && last.FluxValid) current.FluxZero = Cross(current.Flux, 0, last.Flux, 0);

            int adjust = !cfg.RegimeAdaptive ? 0 : Math.Abs(current.Regime) == 2 ? 10 :
                current.Regime == 1 ? -10 : 0;
            current.Threshold = Math.Max(1, cfg.ConfThresh + adjust);
            double average = volumes.With(volume);
            current.VolAvgValid = Finite(average);
            current.VolAvg = Safe(average);
            current.VolumeAvailable = Finite(volume) && CompareValue(volume) > 0 && CompareValue(current.VolAvg) > 0;
            current.VolumePass = !cfg.VolConfOn || !current.VolumeAvailable || CompareValue(volume) > CompareValue(average);
            current.TradeValid = current.CrossValid && current.FluxValid;
            if (current.TradeValid && current.VolumePass && current.Cross * CompareValue(current.Mom) < -current.Threshold
                && current.Cross * CompareValue(current.Flux) < 0) current.Trade = current.Cross;
            if (!current.BiasValid) return;
            current.BiasChanged = current.Bias != 0 && (current.Bias != last.Bias || current.Strength != last.Strength);
            double mom = Math.Max(0, Math.Min(100, 50 + current.Mom / 2));
            double flux = Math.Max(0, Math.Min(100, 50 + current.Flux / 2));
            double slope = current.SignalValid && CompareValue(current.Mom) > CompareValue(current.Signal) ? 70 : 30;
            double conf = 50 + current.Bias * (current.Strength == 2 ? 40 : 15);
            double score = Math.Floor(mom * .30 + flux * .30 + slope * .15 + conf * .25 + .5);
            current.Score = score;
            current.ScoreValid = true;
            current.ScoreTier = score >= 75 ? 2 : score >= 60 ? 1 : score >= 40 ? 0 : score >= 25 ? -1 : -2;
            // Pine falls through to STRONG BEAR for an unavailable prior score.
            current.ScoreChanged = last.HasBar && (last.ScoreValid ? last.ScoreTier : -2) != current.ScoreTier;
        }

        private void Divergences(Candle b)
        {
            int side = current.Cross;
            if (!current.Confirmed || side == 0) return;
            double floor = 0;
            if (cfg.SdfOn)
            {
                double hi = b.High, lo = b.Low;
                for (int i = 1; i < Math.Min(working.Count, cfg.MomLen * 4); i++)
                {
                    Candle past = history[At(i)].Bar;
                    hi = Math.Max(hi, past.High); lo = Math.Min(lo, past.Low);
                }
                floor = (hi - lo) * (cfg.SdfMinPct / 100);
            }
            bool extreme = CompareValue(current.Mom) * side < -cfg.DivSens;
            if (side > 0)
            {
                if (extreme) Compare(ref working.RegLow, b.Low, floor, false);
                Compare(ref working.HidLow, b.Low, floor, true);
            }
            else
            {
                if (extreme) Compare(ref working.RegHigh, b.High, floor, false);
                Compare(ref working.HidHigh, b.High, floor, true);
            }
        }

        private void Compare(ref Anchor anchor, double price, double floor, bool hidden)
        {
            int side = current.Cross;
            int expected = hidden ? -side : side;
            double dp = price - anchor.Price, dm = current.Signal - anchor.Signal;
            bool divergence = anchor.Set && expected * CompareValue(price) < expected * CompareValue(anchor.Price)
                && expected * CompareValue(current.Signal) > expected * CompareValue(anchor.Signal);
            bool pass = !cfg.SdfOn || (CompareValue(Math.Abs(dm)) >= CompareValue(cfg.SdfMinMom)
                && CompareValue(Math.Abs(dp)) >= CompareValue(floor) &&
                (!cfg.SdfFluxConf || (current.FluxValid && CompareValue(current.Flux) * side > 0)));
            if (!divergence || !pass)
            {
                anchor = new Anchor { Set = true, Bar = index, Price = price, Signal = current.Signal };
                return;
            }
            if (hidden)
            {
                current.Hidden = side; current.HiddenBar = anchor.Bar; current.HiddenSignal = anchor.Signal;
            }
            else
            {
                current.Regular = side; current.RegularBar = anchor.Bar; current.RegularSignal = anchor.Signal;
            }
            if (hidden ? cfg.DivHidOn : cfg.DivRegOn)
            {
                current.LastDivBar = index; current.LastDivDirection = side; current.LastDivHidden = hidden;
            }
            anchor = default(Anchor);
        }
    }
}
