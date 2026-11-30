using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace StinkJars.Deployment
{
    public sealed class DeploymentPanel : FrameworkElement
    {
        internal const double DesignWidth = 1280, DesignHeight = 756;
        private readonly DispatcherTimer clock;
        private string lastClock;
        private string terminalClock;
        public bool IsPreview { get; set; }
        public bool IsBootArtwork { get; set; }

        private static DependencyProperty Reading(string name)
        {
            return DependencyProperty.Register(name, typeof(string), typeof(DeploymentPanel),
                new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));
        }

        public static readonly DependencyProperty SequenceNameProperty = Reading("SequenceName");
        public string SequenceName
        {
            get { return (string)GetValue(SequenceNameProperty); }
            set { SetValue(SequenceNameProperty, value); }
        }

        public static readonly DependencyProperty ActionNameProperty = Reading("ActionName");
        public string ActionName
        {
            get { return (string)GetValue(ActionNameProperty); }
            set { SetValue(ActionNameProperty, value); }
        }

        public static readonly DependencyProperty EngineIndexProperty = Reading("EngineIndex");
        public string EngineIndex
        {
            get { return (string)GetValue(EngineIndexProperty); }
            set { SetValue(EngineIndexProperty, value); }
        }

        public static readonly DependencyProperty AlternateIndexProperty = Reading("AlternateIndex");
        public string AlternateIndex
        {
            get { return (string)GetValue(AlternateIndexProperty); }
            set { SetValue(AlternateIndexProperty, value); }
        }

        public static readonly DependencyProperty EngineSizeProperty = Reading("EngineSize");
        public string EngineSize
        {
            get { return (string)GetValue(EngineSizeProperty); }
            set { SetValue(EngineSizeProperty, value); }
        }

        public static readonly DependencyProperty HostIndexProperty = Reading("HostIndex");
        public string HostIndex
        {
            get { return (string)GetValue(HostIndexProperty); }
            set { SetValue(HostIndexProperty, value); }
        }

        public static readonly DependencyProperty HostSizeProperty = Reading("HostSize");
        public string HostSize
        {
            get { return (string)GetValue(HostSizeProperty); }
            set { SetValue(HostSizeProperty, value); }
        }

        public static readonly DependencyProperty StatusProperty = Reading("Status");
        public string Status
        {
            get { return (string)GetValue(StatusProperty); }
            set { SetValue(StatusProperty, value); }
        }

        public static readonly DependencyProperty InPEProperty = Reading("InPE");
        public string InPE
        {
            get { return (string)GetValue(InPEProperty); }
            set { SetValue(InPEProperty, value); }
        }

        public static readonly DependencyProperty HostElapsedProperty = Reading("HostElapsed");
        public string HostElapsed
        {
            get { return (string)GetValue(HostElapsedProperty); }
            set { SetValue(HostElapsedProperty, value); }
        }

        public static readonly DependencyProperty StartUtcProperty = Reading("StartUtc");
        public string StartUtc
        {
            get { return (string)GetValue(StartUtcProperty); }
            set { SetValue(StartUtcProperty, value); }
        }

        public static readonly DependencyProperty TargetNameProperty = Reading("TargetName");
        public string TargetName
        {
            get { return (string)GetValue(TargetNameProperty); }
            set { SetValue(TargetNameProperty, value); }
        }

        public static readonly DependencyProperty MachineNameProperty = Reading("MachineName");
        public string MachineName
        {
            get { return (string)GetValue(MachineNameProperty); }
            set { SetValue(MachineNameProperty, value); }
        }

        public static readonly DependencyProperty ModelProperty = Reading("Model");
        public string Model
        {
            get { return (string)GetValue(ModelProperty); }
            set { SetValue(ModelProperty, value); }
        }

        public static readonly DependencyProperty StockModelProperty = Reading("StockModel");
        public string StockModel
        {
            get { return (string)GetValue(StockModelProperty); }
            set { SetValue(StockModelProperty, value); }
        }

        public static readonly DependencyProperty CpuProperty = Reading("Cpu");
        public string Cpu
        {
            get { return (string)GetValue(CpuProperty); }
            set { SetValue(CpuProperty, value); }
        }

        public static readonly DependencyProperty RamProperty = Reading("Ram");
        public string Ram
        {
            get { return (string)GetValue(RamProperty); }
            set { SetValue(RamProperty, value); }
        }

        public static readonly DependencyProperty DiskProperty = Reading("Disk");
        public string Disk
        {
            get { return (string)GetValue(DiskProperty); }
            set { SetValue(DiskProperty, value); }
        }

        public static readonly DependencyProperty SerialProperty = Reading("Serial");
        public string Serial
        {
            get { return (string)GetValue(SerialProperty); }
            set { SetValue(SerialProperty, value); }
        }

        public static readonly DependencyProperty StockSerialProperty = Reading("StockSerial");
        public string StockSerial
        {
            get { return (string)GetValue(StockSerialProperty); }
            set { SetValue(StockSerialProperty, value); }
        }

        public static readonly DependencyProperty FailedActionProperty = Reading("FailedAction");
        public string FailedAction
        {
            get { return (string)GetValue(FailedActionProperty); }
            set { SetValue(FailedActionProperty, value); }
        }

        public static readonly DependencyProperty FailedCodeProperty = Reading("FailedCode");
        public string FailedCode
        {
            get { return (string)GetValue(FailedCodeProperty); }
            set { SetValue(FailedCodeProperty, value); }
        }

        public DeploymentPanel()
        {
            Focusable = false;
            IsHitTestVisible = false;
            clock = new DispatcherTimer(DispatcherPriority.Background);
            clock.Interval = TimeSpan.FromSeconds(1);
            clock.Tick += delegate
            {
                if (IsVisible && !IsBootArtwork && terminalClock == null && ElapsedText() != lastClock) InvalidateVisual();
            };
            Loaded += delegate { clock.Start(); };
            Unloaded += delegate { clock.Stop(); };
            IsVisibleChanged += delegate { if (!IsVisible) terminalClock = null; };
        }

        protected override Size MeasureOverride(Size available)
        {
            return new Size(Double.IsInfinity(available.Width) ? DesignWidth : available.Width,
                Double.IsInfinity(available.Height) ? DesignHeight : available.Height);
        }

        private string ElapsedText()
        {
            return Readings.Clock(HostElapsed, StartUtc, DateTimeOffset.UtcNow);
        }

        protected override void OnRender(DrawingContext d)
        {
            base.OnRender(d);
            d.DrawRectangle(Ink.Color(Ink.Base), null, new Rect(RenderSize));
            double scale = Math.Min(ActualWidth / DesignWidth, ActualHeight / DesignHeight);
            if (scale <= 0) return;
            d.PushTransform(new TranslateTransform((ActualWidth - DesignWidth * scale) / 2,
                (ActualHeight - DesignHeight * scale) / 2));
            d.PushTransform(new ScaleTransform(scale, scale));

            if (IsBootArtwork)
            {
                DrawBootArtwork(d);
                d.Pop();
                d.Pop();
                return;
            }
            StepReading step = StepReading.From(EngineIndex, AlternateIndex, EngineSize, HostIndex, HostSize);
            RunState state = Readings.State(Status, ActionName, step);
            int? percent = StepReading.Percent(step, state);
            string accent = state == RunState.Failed ? "#EDAE7C" : Ink.Lime;
            DrawHeader(d, state, accent);
            DrawProgress(d, step, state, percent, accent);
            Instrument.Draw(d, percent, state == RunState.Failed);
            DrawInventory(d);
            d.Pop();
            d.Pop();
        }

        private static void DrawBootArtwork(DrawingContext d)
        {
            Ink.BrandMark(d, 60, 29);
            Ink.Text(d, "Mathias's Stink Jars", 122, 29, 29, Ink.Paper, Ink.Sans, FontWeights.SemiBold, 610, 1);
            Ink.Line(d, 60, 95, 1220, 95, Ink.Rule, 1);
            Ink.Box(d, 60, 208, 20, 3, Ink.Lime);
            Ink.Label(d, "NETWORK BOOT", 91, 201, Ink.Muted);
            Ink.Text(d, "Waiting for the\ntask sequence", 56, 251, 63, Ink.Paper, Ink.Display, FontWeights.SemiBold, 670, 2);
            Ink.Line(d, 60, 539, 1220, 539, Ink.Rule, 1);
            Instrument.Draw(d, null, false);
        }

        private void DrawHeader(DrawingContext d, RunState state, string accent)
        {
            Ink.BrandMark(d, 60, 29);
            Ink.Text(d, "Mathias's Stink Jars", 122, 29, 29, Ink.Paper, Ink.Sans, FontWeights.SemiBold, 510, 1);
            bool pe;
            string stage = Boolean.TryParse(InPE, out pe) ? (pe ? "WINDOWS PE" : "WINDOWS") : "DEPLOYMENT";
            if (state == RunState.Complete) stage = "COMPLETE";
            if (state == RunState.Failed) stage = "FAILED";
            if (state == RunState.Waiting) stage = "STANDBY";
            d.DrawRoundedRectangle(Ink.Color("#1B251D"), Ink.Stroke("#40533F", 1), new Rect(852, 35, 145, 31), 15, 15);
            d.DrawEllipse(Ink.Color(accent), null, new Point(870, 50.5), 3.3, 3.3);
            Ink.Label(d, stage, 882, 43.5, accent);
            Ink.Line(d, 1025, 31, 1025, 73, Ink.Rule, 1);
            Ink.Label(d, "ELAPSED TIME", 1050, 24, Ink.Muted);
            bool terminal = state == RunState.Complete || state == RunState.Failed;
            if (!terminal) terminalClock = null;
            lastClock = terminalClock ?? ElapsedText();
            if (terminal && lastClock != "--:--:--") terminalClock = lastClock;
            Ink.Text(d, lastClock, 1049, 42, 26, Ink.Paper, Ink.Mono, FontWeights.Normal, 173, 1);
            Ink.Line(d, 60, 95, 1220, 95, Ink.Rule, 1);
        }

        private void DrawProgress(DrawingContext d, StepReading step, RunState state, int? percent, string accent)
        {
            Ink.Box(d, 60, 127, 20, 3, accent);
            Ink.Label(d, state == RunState.Failed ? "INSTALLATION STOPPED" : "INSTALLATION PROGRESS", 91, 120, Ink.Muted);
            string number = percent.HasValue ? percent.Value.ToString(CultureInfo.InvariantCulture) : (state == RunState.Failed ? "!" : "—");
            double numeralWidth = Ink.Text(d, number, 53, 137, 127, Ink.Paper, Ink.Display, FontWeights.SemiBold, 340, 1);
            if (percent.HasValue) Ink.Text(d, "%", 61 + numeralWidth, 183, 55, accent, Ink.Display, FontWeights.Normal, 80, 1);

            const int count = 40;
            const double left = 60, top = 286, width = 645, gap = 3, height = 10;
            double cell = (width - (count - 1) * gap) / count;
            double extent = width * (percent ?? 0) / 100.0;
            for (int i = 0; i < count; ++i)
            {
                double x = i * (cell + gap);
                Ink.Box(d, left + x, top, cell, height, "#344336");
                double filled = Math.Max(0, Math.Min(cell, extent - x));
                if (filled > 0) Ink.Box(d, left + x, top, filled, height, accent);
            }

            string stepLabel = step == null ? "" : String.Format(CultureInfo.InvariantCulture, "STEP {0} / {1}", step.Index, step.Count);
            Ink.Label(d, state == RunState.Failed ? "FAILED TASK" : "CURRENT TASK", 60, 328, Ink.Muted);
            if (state == RunState.Installing) Ink.Text(d, stepLabel, 529, 326, 15, accent, Ink.Mono, FontWeights.Normal, 185, 1);
            string action;
            switch (state)
            {
                case RunState.Complete: action = "Installation complete"; break;
                case RunState.Failed: action = Readings.First(FailedAction, "Deployment failed"); break;
                case RunState.Waiting: action = "Waiting for task sequence"; break;
                default: action = Readings.First(ActionName, "Waiting for step details"); break;
            }
            Ink.Fit(d, action, 57, 350, 655, 98, 39, 23, Ink.Paper, FontWeights.SemiBold);
            string context = Readings.First(SequenceName, "Awaiting deployment policy");
            bool hasErrorCode = state == RunState.Failed && !String.IsNullOrWhiteSpace(FailedCode);
            Ink.Label(d, hasErrorCode ? "ERROR CODE" : "TASK SEQUENCE", 60, 459, Ink.Faint);
            Ink.Text(d, hasErrorCode ? FailedCode : context, 59, 478, 19, Ink.Muted, Ink.Sans, FontWeights.Normal, 651, 1);
        }

        private void DrawInventory(DrawingContext d)
        {
            Ink.Line(d, 60, 539, 1220, 539, Ink.Rule, 1);
            Ink.Path(d, "M 64,564 H 80 V 578 H 64 Z M 68,568 H 76 V 574 H 68 Z M 61,568 H 64 M 61,574 H 64 M 80,568 H 83 M 80,574 H 83 M 68,561 V 564 M 76,561 V 564 M 68,578 V 581 M 76,578 V 581", null, Ink.Stroke(Ink.Lime, 1.5));
            Ink.Text(d, "Device hardware", 94, 553, 25, Ink.Paper, Ink.Sans, FontWeights.SemiBold, 500, 1);
            Metric(d, 60, 287, "MODEL", Readings.First(Model, StockModel));
            Metric(d, 384, 315, "PROCESSOR", Cpu);
            Metric(d, 748, 153, "MEMORY", Ram);
            Metric(d, 947, 272, "PHYSICAL STORAGE", Disk);
            Ink.Line(d, 360, 609, 360, 668, Ink.Rule, 1);
            Ink.Line(d, 722, 609, 722, 668, Ink.Rule, 1);
            Ink.Line(d, 922, 609, 922, 668, Ink.Rule, 1);

            Ink.Line(d, 60, 693, 1220, 693, Ink.Rule, 1);
            Ink.Label(d, "DEVICE", 60, 713, Ink.Faint);
            Ink.Text(d, Readings.First(TargetName, MachineName, "Unavailable"), 126, 708, 17, Ink.Paper, Ink.Mono, FontWeights.Normal, 329, 1);
            Ink.Line(d, 465, 710, 465, 731, Ink.Rule, 1);
            Ink.Label(d, "SERIAL", 486, 713, Ink.Faint);
            Ink.Text(d, Readings.First(Serial, StockSerial, "Unavailable"), 553, 708, 17, Ink.Paper, Ink.Mono, FontWeights.Normal, 390, 1);
            if (IsPreview) Ink.Label(d, "SAMPLE DATA", 1118, 713, Ink.Muted);
        }

        private static void Metric(DrawingContext d, double x, double width, string label, string value)
        {
            Ink.Label(d, label, x, 602, Ink.Faint);
            bool available = !String.IsNullOrWhiteSpace(value);
            Ink.Fit(d, available ? value : "Unavailable", x - 1, 625, width, 62, 21, 16,
                available ? Ink.Paper : Ink.Muted, FontWeights.Medium);
        }
    }
}
