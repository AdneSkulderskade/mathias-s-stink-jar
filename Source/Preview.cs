using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using StinkJars.Deployment;

namespace StinkJars.Preview
{
    internal sealed class Sample : INotifyPropertyChanged
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public event PropertyChangedEventHandler PropertyChanged;
        public string this[string name]
        {
            get { string v; return values.TryGetValue(name, out v) ? v : ""; }
            set { values[name] = value; }
        }

        public void Publish()
        {
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Item[]"));
        }

        internal Sample()
        {
            this["_SMSTSPackageName"] = "Windows 11 Enterprise";
            this["OSDComputerName"] = "MSJ-LT-042";
            this["MSJSerial"] = "SJ4K28P";
            this["MSJModel"] = "Lenovo ThinkPad T14 Gen 5";
            this["MSJProcessor"] = "Intel Core Ultra 7 155U";
            this["MSJMemory"] = "32 GiB";
            this["MSJStorage"] = "512 GB";
        }

        private static readonly string[] Steps = {
            "Apply operating system image", "Apply device drivers", "Setup Windows and ConfigMgr",
            "Install applications", "Install software updates", "Enable BitLocker", "Finalize deployment"
        };
        private static readonly int[] Indices = { 32, 35, 37, 40, 44, 47, 50 };

        internal void Frame(int seconds)
        {
            int phase = Math.Min(Steps.Length - 1, seconds / 7);
            this["_SMSTSCurrentActionName"] = Steps[phase];
            this["_SMSTSNextInstructionPointer"] = Indices[phase].ToString(CultureInfo.InvariantCulture);
            this["_SMSTSInstructionTableSize"] = "50";
            this["_SMSTSInWinPE"] = phase < 3 ? "true" : "false";
            this["TSBStatus"] = seconds >= 49 ? "Success" : "General";
            this["TSBElapsedTime"] = TimeSpan.FromSeconds(1122 + Math.Min(49, seconds)).ToString("c");
            Publish();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                bool export = args.Length != 0 && (args[0] == "--render" || args[0] == "--wallpaper");
                if (args.Length != 0 && !export) throw new ArgumentException("Use Preview.exe, or --render / --wallpaper with an output file.");
                bool wallpaper = export && args[0] == "--wallpaper";
                Sample sample = new Sample();
                sample.Frame(0);
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Layout", "Deployment.xaml");
                Grid layout;
                using (Stream source = File.OpenRead(path)) layout = (Grid)XamlReader.Load(source);
                foreach (Grid section in layout.Children)
                {
                    DeploymentPanel panel = (DeploymentPanel)section.Children[0];
                    panel.IsPreview = !wallpaper;
                    panel.IsBootArtwork = wallpaper;
                }
                // TSBackground selects these same named grids from TSBStatus.
                sample.PropertyChanged += delegate
                {
                    foreach (Grid section in layout.Children)
                        section.Visibility = section.Name == sample["TSBStatus"] ? Visibility.Visible : Visibility.Collapsed;
                };
                layout.DataContext = sample;
                if (export)
                {
                    if (args.Length < 2) throw new ArgumentException("Supply an output file.");
                    int w = args.Length > 2 ? Int32.Parse(args[2], CultureInfo.InvariantCulture) : 1600;
                    int h = args.Length > 3 ? Int32.Parse(args[3], CultureInfo.InvariantCulture) : 945;
                    string scene = args.Length > 4 ? args[4] : "active";
                    if (scene == "complete") sample.Frame(49);
                    else if (scene == "windows") sample.Frame(28);
                    else if (scene == "waiting") layout.DataContext = new Dictionary<string, string>();
                    else if (scene == "error")
                    {
                        sample["TSBStatus"] = "Error";
                        sample["MSJFailedAction"] = "Apply device drivers";
                        sample["MSJFailedCode"] = "0x80070002";
                        sample.Publish();
                    }
                    else if (scene == "long")
                    {
                        sample["_SMSTSCurrentActionName"] = "Install Windows feature updates and apply additional organization-specific security configuration";
                        sample["MSJProcessor"] = "Intel(R) Xeon(R) Gold 6338 CPU @ 2.00GHz";
                        sample["MSJModel"] = "HP EliteBook x360 1040 14 inch G11 2-in-1 Notebook PC";
                        sample.Publish();
                    }
                    else if (scene != "active") throw new ArgumentException("Unrecognized preview scene.");
                    Render(layout, args[1], w, h);
                    return 0;
                }

                Application app = new Application();
                Window window = new Window {
                    Title = "Mathias's Stink Jars  |  Deployment preview",
                    Width = Math.Min(1280, SystemParameters.WorkArea.Width * 0.90),
                    Height = Math.Min(795, SystemParameters.WorkArea.Height * 0.90),
                    MinWidth = 480, MinHeight = 310, Background = Brushes.Black, Content = layout,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };
                Stopwatch elapsed = Stopwatch.StartNew();
                DispatcherTimer tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                tick.Tick += delegate { sample.Frame((int)elapsed.Elapsed.TotalSeconds); };
                window.KeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.Key == Key.Escape) window.Close();
                    if (e.Key == Key.R) { elapsed.Restart(); sample.Frame(0); }
                    if (e.Key == Key.F11)
                    {
                        bool expand = window.WindowStyle != WindowStyle.None;
                        window.WindowStyle = expand ? WindowStyle.None : WindowStyle.SingleBorderWindow;
                        window.WindowState = expand ? WindowState.Maximized : WindowState.Normal;
                    }
                };
                window.Closed += delegate { tick.Stop(); };
                tick.Start();
                return app.Run(window);
            }
            catch (Exception ex)
            {
                if (args.Length == 0) MessageBox.Show(ex.Message, "Deployment preview");
                else Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static void Render(FrameworkElement element, string path, int width, int height)
        {
            if (width < 100 || height < 100 || width > 8192 || height > 8192) throw new ArgumentOutOfRangeException("image size");
            element.Measure(new Size(width, height));
            element.Arrange(new Rect(0, 0, width, height));
            element.UpdateLayout();
            element.Dispatcher.Invoke(DispatcherPriority.DataBind, new Action(delegate {}));
            RenderTargetBitmap image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            image.Render(element);
            BitmapEncoder encoder;
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".jpg": encoder = new JpegBitmapEncoder { QualityLevel = 92 }; break;
                case ".bmp":
                    encoder = new BmpBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(image, PixelFormats.Bgr24, null, 0)));
                    break;
                case ".png": encoder = new PngBitmapEncoder(); break;
                default: throw new ArgumentException("Use a .png, .jpg or .bmp output path.");
            }
            if (encoder.Frames.Count == 0) encoder.Frames.Add(BitmapFrame.Create(image));
            using (FileStream output = File.Create(path)) encoder.Save(output);
        }
    }
}
