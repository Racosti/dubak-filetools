// Dubak Tech File Tools - klocki interfejsu.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DubakTech
{
    public static class Ui
    {
        public static TextBlock Text(string text, double size, Brush color, FontFamily font, FontWeight weight)
        {
            TextBlock t = new TextBlock(); t.Text = text; t.FontSize = size; t.Foreground = color; t.FontFamily = font; t.FontWeight = weight;
            return t;
        }

        public static TextBlock Eyebrow(string text, Thickness margin)
        {
            TextBlock t = Text(text.ToUpperInvariant(), 11.5, Theme.AccentHi, Theme.MonoMedium, FontWeights.Medium);
            t.Margin = margin;
            return t;
        }

        public static TextBlock H1(string text)
        {
            TextBlock t = Text(text, 36, Theme.Text, Theme.Display, FontWeights.Bold);
            t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 8, 0, 0); t.LineHeight = 42;
            return t;
        }

        public static TextBlock H2(string text)
        {
            TextBlock t = Text(text, 19, Theme.Text, Theme.Display, FontWeights.Bold);
            t.TextWrapping = TextWrapping.Wrap;
            return t;
        }

        public static TextBlock Lead(string text)
        {
            TextBlock t = Text(text, 15.5, Theme.Muted, Theme.Body, FontWeights.Normal);
            t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 12, 0, 0); t.MaxWidth = 720; t.HorizontalAlignment = HorizontalAlignment.Left; t.LineHeight = 23;
            return t;
        }

        public static TextBlock Small(string text)
        {
            TextBlock t = Text(text, 13, Theme.Muted, Theme.Body, FontWeights.Normal);
            t.TextWrapping = TextWrapping.Wrap; t.LineHeight = 19;
            return t;
        }

        public static TextBlock Label(string text)
        {
            TextBlock t = Text(text, 13, Theme.Text, Theme.BodySemi, FontWeights.SemiBold);
            t.Margin = new Thickness(0, 0, 0, 8);
            return t;
        }

        public static Button Btn(string text, bool primary)
        {
            Button b = new Button(); b.Content = text;
            b.Style = (Style)Application.Current.FindResource(primary ? "Primary" : "Ghost");
            return b;
        }

        public static Border Card(UIElement child)
        {
            Border b = new Border();
            b.Background = Theme.Panel; b.BorderBrush = Theme.Line; b.BorderThickness = new Thickness(1); b.CornerRadius = new CornerRadius(10);
            b.Padding = new Thickness(26, 24, 26, 24); b.Margin = new Thickness(0, 0, 0, 16);
            b.Child = child;
            return b;
        }

        /// <summary>Karta kroku: numer, tytuł, opis i zawartość.</summary>
        public static Border Step(string number, string title, string description, UIElement body)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border n = new Border(); n.Width = 34; n.Height = 34; n.CornerRadius = new CornerRadius(17); n.BorderBrush = Theme.Accent; n.BorderThickness = new Thickness(1.5);
            n.VerticalAlignment = VerticalAlignment.Top; n.HorizontalAlignment = HorizontalAlignment.Left; n.Background = Theme.Glow;
            TextBlock nt = Text(number, 13, Theme.AccentHi, Theme.MonoMedium, FontWeights.Medium); nt.HorizontalAlignment = HorizontalAlignment.Center; nt.VerticalAlignment = VerticalAlignment.Center;
            n.Child = nt;
            StackPanel s = new StackPanel(); Grid.SetColumn(s, 1);
            s.Children.Add(H2(title));
            if (!string.IsNullOrEmpty(description)) { TextBlock d = Small(description); d.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(d); }
            if (body != null) { FrameworkElement fe = body as FrameworkElement; if (fe != null) fe.Margin = new Thickness(0, 18, 0, 0); s.Children.Add(body); }
            g.Children.Add(n); g.Children.Add(s);
            return Card(g);
        }

        public static StackPanel Row(params UIElement[] items)
        {
            StackPanel p = new StackPanel(); p.Orientation = Orientation.Horizontal;
            for (int i = 0; i < items.Length; i++)
            {
                FrameworkElement fe = items[i] as FrameworkElement;
                if (fe != null && i > 0) fe.Margin = new Thickness(10, fe.Margin.Top, fe.Margin.Right, fe.Margin.Bottom);
                p.Children.Add(items[i]);
            }
            return p;
        }

        public static StackPanel Stack(double gap, params UIElement[] items)
        {
            StackPanel p = new StackPanel();
            for (int i = 0; i < items.Length; i++)
            {
                FrameworkElement fe = items[i] as FrameworkElement;
                if (fe != null && i > 0) fe.Margin = new Thickness(fe.Margin.Left, gap, fe.Margin.Right, fe.Margin.Bottom);
                p.Children.Add(items[i]);
            }
            return p;
        }

        public static TextBox Box(string value)
        {
            TextBox t = new TextBox(); t.Text = value ?? "";
            return t;
        }

        /// <summary>Pole z etykietą i przyciskiem wyboru.</summary>
        public static FrameworkElement Field(string label, TextBox box, Button pick)
        {
            StackPanel s = new StackPanel();
            s.Children.Add(Label(label));
            if (pick == null) { s.Children.Add(box); return s; }
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pick.Margin = new Thickness(10, 0, 0, 0); Grid.SetColumn(pick, 1);
            g.Children.Add(box); g.Children.Add(pick);
            s.Children.Add(g);
            return s;
        }

        public static FrameworkElement Field(string label, UIElement control)
        {
            StackPanel s = new StackPanel();
            s.Children.Add(Label(label)); s.Children.Add(control);
            return s;
        }

        public static Grid Columns(double gap, params UIElement[] items)
        {
            Grid g = new Grid();
            for (int i = 0; i < items.Length; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                FrameworkElement fe = items[i] as FrameworkElement;
                if (fe != null) fe.Margin = new Thickness(i == 0 ? 0 : gap / 2, 0, i == items.Length - 1 ? 0 : gap / 2, 0);
                Grid.SetColumn(items[i], i); g.Children.Add(items[i]);
            }
            return g;
        }

        public static Border Stat(string label, string value, Brush accent)
        {
            StackPanel s = new StackPanel();
            s.Children.Add(Text(label.ToUpperInvariant(), 11, Theme.Muted, Theme.MonoMedium, FontWeights.Medium));
            TextBlock v = Text(value, 30, accent ?? Theme.Text, Theme.Display, FontWeights.Bold); v.Margin = new Thickness(0, 6, 0, 0);
            s.Children.Add(v);
            Border b = new Border(); b.Background = Theme.Bg2; b.BorderBrush = Theme.Line; b.BorderThickness = new Thickness(1); b.CornerRadius = new CornerRadius(10);
            b.Padding = new Thickness(18, 14, 18, 14); b.Child = s;
            return b;
        }

        /// <summary>Notka z pomarańczowym akcentem po lewej.</summary>
        public static Border Note(string text)
        {
            Border b = new Border(); b.BorderBrush = Theme.Accent; b.BorderThickness = new Thickness(2, 0, 0, 0); b.Padding = new Thickness(14, 2, 0, 2);
            b.Child = Small(text);
            return b;
        }

        public static Border Pill(string text, Brush color)
        {
            Border b = new Border(); b.BorderBrush = color; b.BorderThickness = new Thickness(1); b.CornerRadius = new CornerRadius(20);
            b.Padding = new Thickness(10, 3, 10, 4); b.HorizontalAlignment = HorizontalAlignment.Left;
            b.Child = Text(text, 11, color, Theme.MonoMedium, FontWeights.Medium);
            return b;
        }

        public static DataGrid Table(params string[] columns)
        {
            DataGrid g = new DataGrid();
            for (int i = 0; i < columns.Length; i += 3)
            {
                DataGridTextColumn c = new DataGridTextColumn();
                c.Header = columns[i].ToUpperInvariant();
                c.Binding = new System.Windows.Data.Binding(columns[i + 1]);
                double w;
                if (columns[i + 2] == "*") c.Width = new DataGridLength(1, DataGridLengthUnitType.Star);
                else if (double.TryParse(columns[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out w)) c.Width = new DataGridLength(w);
                g.Columns.Add(c);
            }
            g.MaxHeight = 360;
            return g;
        }
    }
}
