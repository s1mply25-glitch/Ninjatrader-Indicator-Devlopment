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

#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
    public class ArtemisSqueezeData : Indicator
    {
        private Feed feed;
        private Reading[] snapshots;

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "ArtemisSqueezeData";
                Description = "Artemis Squeeze Momentum 1.4.0 by a_jabbaroff — strategy data";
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
                IsOverlay = true;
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

            }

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

            }
            if (feed.FinalizePrevious(index)) Publish(feed.Closed, 1);
            Publish(feed.Primary(index, candle, closed), 0);
        }

        private void Publish(Reading r, int barsAgo)
        {
            snapshots[r.Index % snapshots.Length] = r;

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
        [Browsable(false), XmlIgnore]
        public string ThemeChoice { get; set; }

        [Browsable(false), XmlIgnore]
        public bool ShowHoverTips { get; set; }

        [NinjaScriptProperty]
        [Range(7, 50)]
        [Display(Name = "Momentum Length", GroupName = "02 Momentum Core", Order = 2)]
        public int MomLen { get; set; }

        [NinjaScriptProperty]
        [Range(2, 7)]
        [Display(Name = "Signal Length", GroupName = "02 Momentum Core", Order = 3)]
        public int MomSigLen { get; set; }

        [Browsable(false), XmlIgnore]
        public bool ShowMom { get; set; }

        [NinjaScriptProperty]
        [Range(7, 50)]
        [Display(Name = "Flux Length", GroupName = "03 Directional Flux", Order = 5)]
        public int FluxLen { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Use Heiken Ashi Bias", GroupName = "03 Directional Flux", Order = 6)]
        public bool FluxHA { get; set; }

        [Browsable(false), XmlIgnore]
        public bool ShowFlux { get; set; }

        [Browsable(false), XmlIgnore]
        public bool ShowSqz { get; set; }

        [Browsable(false), XmlIgnore]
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

        [Browsable(false), XmlIgnore]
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

        [Browsable(false), XmlIgnore]
        public bool DivShowLines { get; set; }

        [Browsable(false), XmlIgnore]
        public bool DivShowLabels { get; set; }

        [Browsable(false), XmlIgnore]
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

        [Browsable(false), XmlIgnore]
        public string BarMode { get; set; }

        [Browsable(false), XmlIgnore]
        public bool ShowMTF { get; set; }

        [NinjaScriptProperty]
        [TypeConverter(typeof(ArtemisSqueezeDataMtfPresetConverter))]
        [Display(Name = "Timeframe Preset", GroupName = "09 Multi-Timeframe", Order = 37)]
        public string MtfPreset { get; set; }

        [Browsable(false), XmlIgnore]
        public string MtfPos { get; set; }

        [Browsable(false), XmlIgnore]
        public string MtfSize { get; set; }

        [Browsable(false), XmlIgnore]
        public bool ShowDash { get; set; }

        [Browsable(false), XmlIgnore]
        public string DashPos { get; set; }

        [Browsable(false), XmlIgnore]
        public string DashSize { get; set; }

        [Browsable(false), XmlIgnore]
        public string DashColorMode { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtBuy { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtSell { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtTsTier { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtMomUp { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtMomDn { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtFluxUp { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtFluxDn { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtSwingUp { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtSwingDn { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtConfBull { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtConfBear { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtWeakBull { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtWeakBear { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtSqzTight { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtSqzMid { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtSqzLoose { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtDivReg { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtDivHid { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtSqzRelease { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtMtfAlign { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtMtfDiv { get; set; }

        [Browsable(false), XmlIgnore]
        public bool AlrtRegime { get; set; }
        #endregion

    }

    public sealed class ArtemisSqueezeDataMtfPresetConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new string[] { "Scalp", "Intraday", "Swing", "Position", "Crypto", "Forex" });
        }
    }
}
