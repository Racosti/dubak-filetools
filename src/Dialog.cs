// Dubak Tech File Tools - okna komunikatów w stylu dubak.tech.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DubakTech
{
    public static class Dialog
    {
        static Window OwnerOf(Window owner)
        {
            if (owner != null) return owner;
            return Application.Current == null ? null : Application.Current.MainWindow;
        }

        /// <summary>Pokazuje okno. Zwraca indeks klikniętego przycisku lub -1 (Esc / zamknięcie).</summary>
        public static int Show(Window owner, string eyebrow, string title, string message, string[] buttons, int primary, TextBox input)
        {
            owner = OwnerOf(owner);
            Window w = new Window();
            w.WindowStyle = WindowStyle.None; w.ResizeMode = ResizeMode.NoResize; w.ShowInTaskbar = owner == null;
            w.SizeToContent = SizeToContent.Height; w.Width = 520;
            w.Background = Theme.Panel; w.BorderBrush = Theme.LineStrong; w.BorderThickness = new Thickness(1);
            w.FontFamily = Theme.Body; w.Foreground = Theme.Text; w.UseLayoutRounding = true; w.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(w, TextFormattingMode.Ideal);
            if (owner != null && owner.IsLoaded) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
            else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            w.Title = title;

            StackPanel root = new StackPanel(); root.Margin = new Thickness(28, 24, 28, 24);
            Border bar = new Border(); bar.Height = 3; bar.Width = 36; bar.Background = Theme.Accent; bar.CornerRadius = new CornerRadius(2); bar.HorizontalAlignment = HorizontalAlignment.Left;
            root.Children.Add(bar);
            root.Children.Add(Ui.Eyebrow(eyebrow, new Thickness(0, 14, 0, 0)));
            TextBlock t = Ui.Text(title, 22, Theme.Text, Theme.Display, FontWeights.Bold); t.Margin = new Thickness(0, 6, 0, 0); t.TextWrapping = TextWrapping.Wrap;
            root.Children.Add(t);
            if (!string.IsNullOrEmpty(message))
            {
                TextBox msg = new TextBox(); msg.Text = message; msg.IsReadOnly = true; msg.TextWrapping = TextWrapping.Wrap;
                msg.Background = Brushes.Transparent; msg.BorderThickness = new Thickness(0); msg.Padding = new Thickness(-2, 0, 0, 0);
                msg.Foreground = Theme.Muted; msg.FontSize = 14; msg.Margin = new Thickness(0, 12, 0, 0); msg.MaxHeight = 360;
                msg.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                msg.Template = PlainTextBox();
                root.Children.Add(msg);
            }
            if (input != null) { input.Margin = new Thickness(0, 16, 0, 0); root.Children.Add(input); }

            WrapPanel row = new WrapPanel(); row.HorizontalAlignment = HorizontalAlignment.Right; row.Margin = new Thickness(0, 22, 0, 0);
            int result = -1;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                Button b = Ui.Btn(buttons[i], i == primary);
                b.Margin = new Thickness(10, 0, 0, 0); b.MinWidth = 110;
                if (i == primary) b.IsDefault = true;
                b.Click += delegate { result = index; w.Close(); };
                row.Children.Add(b);
            }
            root.Children.Add(row);
            w.Content = root;
            w.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { result = -1; w.Close(); } };
            w.MouseLeftButtonDown += (s, e) => { try { w.DragMove(); } catch (InvalidOperationException) { } };
            w.ContentRendered += delegate { if (input != null) { input.Focus(); input.SelectAll(); } };
            w.SourceInitialized += delegate { Native.DarkTitleBar(w); };
            w.ShowDialog();
            return result;
        }

        static ControlTemplate PlainTextBox()
        {
            ControlTemplate ct = new ControlTemplate(typeof(TextBox));
            FrameworkElementFactory sv = new FrameworkElementFactory(typeof(ScrollViewer));
            sv.Name = "PART_ContentHost";
            sv.SetValue(UIElement.FocusableProperty, false);
            ct.VisualTree = sv;
            return ct;
        }

        public static void Info(Window owner, string title, string message) { Show(owner, "INFORMACJA", title, message, new[] { "OK" }, 0, null); }
        public static void Error(Window owner, string title, string message) { Show(owner, "UWAGA", title, message, new[] { "Zamknij" }, 0, null); }
        public static bool Confirm(Window owner, string title, string message, string yes)
        {
            return Show(owner, "POTWIERDZENIE", title, message, new[] { "Anuluj", yes }, 1, null) == 1;
        }
        public static string Ask(Window owner, string title, string message, string value)
        {
            TextBox box = new TextBox(); box.Text = value ?? "";
            return Show(owner, "DANE", title, message, new[] { "Anuluj", "Dalej" }, 1, box) == 1 ? box.Text : null;
        }
        /// <summary>Potwierdzenie przez wpisanie TAK (operacje zmieniające pliki).</summary>
        public static bool ConfirmTyped(Window owner, string title, string message)
        {
            TextBox box = new TextBox();
            int r = Show(owner, "POTWIERDZENIE", title, message + "\n\nWpisz TAK, aby kontynuować.", new[] { "Anuluj", "Wykonaj" }, 1, box);
            return r == 1 && box.Text.Trim() == "TAK";
        }
    }
}
