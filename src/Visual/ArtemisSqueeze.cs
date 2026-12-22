// Artemis Squeeze Momentum 1.4.0, original Pine © a_jabbaroff.
// Modified for NinjaTrader 8. Squeeze lineage: LazyBear / John Carter.
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. See https://mozilla.org/MPL/2.0/.
// Generated from tools/sqz. Edit templates and regenerate to keep both hosts in step.
#region Using declarations
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Xml.Serialization;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using ArtemisPort;
using NinjaTrader.Cbi;
using System.Collections.Generic;
using NinjaTrader.Gui.Chart;
using Media = System.Windows.Media;
using D2 = SharpDX.Direct2D1;
using DW = SharpDX.DirectWrite;
using V2 = SharpDX.Vector2;
using Box = SharpDX.RectangleF;
#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
    public class ArtemisSqueeze : Indicator
    {
        private Feed feed;
        private Reading[] snapshots;

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "ArtemisSqueeze";
                Description = "Artemis Squeeze Momentum 1.4.0 by a_jabbaroff — visual";
                Calculate = Calculate.OnEachTick;
                IsSuspendedWhileInactive = false;
                ThemeChoice = "Tropic";
                ShowHoverTips = true;
                MomLen = 20;
                MomSigLen = 3;
                ShowMom = true;
                FluxLen = 30;
                FluxHA = false;
                ShowFlux = true;
                ShowSqz = true;
                ShowSqzRelease = true;
                SqzPredictOn = true;
                SqzPredictLook = 3;
                SqzPredictThresh = 5.0;
                SqzTightMult = 0.5;
                SqzMidMult = 0.75;
                SqzLooseMult = 1.0;
                GaugeMode = "Both";
                ConfThresh = 40;
                VolConfOn = true;
                VolMaLen = 20;
                DivSens = 25;
                DivRegOn = true;
                DivHidOn = true;
                DivShowLines = true;
                DivShowLabels = true;
                DivLabelSize = "Tiny";
                SdfOn = false;
                SdfMinMom = 10.0;
                SdfMinPct = 0.3;
                SdfFluxConf = true;
                RegimeOn = true;
                RegimeLen = 14;
                RegimeTrendTh = 25.0;
                RegimeRangeTh = 20.0;
                RegimeAdaptive = false;
                BarMode = "None";
                ShowMTF = true;
                MtfPreset = "Swing";
                MtfPos = "Top Right";
                MtfSize = "Small";
                ShowDash = true;
                DashPos = "Bottom Right";
                DashSize = "Small";
                DashColorMode = "Uniform";
                AlrtBuy = true;
                AlrtSell = true;
                AlrtTsTier = false;
                AlrtMomUp = true;
                AlrtMomDn = true;
                AlrtFluxUp = true;
                AlrtFluxDn = true;
                AlrtSwingUp = false;
                AlrtSwingDn = false;
                AlrtConfBull = true;
                AlrtConfBear = true;
                AlrtWeakBull = false;
                AlrtWeakBear = false;
                AlrtSqzTight = true;
                AlrtSqzMid = false;
                AlrtSqzLoose = false;
                AlrtDivReg = true;
                AlrtDivHid = false;
                AlrtSqzRelease = true;
                AlrtMtfAlign = true;
                AlrtMtfDiv = false;
                AlrtRegime = false;
                ConfigureRendering();
            }
            else if (State == State.Configure)
            {
                // Hosting strategies must register these in the same order.
                AddDataSeries(BarsPeriodType.Minute, 1);
                AddDataSeries(BarsPeriodType.Minute, 5);
                AddDataSeries(BarsPeriodType.Minute, 15);
                AddDataSeries(BarsPeriodType.Minute, 60);
                AddDataSeries(BarsPeriodType.Minute, 240);
                AddDataSeries(BarsPeriodType.Day, 1);
                AddDataSeries(BarsPeriodType.Week, 1);
            }
            else if (State == State.DataLoaded)
            {
                var options = new Settings
                {
                    MomLen = this.MomLen,
                    MomSigLen = this.MomSigLen,
                    FluxLen = this.FluxLen,
                    FluxHA = this.FluxHA,
                    SqzPredictOn = this.SqzPredictOn,
                    SqzPredictLook = this.SqzPredictLook,
                    SqzPredictThresh = this.SqzPredictThresh,
                    SqzTightMult = this.SqzTightMult,
                    SqzMidMult = this.SqzMidMult,
                    SqzLooseMult = this.SqzLooseMult,
                    ConfThresh = this.ConfThresh,
                    VolConfOn = this.VolConfOn,
                    VolMaLen = this.VolMaLen,
                    DivSens = this.DivSens,
                    DivRegOn = this.DivRegOn,
                    DivHidOn = this.DivHidOn,
                    SdfOn = this.SdfOn,
                    SdfMinMom = this.SdfMinMom,
                    SdfMinPct = this.SdfMinPct,
                    SdfFluxConf = this.SdfFluxConf,
                    RegimeOn = this.RegimeOn,
                    RegimeLen = this.RegimeLen,
                    RegimeTrendTh = this.RegimeTrendTh,
                    RegimeRangeTh = this.RegimeRangeTh,
                    RegimeAdaptive = this.RegimeAdaptive
                };
                long seconds = 0;
                bool calendar = false;
                switch (BarsPeriod.BarsPeriodType)
                {
                    case BarsPeriodType.Second: seconds = BarsPeriod.Value; break;
                    case BarsPeriodType.Minute: seconds = 60L * BarsPeriod.Value; break;
                    case BarsPeriodType.Day: seconds = 86400L * BarsPeriod.Value; calendar = true; break;
                    case BarsPeriodType.Week: seconds = 604800L * BarsPeriod.Value; calendar = true; break;
                }
                feed = new Feed(options, MtfPreset, seconds, calendar);
                snapshots = new Reading[256];
                LoadRendering();
            }
            else if (State == State.Terminated) DisposeRendering();
        }

        protected override void OnBarUpdate()
        {
            int slot = BarsInProgress;
            if (feed == null || !feed.Uses(slot) || CurrentBars[slot] < 0) return;
            var candle = new Candle(Open[0], High[0], Low[0], Close[0], slot == 0 ? Volume[0] : 0);
            bool closed = Calculate == Calculate.OnBarClose || (State == State.Historical && !Bars.IsTickReplay);
            if (slot != 0)
            {
                feed.Secondary(slot, CurrentBars[slot], candle, closed);
                return;
            }
            int index = CurrentBars[0];
            if (feed.Latest.HasBar && (index < feed.Latest.Index || index > feed.Latest.Index + 1))
            {
                Array.Clear(snapshots, 0, snapshots.Length);
                ResetRendering();
            }
            if (feed.FinalizePrevious(index)) Publish(feed.Closed, 1);
            Publish(feed.Primary(index, candle, closed), 0);
        }

        private void Publish(Reading r, int barsAgo)
        {
            snapshots[r.Index % snapshots.Length] = r;
            RenderBar(r, barsAgo);
            CheckAlerts(r);
        }

        // Read from a strategy's primary OnBarUpdate. Update() also covers
        // plot-free indicators that NT8 otherwise calculates only on demand.
        [Browsable(false), XmlIgnore]
        public Reading Latest
        {
            get
            {
                if (feed == null) return default(Reading);
                Update();
                return feed.Latest;
            }
        }

        [Browsable(false), XmlIgnore]
        public Reading LastConfirmed
        {
            get
            {
                if (feed == null) return default(Reading);
                Update();
                return feed.Closed;
            }
        }

        public Reading ReadBar(int barsAgo)
        {
            if (feed == null || snapshots == null || barsAgo < 0 || barsAgo >= snapshots.Length) return default(Reading);
            Update();
            int target = feed.Latest.Index - barsAgo;
            if (!feed.Latest.HasBar || target < 0) return default(Reading);
            Reading value = snapshots[target % snapshots.Length];
            return value.HasBar && value.Index == target ? value : default(Reading);
        }

        #region Inputs
        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeThemeChoiceConverter))]
        [Display(Name = "Theme", GroupName = "01 Visual", Order = 0)]
        public string ThemeChoice { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Hover Tooltips", GroupName = "01 Visual", Order = 1)]
        public bool ShowHoverTips { get; set; }

        [NinjaScriptProperty]
        [Range(7, 50)]
        [Display(Name = "Momentum Length", GroupName = "02 Momentum Core", Order = 2)]
        public int MomLen { get; set; }

        [NinjaScriptProperty]
        [Range(2, 7)]
        [Display(Name = "Signal Length", GroupName = "02 Momentum Core", Order = 3)]
        public int MomSigLen { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Momentum", GroupName = "02 Momentum Core", Order = 4)]
        public bool ShowMom { get; set; }

        [NinjaScriptProperty]
        [Range(7, 50)]
        [Display(Name = "Flux Length", GroupName = "03 Directional Flux", Order = 5)]
        public int FluxLen { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Use Heiken Ashi Bias", GroupName = "03 Directional Flux", Order = 6)]
        public bool FluxHA { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Flux", GroupName = "03 Directional Flux", Order = 7)]
        public bool ShowFlux { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Squeeze", GroupName = "04 Squeeze Engine", Order = 8)]
        public bool ShowSqz { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Squeeze Release", GroupName = "04 Squeeze Engine", Order = 9)]
        public bool ShowSqzRelease { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Direction Predictor", GroupName = "04 Squeeze Engine", Order = 10)]
        public bool SqzPredictOn { get; set; }

        [NinjaScriptProperty]
        [Range(2, 10)]
        [Display(Name = "Predictor Lookback", GroupName = "04 Squeeze Engine", Order = 11)]
        public int SqzPredictLook { get; set; }

        [NinjaScriptProperty]
        [Range(1.0, 25.0)]
        [Display(Name = "Predictor Slope Threshold", GroupName = "04 Squeeze Engine", Order = 12)]
        public double SqzPredictThresh { get; set; }

        [NinjaScriptProperty]
        [Range(0.1, 2.0)]
        [Display(Name = "Tight Multiplier", GroupName = "04 Squeeze Engine", Order = 13)]
        public double SqzTightMult { get; set; }

        [NinjaScriptProperty]
        [Range(0.1, 2.0)]
        [Display(Name = "Mid Multiplier", GroupName = "04 Squeeze Engine", Order = 14)]
        public double SqzMidMult { get; set; }

        [NinjaScriptProperty]
        [Range(0.1, 2.0)]
        [Display(Name = "Loose Multiplier", GroupName = "04 Squeeze Engine", Order = 15)]
        public double SqzLooseMult { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeGaugeModeConverter))]
        [Display(Name = "Display Mode", GroupName = "05 Confluence Gauges", Order = 16)]
        public string GaugeMode { get; set; }

        [NinjaScriptProperty]
        [Range(10, 80)]
        [Display(Name = "Signal Threshold", GroupName = "05 Confluence Gauges", Order = 17)]
        public int ConfThresh { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Require Volume Confirmation", GroupName = "05 Confluence Gauges", Order = 18)]
        public bool VolConfOn { get; set; }

        [NinjaScriptProperty]
        [Range(5, 100)]
        [Display(Name = "Volume MA Length", GroupName = "05 Confluence Gauges", Order = 19)]
        public int VolMaLen { get; set; }

        [NinjaScriptProperty]
        [Range(10, 50)]
        [Display(Name = "Sensitivity", GroupName = "06 Divergence", Order = 20)]
        public int DivSens { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Regular Divergence", GroupName = "06 Divergence", Order = 21)]
        public bool DivRegOn { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Hidden Divergence", GroupName = "06 Divergence", Order = 22)]
        public bool DivHidOn { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Divergence Lines", GroupName = "06 Divergence", Order = 23)]
        public bool DivShowLines { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Divergence Labels", GroupName = "06 Divergence", Order = 24)]
        public bool DivShowLabels { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeDivLabelSizeConverter))]
        [Display(Name = "Label Size", GroupName = "06 Divergence", Order = 25)]
        public string DivLabelSize { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Smart Divergence Filter (AI)", GroupName = "06 Divergence", Order = 26)]
        public bool SdfOn { get; set; }

        [NinjaScriptProperty]
        [Range(1.0, 50.0)]
        [Display(Name = "Min Momentum Swing", GroupName = "06 Divergence", Order = 27)]
        public double SdfMinMom { get; set; }

        [NinjaScriptProperty]
        [Range(0.1, 5.0)]
        [Display(Name = "Min Price Swing (%)", GroupName = "06 Divergence", Order = 28)]
        public double SdfMinPct { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Require Flux Confirmation", GroupName = "06 Divergence", Order = 29)]
        public bool SdfFluxConf { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Regime", GroupName = "07 Trend Regime", Order = 30)]
        public bool RegimeOn { get; set; }

        [NinjaScriptProperty]
        [Range(5, 50)]
        [Display(Name = "ADX Length", GroupName = "07 Trend Regime", Order = 31)]
        public int RegimeLen { get; set; }

        [NinjaScriptProperty]
        [Range(15.0, 50.0)]
        [Display(Name = "Trend Threshold", GroupName = "07 Trend Regime", Order = 32)]
        public double RegimeTrendTh { get; set; }

        [NinjaScriptProperty]
        [Range(10.0, 25.0)]
        [Display(Name = "Range Threshold", GroupName = "07 Trend Regime", Order = 33)]
        public double RegimeRangeTh { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Auto-Adjust Signal Threshold", GroupName = "07 Trend Regime", Order = 34)]
        public bool RegimeAdaptive { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeBarModeConverter))]
        [Display(Name = "Bar Color Mode", GroupName = "08 Bar Coloring", Order = 35)]
        public string BarMode { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show MTF Panel", GroupName = "09 Multi-Timeframe", Order = 36)]
        public bool ShowMTF { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeMtfPresetConverter))]
        [Display(Name = "Timeframe Preset", GroupName = "09 Multi-Timeframe", Order = 37)]
        public string MtfPreset { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeMtfPosConverter))]
        [Display(Name = "MTF Panel Position", GroupName = "09 Multi-Timeframe", Order = 38)]
        public string MtfPos { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeMtfSizeConverter))]
        [Display(Name = "MTF Panel Text Size", GroupName = "09 Multi-Timeframe", Order = 39)]
        public string MtfSize { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Show Dashboard", GroupName = "10 Dashboard", Order = 40)]
        public bool ShowDash { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeDashPosConverter))]
        [Display(Name = "Dashboard Position", GroupName = "10 Dashboard", Order = 41)]
        public string DashPos { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeDashSizeConverter))]
        [Display(Name = "Dashboard Text Size", GroupName = "10 Dashboard", Order = 42)]
        public string DashSize { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeDashColorModeConverter))]
        [Display(Name = "Cell Color Mode", GroupName = "10 Dashboard", Order = 43)]
        public string DashColorMode { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Confluence Buy", GroupName = "11 Alerts", Order = 44)]
        public bool AlrtBuy { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Confluence Sell", GroupName = "11 Alerts", Order = 45)]
        public bool AlrtSell { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "TS Score Tier Change", GroupName = "11 Alerts", Order = 46)]
        public bool AlrtTsTier { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Momentum Cross Up", GroupName = "11 Alerts", Order = 47)]
        public bool AlrtMomUp { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Momentum Cross Down", GroupName = "11 Alerts", Order = 48)]
        public bool AlrtMomDn { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Flux Cross Up", GroupName = "11 Alerts", Order = 49)]
        public bool AlrtFluxUp { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Flux Cross Down", GroupName = "11 Alerts", Order = 50)]
        public bool AlrtFluxDn { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Bullish Swing", GroupName = "11 Alerts", Order = 51)]
        public bool AlrtSwingUp { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Bearish Swing", GroupName = "11 Alerts", Order = 52)]
        public bool AlrtSwingDn { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Strong Bull Confluence", GroupName = "11 Alerts", Order = 53)]
        public bool AlrtConfBull { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Strong Bear Confluence", GroupName = "11 Alerts", Order = 54)]
        public bool AlrtConfBear { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Weak Bull Confluence", GroupName = "11 Alerts", Order = 55)]
        public bool AlrtWeakBull { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Weak Bear Confluence", GroupName = "11 Alerts", Order = 56)]
        public bool AlrtWeakBear { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Tight Squeeze", GroupName = "11 Alerts", Order = 57)]
        public bool AlrtSqzTight { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Mid Squeeze", GroupName = "11 Alerts", Order = 58)]
        public bool AlrtSqzMid { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Loose Squeeze", GroupName = "11 Alerts", Order = 59)]
        public bool AlrtSqzLoose { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Alert on Regular Divergence", GroupName = "11 Alerts", Order = 60)]
        public bool AlrtDivReg { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Alert on Hidden Divergence", GroupName = "11 Alerts", Order = 61)]
        public bool AlrtDivHid { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Squeeze Release", GroupName = "11 Alerts", Order = 62)]
        public bool AlrtSqzRelease { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "MTF Aligned", GroupName = "11 Alerts", Order = 63)]
        public bool AlrtMtfAlign { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "MTF Divergence", GroupName = "11 Alerts", Order = 64)]
        public bool AlrtMtfDiv { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Regime Shift", GroupName = "11 Alerts", Order = 65)]
        public bool AlrtRegime { get; set; }
        #endregion
        private int lastAlertBar = -1;
        private void CheckAlerts(Reading r)
        {
            if (State != State.Realtime || !r.Confirmed || !r.PriceValid || lastAlertBar == r.Index) return;
            lastAlertBar = r.Index;
            if (AlrtBuy && r.Trade > 0) Notify(r, "Confluence buy");
            if (AlrtSell && r.Trade < 0) Notify(r, "Confluence sell");
            if (AlrtTsTier && r.ScoreChanged) Notify(r, "Score tier " + r.ScoreTier);
            if (AlrtMomUp && r.MomZero > 0) Notify(r, "Momentum above zero");
            if (AlrtMomDn && r.MomZero < 0) Notify(r, "Momentum below zero");
            if (AlrtFluxUp && r.FluxZero > 0) Notify(r, "Flux above zero");
            if (AlrtFluxDn && r.FluxZero < 0) Notify(r, "Flux below zero");
            if (AlrtSwingUp && r.Cross > 0) Notify(r, "Bullish swing");
            if (AlrtSwingDn && r.Cross < 0) Notify(r, "Bearish swing");
            if (r.BiasChanged)
            {
                if (AlrtConfBull && r.Strength == 2 && r.Bias > 0) Notify(r, "Strong bull");
                if (AlrtConfBear && r.Strength == 2 && r.Bias < 0) Notify(r, "Strong bear");
                if (AlrtWeakBull && r.Strength == 1 && r.Bias > 0) Notify(r, "Weak bull");
                if (AlrtWeakBear && r.Strength == 1 && r.Bias < 0) Notify(r, "Weak bear");
            }
            if (AlrtSqzTight && r.EnterTight) Notify(r, "Tight squeeze");
            if (AlrtSqzMid && r.EnterMid) Notify(r, "Mid squeeze");
            if (AlrtSqzLoose && r.EnterLoose) Notify(r, "Loose squeeze");
            if (AlrtDivReg && r.Regular > 0) Notify(r, "Regular bullish divergence");
            if (AlrtDivReg && r.Regular < 0) Notify(r, "Regular bearish divergence");
            if (AlrtDivHid && r.Hidden > 0) Notify(r, "Hidden bullish divergence");
            if (AlrtDivHid && r.Hidden < 0) Notify(r, "Hidden bearish divergence");
            if (AlrtSqzRelease && r.Released)
                Notify(r, "Release" + (SqzPredictOn ? " direction " + r.Prediction +
                    (r.SlopeValid ? ", slope " + r.ReleaseSlope.ToString("0.00") : "") : ""));
            if (AlrtMtfAlign && r.JustAligned) Notify(r, r.Alignment > 0 ? "MTF aligned up" : "MTF aligned down");
            if (AlrtMtfDiv && r.JustDiverged) Notify(r, r.MtfDivergence > 0 ? "Bull vs bearish frames" : "Bear vs bullish frames");
            if (AlrtRegime && r.RegimeChanged) Notify(r, "Regime " + r.Regime + ", ADX " + r.Adx.ToString("0.0"));
        }

        private void Notify(Reading r, string message)
        {
            string detail = message + " | Mom " + ReadingText(r.MomValid, r.Mom) +
                " | Flux " + ReadingText(r.FluxValid, r.Flux) + " | Score " + ReadingText(r.ScoreValid, r.Score);
            Alert("Artemis." + r.Index + "." + message, Priority.Medium, Name + " • " + detail,
                NinjaTrader.Core.Globals.InstallDir + @"\sounds\Alert1.wav", 0, Media.Brushes.Black, Media.Brushes.White);
        }

        // Visual data stays out of the calculation engine. Absolute indices are
        // stable when the chart scrolls or a delayed bar close replaces a preview.
        private struct PaintSample
        {
            public bool Present, HasMom, HasSignal, HasFlux, HasOverflow, Released, HasSlope;
            public double Mom, Signal, Flux, Overflow, Slope;
            public int Bias, Strength, Tier, Cross, Trade, Prediction, Threshold;
            public int Reg, Hid, RegBar, HidBar;
            public double RegSignal, HidSignal;
        }

        private readonly object paintLock = new object();
        private List<PaintSample> samples;
        private PaintSample[] visibleSamples;
        private Reading latestReading;
        private int latestIndex;
        private Media.SolidColorBrush[] palette;
        private bool lightPanel, gaugeBull, gaugeBear;

        private const int BullInk = 0, BearInk = 1, NeutralInk = 2, TightInk = 3,
            MidInk = 4, LooseInk = 5, ReleaseInk = 6, PanelInk = 7, WhiteInk = 8,
            QuietInk = 9, SoftBull = 10, SoftBear = 11, HeaderInk = 12, FooterInk = 13;

        private void ConfigureRendering()
        {
            IsOverlay = false;
            DrawOnPricePanel = false;
            PaintPriceMarkers = false;
            ShowTransparentPlotsInDataBox = true;
            BarsRequiredToPlot = 0;
            // Data Box plots. SharpDX handles the pane itself.
            AddPlot(Media.Brushes.Transparent, "Momentum");
            AddPlot(Media.Brushes.Transparent, "Momentum Sig");
            AddPlot(Media.Brushes.Transparent, "Flux");
            AddPlot(Media.Brushes.Transparent, "Flux Over");
        }

        private static Media.SolidColorBrush Frozen(int rgb, byte alpha = 255)
        {
            var brush = new Media.SolidColorBrush(Media.Color.FromArgb(alpha,
                (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            return brush;
        }

        private void LoadRendering()
        {
            // Pine 1.4.0 bull, bear, neutral, tight, mid, loose and release.
            int[] rgb;
            switch (ThemeChoice)
            {
                case "Amber":     rgb = new[] { 0xff9800, 0xe53935, 0x7986cb, 0x8b0000, 0xd84315, 0xff6f00, 0xff5252 }; break;
                case "Pastel":    rgb = new[] { 0x4fc3f7, 0x9575cd, 0xb0bec5, 0xab47bc, 0xce93d8, 0xe1bee7, 0xe040fb }; break;
                case "Cyber":     rgb = new[] { 0x00e676, 0xff1744, 0x757575, 0xf50057, 0xff4081, 0xff80ab, 0xff1744 }; break;
                case "Helios":    rgb = new[] { 0xffd600, 0xef5350, 0x9e9e9e, 0xe65100, 0xf57c00, 0xffb300, 0xff9100 }; break;
                case "Electric":  rgb = new[] { 0x00e5ff, 0xe040fb, 0x546e7a, 0xaa00ff, 0xd500f9, 0xea80fc, 0xd500f9 }; break;
                case "Candy":     rgb = new[] { 0x69F0AE, 0xFF4081, 0x455A64, 0xc51162, 0xe91e63, 0xf06292, 0xff4081 }; break;
                case "Bloomberg": rgb = new[] { 0xff8c00, 0x00b0ff, 0x5a5a5a, 0xff1100, 0xff5e00, 0xffa600, 0xff8400 }; break;
                case "Solar":     rgb = new[] { 0x859900, 0xdc322f, 0x586e75, 0xcb4b16, 0xb58900, 0x93a1a1, 0xff6f00 }; break;
                case "Royal":     rgb = new[] { 0xffd700, 0x6a0dad, 0x4a4458, 0x311b92, 0x4527a0, 0x7e57c2, 0xb388ff }; break;
                case "Emerald":   rgb = new[] { 0x00bfa5, 0xc62828, 0x546e7a, 0xff6f00, 0xffa000, 0xffd54f, 0xffea00 }; break;
                case "Midnight":  rgb = new[] { 0x0d47a1, 0xb71c1c, 0x546e7a, 0x1565c0, 0x1e88e5, 0x64b5f6, 0x448aff }; break;
                case "Graphite":  rgb = new[] { 0x1a1a1a, 0x757575, 0x9e9e9e, 0xcccccc, 0x888888, 0x555555, 0x1a1a1a }; break;
                default:          rgb = new[] { 0x00bcd4, 0xff6d00, 0x607d8b, 0xff1100, 0xff5e00, 0xffa600, 0xff9500 }; break;
            }
            lightPanel = ThemeChoice == "Midnight" || ThemeChoice == "Graphite";
            gaugeBull = GaugeMode == "Both" || GaugeMode == "Bull";
            gaugeBear = GaugeMode == "Both" || GaugeMode == "Bear";
            palette = new Media.SolidColorBrush[14];
            for (int i = 0; i < rgb.Length; ++i) palette[i] = Frozen(rgb[i]);
            palette[PanelInk] = lightPanel ? Frozen(0xfafafa) : Frozen(0x0f0f0f, 242);
            palette[WhiteInk] = Frozen(0xffffff);
            palette[QuietInk] = lightPanel ? Frozen(0x555555) : palette[NeutralInk];
            palette[SoftBull] = Frozen(rgb[0], 153);
            palette[SoftBear] = Frozen(rgb[1], 153);
            palette[HeaderInk] = Frozen(0xf0f0f0);
            palette[FooterInk] = Frozen(0xe8e8e8);
            latestIndex = -1;
            samples = new List<PaintSample>();
        }

        private void ResetRendering()
        {
            lock (paintLock)
            {
                samples.Clear();
                latestReading = default(Reading);
                latestIndex = -1;
            }
        }

        private static int TierInk(int tier)
        {
            return tier == 3 ? TightInk : tier == 2 ? MidInk : tier == 1 ? LooseInk : NeutralInk;
        }

        private static int SideInk(int dir)
        {
            return dir > 0 ? BullInk : dir < 0 ? BearInk : QuietInk;
        }

        private void RenderBar(Reading r, int barsAgo)
        {
            int index = CurrentBar - barsAgo;
            if (index < 0 || samples == null) return;
            Values[0][barsAgo] = r.Mom;
            Values[1][barsAgo] = r.Signal;
            Values[2][barsAgo] = r.Flux;
            Values[3][barsAgo] = r.Overflow;
            int color;
            switch (BarMode)
            {
                case "Momentum": color = Engine.CompareValue(r.Mom) > 0 ? BullInk : BearInk; break;
                case "Flux": color = Engine.CompareValue(r.Flux) > 0 ? BullInk : BearInk; break;
                case "Squeeze": color = TierInk(r.Tier); break;
                case "Confluence":
                    color = r.Bias == 0 ? NeutralInk : r.Strength == 2 ? SideInk(r.Bias)
                        : r.Bias > 0 ? SoftBull : SoftBear;
                    break;
                case "Slope": color = r.MomValid && r.SignalValid && Engine.CompareValue(r.Mom) > Engine.CompareValue(r.Signal) ? BullInk : BearInk; break;
                default: color = -1; break;
            }
            if (color >= 0) BarBrushes[barsAgo] = palette[color];
            var point = new PaintSample
            {
                Present = true, HasMom = r.MomValid, HasSignal = r.SignalValid, HasFlux = r.FluxValid,
                HasOverflow = r.OverflowValid, Released = r.Released, HasSlope = r.SlopeValid,
                Mom = r.Mom, Signal = r.Signal, Flux = r.Flux, Overflow = r.Overflow, Slope = r.ReleaseSlope,
                Bias = r.Bias, Strength = r.Strength, Tier = r.Tier, Cross = r.Cross, Trade = r.Trade,
                Prediction = r.Prediction, Threshold = r.Threshold,
                Reg = DivRegOn ? r.Regular : 0, Hid = DivHidOn ? r.Hidden : 0,
                RegBar = r.RegularBar, HidBar = r.HiddenBar,
                RegSignal = r.RegularSignal, HidSignal = r.HiddenSignal
            };
            lock (paintLock)
            {
                while (samples.Count <= index) samples.Add(default(PaintSample));
                samples[index] = point;
                if (index >= latestIndex)
                {
                    latestReading = r;
                    latestIndex = index;
                }
            }
        }

        public override void OnCalculateMinMax()
        {
            if (ChartBars == null || samples == null) return;
            double top = gaugeBull ? 90 : 8, bottom = gaugeBear ? -95 : -8;
            int first = Math.Max(ChartBars.FromIndex, 0), last = ChartBars.ToIndex;
            lock (paintLock)
            {
                for (int i = first; i <= Math.Min(last, latestIndex); i++)
                {
                    PaintSample p = samples[i];
                    if (ShowMom && p.HasMom) { top = Math.Max(top, p.Mom); bottom = Math.Min(bottom, p.Mom); }
                    if (ShowFlux && p.HasFlux) { top = Math.Max(top, p.Flux); bottom = Math.Min(bottom, p.Flux); }
                    if (p.HasSignal && (ShowMom || p.Reg != 0 || p.Hid != 0))
                    {
                        top = Math.Max(top, p.Signal);
                        bottom = Math.Min(bottom, p.Signal);
                    }
                }
            }
            MaxValue = top + 2;
            MinValue = bottom - 2;
        }

        // All GPU resources are local to a single render pass. Reuse the same
        // color brushes and text formats across every visible bar and table.
        private sealed class InkSet : IDisposable
        {
            private readonly D2.SolidColorBrush[] inks;
            private readonly Dictionary<int, DW.TextFormat> fonts = new Dictionary<int, DW.TextFormat>();
            public readonly D2.StrokeStyle Dashed;
            public readonly D2.RenderTarget Target;

            public InkSet(D2.RenderTarget target, Media.SolidColorBrush[] source)
            {
                Target = target;
                inks = new D2.SolidColorBrush[source.Length];
                try
                {
                    for (int i = 0; i < source.Length; ++i)
                    {
                        Media.Color c = source[i].Color;
                        inks[i] = new D2.SolidColorBrush(target,
                            new SharpDX.Color4(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f));
                    }
                    Dashed = new D2.StrokeStyle(NinjaTrader.Core.Globals.D2DFactory,
                        new D2.StrokeStyleProperties { DashStyle = D2.DashStyle.Dash });
                }
                catch { Dispose(); throw; }
            }

            public D2.Brush Ink(int color, float opacity = 1)
            {
                var brush = inks[color];
                brush.Opacity = opacity;
                return brush;
            }

            public void Text(string text, int size, int color, Box bounds,
                             DW.TextAlignment align = DW.TextAlignment.Center)
            {
                DW.TextFormat font;
                if (!fonts.TryGetValue(size, out font))
                {
                    font = new DW.TextFormat(NinjaTrader.Core.Globals.DirectWriteFactory, "Consolas", size);
                    font.ParagraphAlignment = DW.ParagraphAlignment.Center;
                    font.WordWrapping = DW.WordWrapping.NoWrap;
                    fonts.Add(size, font);
                }
                font.TextAlignment = align;
                Target.DrawText(text, font, bounds, Ink(color));
            }

            public void Dispose()
            {
                foreach (var brush in inks) if (brush != null) brush.Dispose();
                foreach (var font in fonts.Values) font.Dispose();
                if (Dashed != null) Dashed.Dispose();
            }
        }

        private float[] xPositions;
        private enum Band { FluxArea, OverflowArea, Ribbon }

        private static bool GetBand(PaintSample p, Band layer, out double value, out double baseline)
        {
            baseline = 0;
            if (layer == Band.Ribbon)
            {
                baseline = p.Signal;
                value = p.Mom;
                return p.HasMom && p.HasSignal;
            }
            if (layer == Band.FluxArea) { value = p.Flux; return p.HasFlux; }
            value = p.Overflow;
            return p.HasOverflow;
        }

        // Batch all quadrilaterals in one geometry per side, rather than
        // allocating a geometry for every segment. Do not bridge invalid data.
        private void Area(InkSet ink, ChartScale scale, int count, Band layer, float opacity)
        {
            using (var up = new D2.PathGeometry(NinjaTrader.Core.Globals.D2DFactory))
            using (var dn = new D2.PathGeometry(NinjaTrader.Core.Globals.D2DFactory))
            using (var upPath = up.Open())
            using (var dnPath = dn.Open())
            {
                double value, baseline;
                bool hasPrev = false;
                V2 prev = default(V2), prevBase = default(V2);
                for (int i = 0; i < count; i++)
                {
                    if (!GetBand(visibleSamples[i], layer, out value, out baseline))
                    {
                        hasPrev = false;
                        continue;
                    }
                    V2 point = new V2(xPositions[i], scale.GetYByValue(value));
                    V2 bottom = new V2(xPositions[i], scale.GetYByValue(baseline));
                    if (hasPrev)
                    {
                        var path = value > baseline ? upPath : dnPath;
                        path.BeginFigure(prev, D2.FigureBegin.Filled);
                        path.AddLine(point);
                        path.AddLine(bottom);
                        path.AddLine(prevBase);
                        path.EndFigure(D2.FigureEnd.Closed);
                    }
                    else if (layer == Band.OverflowArea)
                    {
                        RenderTarget.DrawLine(point, bottom, ink.Ink(value > 0 ? BullInk : BearInk, opacity), 1);
                    }
                    prev = point;
                    prevBase = bottom;
                    hasPrev = true;
                }
                upPath.Close();
                dnPath.Close();
                RenderTarget.FillGeometry(up, ink.Ink(BullInk, opacity));
                RenderTarget.FillGeometry(dn, ink.Ink(BearInk, opacity));
            }
        }

        private static int FontSizeOf(string setting)
        {
            return setting == "Tiny" ? 10 : setting == "Small" ? 12 : setting == "Large" ? 17 : 14;
        }

        private void Divergence(InkSet ink, ChartControl control, ChartScale scale, int index,
            float x, float y, int side, int anchor, double previous, bool hidden)
        {
            int color = SideInk(side);
            if (DivShowLines && anchor >= 0 && anchor < index)
            {
                V2 start = new V2(control.GetXByBarIndex(ChartBars, anchor), scale.GetYByValue(previous));
                RenderTarget.DrawLine(start, new V2(x, y), ink.Ink(color), 1, hidden ? ink.Dashed : null);
            }
            if (!DivShowLabels) return;
            int size = FontSizeOf(DivLabelSize);
            float height = size + 5;
            var rect = new Box(x - size, side > 0 ? y + 3 : y - height - 3, 2 * size, height);
            RenderTarget.FillRectangle(rect, ink.Ink(color));
            ink.Text((hidden ? "H" : "D") + Arrow(side), size, WhiteInk, rect);
            if (Hit(x, rect.Y + height / 2, size))
                tip = hidden
                    ? (side > 0 ? "Hidden bullish divergence\nPrice higher low, momentum lower low"
                                : "Hidden bearish divergence\nPrice lower high, momentum higher high")
                    : (side > 0 ? "Regular bullish divergence\nPrice lower low, momentum higher low"
                                : "Regular bearish divergence\nPrice higher high, momentum lower high");
        }

        private static string MarkerTip(PaintSample p)
        {
            return "\nMomentum " + ReadingText(p.HasMom, p.Mom) + "   Signal " + ReadingText(p.HasSignal, p.Signal)
                + "\nFlux " + ReadingText(p.HasFlux, p.Flux);
        }

        private void Markers(InkSet ink, ChartScale scale, PaintSample p, float x)
        {
            float y = scale.GetYByValue(0);
            if (p.Released && ShowSqzRelease)
            {
                ink.Text("✦", 15, ReleaseInk, new Box(x - 10, y - 10, 20, 20));
                if (p.Prediction != 0)
                    ink.Text(p.Prediction > 0 ? "▴" : "▾", 12, ReleaseInk,
                        new Box(x - 9, scale.GetYByValue(6 * p.Prediction) - 9, 18, 18));
                if (ShowHoverTips && Hit(x, y))
                    tip = "Squeeze release" + (SqzPredictOn ? " " + Arrow(p.Prediction)
                        + "\nSlope " + ReadingText(p.HasSlope, p.Slope) + "   Threshold ±"
                        + SqzPredictThresh.ToString("0.##") : "") + "\nCompression has ended.";
            }
            if (ShowMom && p.Cross != 0 && p.HasSignal)
            {
                float at = scale.GetYByValue(p.Signal);
                int color = SideInk(p.Cross);
                V2 center = new V2(x, at);
                RenderTarget.FillEllipse(new D2.Ellipse(center, 6, 6), ink.Ink(color, 0.35f));
                RenderTarget.FillEllipse(new D2.Ellipse(center, 2, 2), ink.Ink(color));
                if (ShowHoverTips && Hit(x, at))
                    tip = "Momentum cross " + Arrow(p.Cross) + MarkerTip(p);
            }
            if ((p.Trade > 0 && gaugeBear) || (p.Trade < 0 && gaugeBull))
            {
                float at = scale.GetYByValue(p.Trade > 0 ? -90 : 85);
                ink.Text(Arrow(p.Trade), 13, SideInk(p.Trade), new Box(x - 10, at - 10, 20, 20));
                if (ShowHoverTips && Hit(x, at))
                    tip = (p.Trade > 0 ? "Confluence buy ▲" : "Confluence sell ▼") + MarkerTip(p)
                        + "   Threshold " + (-p.Trade * p.Threshold);
            }
        }

        private void DrawSamples(InkSet ink, ChartControl control, ChartScale scale, int first, int count)
        {
            for (int i = 0; i < count; ++i)
                xPositions[i] = control.GetXByBarIndex(ChartBars, first + i);
            float zero = scale.GetYByValue(0);
            RenderTarget.DrawLine(new V2(ChartPanel.X, zero), new V2(ChartPanel.X + ChartPanel.W, zero),
                ink.Ink(NeutralInk, 0.5f), 1, ink.Dashed);
            if (ShowFlux)
            {
                Area(ink, scale, count, Band.FluxArea, 0.30f);
                Area(ink, scale, count, Band.OverflowArea, 0.60f);
            }
            if (ShowMom) Area(ink, scale, count, Band.Ribbon, 0.50f);
            float squeezeY = scale.GetYByValue(1), squeezeHeight = Math.Max(1, scale.GetYByValue(-1) - squeezeY);
            float bullY = scale.GetYByValue(75), bearY = scale.GetYByValue(-70);
            float bullHeight = Math.Max(1, scale.GetYByValue(70) - bullY);
            float bearHeight = Math.Max(1, scale.GetYByValue(-75) - bearY);
            for (int i = 0; i < count; i++)
            {
                PaintSample p = visibleSamples[i];
                if (!p.Present) continue;
                float x = xPositions[i];
                float left = i > 0 ? (x + xPositions[i - 1]) / 2 : x - (count > 1 ? xPositions[1] - x : 4) / 2;
                float right = i + 1 < count ? (x + xPositions[i + 1]) / 2 : x + (x - left);
                float width = Math.Max(1, right - left);
                if (ShowMom && i > 0 && p.HasMom && visibleSamples[i - 1].HasMom)
                {
                    var from = new V2(xPositions[i - 1], scale.GetYByValue(visibleSamples[i - 1].Mom));
                    RenderTarget.DrawLine(from, new V2(x, scale.GetYByValue(p.Mom)),
                        ink.Ink(p.HasSignal && Engine.CompareValue(p.Mom) > Engine.CompareValue(p.Signal) ? BullInk : BearInk), 2);
                }
                if (ShowSqz && p.Tier > 0)
                    RenderTarget.FillRectangle(new Box(left, squeezeY, width, squeezeHeight), ink.Ink(TierInk(p.Tier)));
                float alpha = p.Strength == 2 ? 1f : 0.6f;
                if (gaugeBull)
                    RenderTarget.FillRectangle(new Box(left, bullY, width, bullHeight),
                        p.Bias > 0 ? ink.Ink(BullInk, alpha) : ink.Ink(NeutralInk, 0.20f));
                if (gaugeBear)
                    RenderTarget.FillRectangle(new Box(left, bearY, width, bearHeight),
                        p.Bias < 0 ? ink.Ink(BearInk, alpha) : ink.Ink(NeutralInk, 0.20f));
            }
            for (int i = 0; i < count; i++)
            {
                PaintSample p = visibleSamples[i];
                float x = xPositions[i];
                if (p.Reg != 0 || p.Hid != 0)
                {
                    float y = scale.GetYByValue(p.Signal);
                    if (p.Reg != 0) Divergence(ink, control, scale, first + i, x, y, p.Reg, p.RegBar, p.RegSignal, false);
                    if (p.Hid != 0) Divergence(ink, control, scale, first + i, x, y, p.Hid, p.HidBar, p.HidSignal, true);
                }
                if (p.Released || p.Cross != 0 || p.Trade != 0) Markers(ink, scale, p, x);
            }
        }

        private static string Arrow(int sign)
        {
            return sign > 0 ? "▲" : sign < 0 ? "▼" : "■";
        }

        private static string ReadingText(bool valid, double value)
        {
            return valid ? value.ToString("0.##") : "—";
        }

        private struct DashboardRow
        {
            public string Name, Value;
            public int Color;
            public DashboardRow(string name, string value, int color)
            {
                Name = name;
                Value = value;
                Color = color;
            }
        }

        private Box mainTableBounds;
        private void Table(InkSet ink, DashboardRow[] rows, string position, string size, bool mtf)
        {
            bool directional = DashColorMode == "Directional";
            int font = FontSizeOf(size);
            float rowHeight = font + 7, height = rows.Length * rowHeight;
            float width = font * (mtf ? 17f : 20f) + 20;
            float x = ChartPanel.X + (position.EndsWith("Right") ? ChartPanel.W - width - 6 : 6);
            float y = ChartPanel.Y + (position.StartsWith("Top") ? 6
                : position.StartsWith("Middle") ? (ChartPanel.H - height) / 2 : ChartPanel.H - height - 6);
            // Keep both panels readable when the oscillator pane is short.
            if (!mtf) mainTableBounds = new Box(x, y, width, height);
            else if (ShowDash && y < mainTableBounds.Bottom && y + height > mainTableBounds.Top
                && x < mainTableBounds.Right && x + width > mainTableBounds.Left)
            {
                float offset = position.EndsWith("Right") ? mainTableBounds.Left - width - 6 : mainTableBounds.Right + 6;
                if (offset >= ChartPanel.X && offset + width <= ChartPanel.X + ChartPanel.W) x = offset;
            }
            float split = x + width * (mtf ? 0.51f : 0.48f);
            float border = lightPanel ? 0.6f : 0.8f;
            RenderTarget.FillRectangle(new Box(x, y, width, height), ink.Ink(PanelInk));
            for (int i = 0; i < rows.Length; ++i)
            {
                DashboardRow row = rows[i];
                float top = y + i * rowHeight;
                int color = directional ? row.Color : BullInk;
                if (i == 0 || i == rows.Length - 1)
                    RenderTarget.FillRectangle(new Box(x, top, width, rowHeight),
                        lightPanel ? ink.Ink(i == 0 ? HeaderInk : FooterInk) : ink.Ink(BullInk, 0.1f));
                ink.Text(row.Name, font, mtf && i == 0 ? color : BullInk,
                    new Box(x + 5, top, split - x - 10, rowHeight), DW.TextAlignment.Leading);
                ink.Text(row.Value, font, color, new Box(split + 5, top, x + width - split - 10, rowHeight),
                    DW.TextAlignment.Trailing);
                if (i > 0)
                    RenderTarget.DrawLine(new V2(x, top), new V2(x + width, top), ink.Ink(BullInk, border), 1);
            }
            RenderTarget.DrawLine(new V2(split, y), new V2(split, y + height), ink.Ink(BullInk, border), 1);
            RenderTarget.DrawRectangle(new Box(x, y, width, height), ink.Ink(BullInk, border), 1);
        }

        private void MainPanel(InkSet ink, Reading r, PaintSample prior, int index)
        {
            int bias = r.Bias;
            string confluence = bias == 0 ? "NONE" :
                (r.Strength == 2 ? "STRONG " : "WEAK ") + (bias > 0 ? "BULL" : "BEAR");
            int scoreSide = !r.ScoreValid ? 0 : r.Score >= 60 ? 1 : r.Score <= 40 ? -1 : 0;
            string score = !r.ScoreValid ? "—" : r.Score.ToString("0") + " " + Arrow(scoreSide) +
                (r.Score >= 75 ? " STRONG BULL" : r.Score >= 60 ? " BULL" : r.Score >= 40 ? " NEUTRAL"
                 : r.Score >= 25 ? " BEAR" : " STRONG BEAR");
            int div = r.LastDivBar >= 0 && index - r.LastDivBar <= 50 ? r.LastDivDirection : 0;
            int slope = r.MomValid && r.SignalValid ? Engine.CompareValue(r.Mom).CompareTo(Engine.CompareValue(r.Signal)) : 0;
            string mom = ReadingText(r.MomValid, r.Mom) +
                (r.MomValid && prior.HasMom ? " " + Arrow(Engine.CompareValue(r.Mom).CompareTo(Engine.CompareValue(prior.Mom))) : "");
            string flux = ReadingText(r.FluxValid, r.Flux) +
                (r.FluxValid && prior.HasFlux ? " " + Arrow(Engine.CompareValue(r.Flux).CompareTo(Engine.CompareValue(prior.Flux))) : "");
            var rows = new DashboardRow[RegimeOn ? 9 : 8];
            int n = 0;
            rows[n++] = new DashboardRow("Artemis Squeeze", Arrow(bias) + " " +
                (bias == 0 ? "NEUTRAL" : confluence), SideInk(bias));
            rows[n++] = new DashboardRow("TS Score", score, SideInk(scoreSide));
            if (RegimeOn)
            {
                string regime = !r.RegimeValid ? "—" : r.Regime == 2 ? "▲ TRENDING UP"
                    : r.Regime == -2 ? "▼ TRENDING DOWN" : r.Regime == 1 ? "▣ RANGING" : "▤ TRANSITION";
                rows[n++] = new DashboardRow("Regime", regime, SideInk(Math.Abs(r.Regime) == 2 ? r.Regime : 0));
            }
            rows[n++] = new DashboardRow("Momentum", mom, SideInk(Math.Sign(Engine.CompareValue(r.Mom))));
            rows[n++] = new DashboardRow("Flux", flux, SideInk(Math.Sign(Engine.CompareValue(r.Flux))));
            rows[n++] = new DashboardRow("Squeeze", r.Tier == 3 ? "TIGHT" : r.Tier == 2 ? "MID"
                : r.Tier == 1 ? "LOOSE" : "—", r.Tier == 0 ? QuietInk : TierInk(r.Tier));
            rows[n++] = new DashboardRow("Confluence", confluence, SideInk(bias));
            rows[n++] = new DashboardRow("Div", div == 0 ? "—" : Arrow(div) + (r.LastDivHidden ? " HID" : " REG"),
                SideInk(div));
            rows[n] = new DashboardRow("Slope", slope == 0 ? "■ FLAT" : slope > 0 ? "▲ UP" : "▼ DOWN", SideInk(slope));
            Table(ink, rows, DashPos, DashSize, false);
        }

        private void FramePanel(InkSet ink, Reading r)
        {
            var rows = new DashboardRow[5];
            bool any = false;
            for (int i = 0; i < 4; ++i)
            {
                var f = r.Frame(i);
                any |= f.Eligible;
                string tag = !f.Eligible ? "— n/a" : !f.Valid ? "—" : f.Bias == 0 ? "◈ NEUTRAL"
                    : Arrow(f.Bias) + (f.Strength == 2 ? " STRONG" : " WEAK");
                rows[i + 1] = new DashboardRow(f.Label ?? "—", tag, SideInk(f.Valid && f.Eligible ? f.Bias : 0));
            }
            rows[0] = new DashboardRow("MTF Confluence", !any ? "◈ N/A" : r.Alignment > 0 ? "▲▲▲▲ ALIGNED"
                : r.Alignment < 0 ? "▼▼▼▼ ALIGNED" : "◈ MIXED", SideInk(r.Alignment));
            Table(ink, rows, MtfPos, MtfSize, true);
        }

        // WPF sends mouse coordinates in logical units. Direct2D and ChartScale
        // use physical pixels. Hit-test against the latest rendered markers.
        private ChartControl hoverControl;
        private readonly List<Box> hoverZones = new List<Box>();
        private int hoverIndex = -1;
        private float mouseX = -100, mouseY = -100;
        private string tip;

        private bool Hit(float x, float y, float radius = 8)
        {
            if (hoverControl == null) return false;
            hoverZones.Add(new Box(x - radius, y - radius, radius * 2, radius * 2));
            return Math.Abs(mouseX - x) <= radius && Math.Abs(mouseY - y) <= radius;
        }

        private void ChartMouse(object sender, System.Windows.Input.MouseEventArgs e)
        {
            var control = sender as ChartControl;
            if (control == null || control != hoverControl) return;
            var source = System.Windows.PresentationSource.FromVisual(control);
            if (source == null || source.CompositionTarget == null) return;
            var point = source.CompositionTarget.TransformToDevice.Transform(e.GetPosition(control));
            mouseX = control.IsMouseOver ? (float)point.X : -100;
            mouseY = control.IsMouseOver ? (float)point.Y : -100;
            int next = -1;
            for (int i = hoverZones.Count - 1; i >= 0; --i)
            {
                Box rect = hoverZones[i];
                if (mouseX >= rect.Left && mouseX <= rect.Right && mouseY >= rect.Top && mouseY <= rect.Bottom)
                {
                    next = i;
                    break;
                }
            }
            if (next == hoverIndex) return;
            hoverIndex = next;
            ForceRefresh();
        }

        private void DisposeRendering()
        {
            ChartControl control = hoverControl;
            hoverControl = null;
            if (control == null) return;
            control.Dispatcher.InvokeAsync(new Action(() =>
            {
                control.MouseMove -= ChartMouse;
                control.MouseLeave -= ChartMouse;
            }));
        }

        protected override void OnRender(ChartControl chartControl, ChartScale chartScale)
        {
            if (chartControl == null || chartScale == null || ChartBars == null || ChartPanel == null
                || RenderTarget == null || samples == null || IsInHitTest) return;
            int first = Math.Max(0, ChartBars.FromIndex - 1), last = ChartBars.ToIndex;
            int count, index;
            Reading reading;
            PaintSample previous;
            lock (paintLock)
            {
                index = latestIndex;
                count = Math.Min(last, index) - first + 1;
                if (count <= 0) return;
                if (visibleSamples == null || visibleSamples.Length < count)
                {
                    visibleSamples = new PaintSample[count + 128];
                    xPositions = new float[count + 128];
                }
                samples.CopyTo(first, visibleSamples, 0, count);
                reading = latestReading;
                previous = index > 0 ? samples[index - 1] : default(PaintSample);
            }
            if ((ShowHoverTips || DivShowLabels) && hoverControl == null && State != State.Terminated
                && chartControl.Dispatcher.CheckAccess())
            {
                hoverControl = chartControl;
                chartControl.MouseMove += ChartMouse;
                chartControl.MouseLeave += ChartMouse;
            }
            tip = null;
            hoverZones.Clear();
            using (var ink = new InkSet(RenderTarget, palette))
            {
                DrawSamples(ink, chartControl, chartScale, first, count);
                if (ShowDash) MainPanel(ink, reading, previous, index);
                if (ShowMTF) FramePanel(ink, reading);
                if (tip != null)
                {
                    float width = 289, height = 64;
                    float x = Math.Max(ChartPanel.X, Math.Min(mouseX + 10, ChartPanel.X + ChartPanel.W - width));
                    float y = Math.Max(ChartPanel.Y, Math.Min(mouseY + 12, ChartPanel.Y + ChartPanel.H - height));
                    var rect = new Box(x, y, width, height);
                    RenderTarget.FillRectangle(rect, ink.Ink(PanelInk));
                    RenderTarget.DrawRectangle(rect, ink.Ink(BullInk), 1);
                    ink.Text(tip, 12, BullInk, rect);
                }
            }
        }
    }

    public sealed class ArtemisSqueezeThemeChoiceConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Tropic", "Amber", "Pastel", "Cyber", "Helios", "Electric", "Candy", "Bloomberg", "Solar", "Royal", "Emerald", "Midnight", "Graphite" });
        }
    }

    public sealed class ArtemisSqueezeGaugeModeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Both", "Bull", "Bear", "None" });
        }
    }

    public sealed class ArtemisSqueezeDivLabelSizeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Tiny", "Small", "Normal", "Large" });
        }
    }

    public sealed class ArtemisSqueezeBarModeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "None", "Momentum", "Flux", "Squeeze", "Confluence", "Slope" });
        }
    }

    public sealed class ArtemisSqueezeMtfPresetConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Scalp", "Intraday", "Swing", "Position", "Crypto", "Forex" });
        }
    }

    public sealed class ArtemisSqueezeMtfPosConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Top Right", "Top Left", "Middle Right", "Middle Left", "Bottom Right", "Bottom Left" });
        }
    }

    public sealed class ArtemisSqueezeMtfSizeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Tiny", "Small", "Normal", "Large" });
        }
    }

    public sealed class ArtemisSqueezeDashPosConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Top Right", "Top Left", "Middle Right", "Middle Left", "Bottom Right", "Bottom Left" });
        }
    }

    public sealed class ArtemisSqueezeDashSizeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Tiny", "Small", "Normal", "Large" });
        }
    }

    public sealed class ArtemisSqueezeDashColorModeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Uniform", "Directional" });
        }
    }
}
