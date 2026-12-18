// Dubak Tech File Tools - okno główne i uruchamianie.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

[assembly: AssemblyTitle("Dubak Tech File Tools")]
[assembly: AssemblyProduct("Dubak Tech File Tools")]
[assembly: AssemblyCompany("dubak.tech")]
[assembly: AssemblyDescription("Narzędzia do porządkowania plików przed migracją do SharePoint i archiwizacją")]
[assembly: AssemblyCopyright("dubak.tech")]
[assembly: AssemblyVersion("3.1.1.0")]
[assembly: AssemblyFileVersion("3.1.1.0")]

namespace DubakTech
{
    public static class App
    {
        public const string Version = "3.1.1";

        [STAThread]
        public static int Main(string[] args)
        {
            if (Cli.Wants(args)) return Cli.Run(args, true);
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.DispatcherUnhandledException += (s, e) =>
            {
                e.Handled = true;
                Session.Log("BŁĄD | " + e.Exception);
                try { Dialog.Error(null, "Nieoczekiwany błąd", e.Exception.Message); } catch (Exception) { }
            };
            try { Theme.Load(app); }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Nie można załadować motywu: " + ex.Message, "Dubak Tech File Tools");
                return 1;
            }
            bool selfTest = Array.Exists(args, a => a.Equals("--selftest", StringComparison.OrdinalIgnoreCase));
            if (selfTest)
            {
                // Tryb diagnostyczny bez okna: testy logiki + budowa wszystkich stron.
                int code = 0;
                try
                {
                    SelfTest.Summary s = SelfTest.Run(null);
                    MainWindow probe = new MainWindow();
                    List<string> broken = probe.BuildAllPages();
                    string summary = "PASS " + s.Pass + " FAIL " + s.Fail + " UI " + (broken.Count == 0 ? "OK" : string.Join(" | ", broken.ToArray())) + "\r\nRAPORT " + s.Report + "\r\n";
                    foreach (TestResult r in s.Results) if (r.Status != "PASS") summary += r.Round + " " + r.Test + " | " + r.Details + "\r\n";
                    File.WriteAllText(Reports.Root + "\\selftest_last.txt", summary, System.Text.Encoding.UTF8);
                    code = s.Fail + broken.Count;
                    probe.Close();
                }
                catch (Exception ex) { File.WriteAllText(Reports.Root + "\\selftest_last.txt", "CRASH " + ex, System.Text.Encoding.UTF8); code = 99; }
                return code;
            }
            int shot = Array.FindIndex(args, a => a.Equals("--screenshot", StringComparison.OrdinalIgnoreCase));
            if (shot >= 0 && shot + 2 < args.Length)
            {
                // Zrzut strony do PNG bez wyświetlania okna (dokumentacja): --screenshot <strona> <plik.png>
                MainWindow probe = new MainWindow();
                probe.Go(args[shot + 1]);
                FrameworkElement root = (FrameworkElement)probe.Content;
                probe.Content = null;
                Border frame = new Border(); frame.Background = Theme.Bg; frame.Child = root;
                frame.Measure(new Size(1240, 820)); frame.Arrange(new Rect(0, 0, 1240, 820)); frame.UpdateLayout();
                RenderTargetBitmap bmp = new RenderTargetBitmap(2480, 1640, 192, 192, PixelFormats.Pbgra32);
                bmp.Render(frame);
                PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
                using (FileStream fs = File.Create(args[shot + 2])) enc.Save(fs);
                probe.Close();
                return 0;
            }
            MainWindow w = new MainWindow();
            return app.Run(w);
        }
    }

    public static class Session
    {
        static readonly object Gate = new object();
        public static void Log(string line)
        {
            try
            {
                lock (Gate) File.AppendAllText(Reports.Root + "\\Sesja_" + DateTime.Now.ToString("yyyyMMdd") + ".log", DateTime.Now.ToString("HH:mm:ss") + " | " + line + "\r\n", System.Text.Encoding.UTF8);
            }
            catch (Exception) { }
        }
    }

    public sealed partial class MainWindow : Window
    {
        readonly Dictionary<string, Func<FrameworkElement>> builders = new Dictionary<string, Func<FrameworkElement>>();
        readonly Dictionary<string, FrameworkElement> pages = new Dictionary<string, FrameworkElement>();
        readonly Dictionary<string, RadioButton> nav = new Dictionary<string, RadioButton>();
        readonly ContentControl host = new ContentControl();
        readonly ScrollViewer scroller = new ScrollViewer();
        readonly StackPanel sidebarNav = new StackPanel();
        TextBlock status; Ellipse statusDot; ProgressBar progress;
        bool busy;

        public MainWindow()
        {
            Title = "Dubak Tech | File Tools";
            Width = 1240; Height = 860; MinWidth = 980; MinHeight = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Theme.Bg; Foreground = Theme.Text; FontFamily = Theme.Body; FontSize = 14;
            UseLayoutRounding = true; SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            RenderOptions.SetClearTypeHint(this, ClearTypeHint.Enabled);
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("dubak.ico"))
                    if (s != null) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            }
            catch (Exception) { }
            FitToScreen();
            SourceInitialized += delegate { Native.DarkTitleBar(this); };
            Closing += (s, e) =>
            {
                if (busy && !Dialog.Confirm(this, "Operacja w toku", "Trwa operacja na plikach. Zamknięcie teraz może zostawić niepełny wynik. Zamknąć mimo to?", "Zamknij")) e.Cancel = true;
            };
            RegisterPages();
            Content = BuildShell();
            Go("home");
            Session.Log("Start " + App.Version);
        }

        void FitToScreen()
        {
            double w = SystemParameters.WorkArea.Width, h = SystemParameters.WorkArea.Height;
            if (Width > w - 40) { MinWidth = Math.Min(MinWidth, w - 40); Width = w - 40; }
            if (Height > h - 40) { MinHeight = Math.Min(MinHeight, h - 40); Height = h - 40; }
            if (w < 1280 || h < 760) WindowState = WindowState.Maximized;
        }

        UIElement BuildShell()
        {
            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(264) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ---- Pasek boczny ----
            Border side = new Border(); side.Background = Theme.Bg2; side.BorderBrush = Theme.Line; side.BorderThickness = new Thickness(0, 0, 1, 0);
            DockPanel sd = new DockPanel(); sd.Margin = new Thickness(18, 22, 18, 18); sd.LastChildFill = true;
            StackPanel brand = new StackPanel(); brand.Orientation = Orientation.Horizontal; brand.Margin = new Thickness(6, 0, 0, 26); brand.Cursor = Cursors.Hand;
            brand.Children.Add(Theme.Logo(36));
            StackPanel bt = new StackPanel(); bt.Margin = new Thickness(12, 0, 0, 0); bt.VerticalAlignment = VerticalAlignment.Center;
            bt.Children.Add(Ui.Text("dubak.tech", 17, Theme.Text, Theme.Display, FontWeights.Bold));
            bt.Children.Add(Ui.Text("FILE TOOLS", 10.5, Theme.Muted, Theme.MonoMedium, FontWeights.Medium));
            brand.Children.Add(bt);
            brand.MouseLeftButtonUp += delegate { if (!busy) Go("home"); };
            DockPanel.SetDock(brand, Dock.Top); sd.Children.Add(brand);

            StackPanel foot = new StackPanel(); foot.Margin = new Thickness(6, 16, 0, 0);
            foot.Children.Add(Ui.Text("v" + App.Version + "  ·  lokalnie, bez admina", 11, Theme.Muted, Theme.Mono, FontWeights.Normal));
            DockPanel.SetDock(foot, Dock.Bottom); sd.Children.Add(foot);

            ScrollViewer navScroll = new ScrollViewer(); navScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; navScroll.Content = sidebarNav;
            sd.Children.Add(navScroll);
            side.Child = sd;
            root.Children.Add(side);

            NavSection("Start");
            NavItem("home", "—", "Pulpit");
            NavSection("Narzędzia");
            NavItem("paths", "01", "Kontrola ścieżek");
            NavItem("rename", "02", "Zmiana nazw");
            NavItem("zip", "03", "Rozpakuj ZIP-y");
            NavItem("mapping", "04", "Mapping dokumentów");
            NavItem("bulk", "05", "Masowa zmiana nazw");
            NavItem("short", "06", "Skrócona kopia");
            NavItem("pdf", "07", "Tekst z PDF");
            NavItem("dup", "08", "Duplikaty");
            NavItem("compare", "09", "Porównanie folderów");
            NavItem("spready", "10", "Gotowość SharePoint");
            NavItem("manifest", "11", "Manifest integralności");
            NavItem("usage", "12", "Analiza zajętości");
            NavItem("pack", "13", "Spakuj do ZIP");
            NavSection("System");
            NavItem("reports", "—", "Raporty");
            NavItem("diag", "—", "Diagnostyka");

            // ---- Treść + pasek stanu ----
            Grid main = new Grid(); Grid.SetColumn(main, 1);
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2) });
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            progress = new ProgressBar(); progress.IsIndeterminate = false; progress.Visibility = Visibility.Hidden;
            main.Children.Add(progress);

            scroller.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; scroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            scroller.Focusable = false;
            host.Margin = new Thickness(48, 40, 48, 40); host.MaxWidth = 1000; host.HorizontalAlignment = HorizontalAlignment.Stretch; host.Focusable = false;
            scroller.Content = host;
            Grid.SetRow(scroller, 1); main.Children.Add(scroller);

            Border bar = new Border(); bar.Background = Theme.Bg2; bar.BorderBrush = Theme.Line; bar.BorderThickness = new Thickness(0, 1, 0, 0); bar.Padding = new Thickness(24, 10, 24, 10);
            DockPanel bd = new DockPanel();
            statusDot = new Ellipse(); statusDot.Width = 8; statusDot.Height = 8; statusDot.Fill = Theme.Green; statusDot.VerticalAlignment = VerticalAlignment.Center;
            status = Ui.Text("Gotowe do pracy", 12, Theme.Text, Theme.Mono, FontWeights.Normal); status.Margin = new Thickness(10, 0, 0, 0); status.TextTrimming = TextTrimming.CharacterEllipsis;
            TextBlock right = Ui.Text("Oryginały zawsze bez zmian, chyba że sam zatwierdzisz zmianę nazw.", 12, Theme.Muted, Theme.Body, FontWeights.Normal);
            DockPanel.SetDock(right, Dock.Right); right.Margin = new Thickness(16, 0, 0, 0);
            bd.Children.Add(right); bd.Children.Add(statusDot); bd.Children.Add(status);
            bar.Child = bd;
            Grid.SetRow(bar, 2); main.Children.Add(bar);
            root.Children.Add(main);
            return root;
        }

        void NavSection(string title)
        {
            TextBlock t = Ui.Text(title.ToUpperInvariant(), 10.5, Theme.Muted, Theme.MonoMedium, FontWeights.Medium);
            t.Margin = new Thickness(12, sidebarNav.Children.Count == 0 ? 0 : 20, 0, 6); t.Opacity = 0.8;
            sidebarNav.Children.Add(t);
        }

        void NavItem(string key, string number, string title)
        {
            RadioButton r = new RadioButton(); r.GroupName = "nav"; r.Content = title; r.Tag = number;
            r.Style = (Style)FindResource("Nav");
            r.Checked += delegate { Show(key); };
            nav[key] = r; sidebarNav.Children.Add(r);
        }

        public void Go(string key)
        {
            RadioButton r;
            if (nav.TryGetValue(key, out r)) { if (r.IsChecked == true) Show(key); else r.IsChecked = true; }
        }

        void Show(string key)
        {
            FrameworkElement page;
            if (!pages.TryGetValue(key, out page)) { page = builders[key](); pages[key] = page; }
            host.Content = page;
            scroller.ScrollToTop();
        }

        /// <summary>Buduje wszystkie strony (diagnostyka bez wyświetlania). Zwraca listę błędów.</summary>
        public List<string> BuildAllPages()
        {
            List<string> broken = new List<string>();
            foreach (KeyValuePair<string, Func<FrameworkElement>> b in builders)
            {
                try { FrameworkElement p = b.Value(); p.Measure(new Size(1000, 4000)); p.Arrange(new Rect(0, 0, 1000, p.DesiredSize.Height)); }
                catch (Exception ex) { broken.Add(b.Key + ": " + ex.Message); }
            }
            return broken;
        }

        public void SetStatus(string text) { status.Text = text; }

        void SetBusy(bool on, string title)
        {
            busy = on;
            sidebarNav.IsEnabled = !on; host.IsEnabled = !on;
            progress.Visibility = on ? Visibility.Visible : Visibility.Hidden; progress.IsIndeterminate = on;
            statusDot.Fill = on ? Theme.Accent : Theme.Green;
            status.Text = on ? title + "…" : "Gotowe do pracy";
            Mouse.OverrideCursor = on ? Cursors.AppStarting : null;
        }

        /// <summary>Uruchamia pracę w tle; wynik i błędy wracają do wątku UI.</summary>
        public void Run<T>(string title, Func<Action<string>, T> work, Action<T> done)
        {
            if (busy) return;
            SetBusy(true, title);
            Session.Log("Operacja: " + title);
            Dispatcher d = Dispatcher;
            DateTime last = DateTime.MinValue;
            Action<string> report = text =>
            {
                DateTime now = DateTime.UtcNow;
                if ((now - last).TotalMilliseconds < 60) return; last = now;
                d.BeginInvoke(new Action(() => { if (busy) status.Text = text; }));
            };
            Task.Factory.StartNew(() => work(report)).ContinueWith(t =>
            {
                SetBusy(false, null);
                if (t.IsFaulted)
                {
                    Exception ex = t.Exception.InnerException ?? t.Exception;
                    Session.Log("BŁĄD | " + title + " | " + ex.Message);
                    status.Text = "Przerwano: " + ex.Message; statusDot.Fill = Theme.Red;
                    Dialog.Error(this, "Operacja przerwana", ex.Message);
                }
                else
                {
                    Session.Log("OK | " + title);
                    status.Text = "Zakończono: " + title;
                    if (done != null) done(t.Result);
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }
    }
}
