// Dubak Tech File Tools - motyw dubak.tech (kolory, fonty, style WPF).
using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DubakTech
{
    public static class Theme
    {
        public static readonly Color BgC = C("#0A0E17"), Bg2C = C("#0E131E"), PanelC = C("#121826"), Panel2C = C("#182030");
        public static Brush Bg, Bg2, Panel, Panel2, Line, LineStrong, Text, Muted, Accent, AccentHi, AccentLo, OnAccent, Green, Red, Glow;
        public static FontFamily Display, Body, BodySemi, Mono, MonoMedium;

        static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        static Brush B(string hex) { SolidColorBrush b = new SolidColorBrush(C(hex)); b.Freeze(); return b; }

        static string FontDir()
        {
            string dir = Reports.DataRoot + "\\fonts";
            Directory.CreateDirectory(dir);
            Assembly asm = Assembly.GetExecutingAssembly();
            foreach (string res in asm.GetManifestResourceNames())
            {
                if (!res.StartsWith("font.")) continue;
                string target = System.IO.Path.Combine(dir, res.Substring(5));
                using (Stream s = asm.GetManifestResourceStream(res))
                {
                    if (File.Exists(target) && new FileInfo(target).Length == s.Length) continue;
                    try { using (FileStream f = File.Create(target)) s.CopyTo(f); } catch (IOException) { }
                }
            }
            return dir;
        }

        public static void Load(Application app)
        {
            Bg = B("#0A0E17"); Bg2 = B("#0E131E"); Panel = B("#121826"); Panel2 = B("#182030");
            Line = B("#1FC8D6F0"); LineStrong = B("#47C8D6F0"); Text = B("#EDF0F6"); Muted = B("#98A3B8");
            Accent = B("#FF7A1A"); AccentHi = B("#FFA766"); AccentLo = B("#D95F00"); OnAccent = B("#160800");
            Green = B("#5FD3A0"); Red = B("#FF7B7B"); Glow = B("#1AFF7A1A");

            string fallback = "Segoe UI";
            try
            {
                Uri baseUri = new Uri(FontDir().TrimEnd('\\') + "\\");
                Display = new FontFamily(baseUri, "./#Bricolage Grotesque 36pt, ./#Bricolage Grotesque, Segoe UI");
                Body = new FontFamily(baseUri, "./#Instrument Sans, Segoe UI");
                BodySemi = new FontFamily(baseUri, "./#Instrument Sans SemiBold, ./#Instrument Sans, Segoe UI");
                Mono = new FontFamily(baseUri, "./#IBM Plex Mono, Consolas");
                MonoMedium = new FontFamily(baseUri, "./#IBM Plex Mono Medium, ./#IBM Plex Mono, Consolas");
            }
            catch (Exception)
            {
                Display = new FontFamily(fallback); Body = Display; BodySemi = Display; Mono = new FontFamily("Consolas"); MonoMedium = Mono;
            }

            ResourceDictionary r = app.Resources;
            r["Bg"] = Bg; r["Bg2"] = Bg2; r["Panel"] = Panel; r["Panel2"] = Panel2; r["Line"] = Line; r["LineStrong"] = LineStrong;
            r["Text"] = Text; r["Muted"] = Muted; r["Accent"] = Accent; r["AccentHi"] = AccentHi; r["AccentLo"] = AccentLo;
            r["OnAccent"] = OnAccent; r["Green"] = Green; r["Red"] = Red; r["Glow"] = Glow;
            r["Display"] = Display; r["Body"] = Body; r["BodySemi"] = BodySemi; r["Mono"] = Mono; r["MonoMedium"] = MonoMedium;
            r.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Styles));
        }

        public static FrameworkElement Logo(double size)
        {
            Canvas c = new Canvas(); c.Width = 40; c.Height = 40;
            Rectangle rect = new Rectangle(); rect.Width = 40; rect.Height = 40; rect.RadiusX = 9; rect.RadiusY = 9; rect.Fill = Accent;
            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path(); p.Data = Geometry.Parse("M12.5,9.5 h7.2 a10.5,10.5 0 0 1 0,21 h-7.2 z"); p.Stroke = OnAccent; p.StrokeThickness = 3.2; p.StrokeLineJoin = PenLineJoin.Round;
            Ellipse e = new Ellipse(); e.Width = 5.4; e.Height = 5.4; e.Fill = OnAccent; Canvas.SetLeft(e, 17.3); Canvas.SetTop(e, 17.3);
            c.Children.Add(rect); c.Children.Add(p); c.Children.Add(e);
            Viewbox v = new Viewbox(); v.Width = size; v.Height = size; v.Child = c;
            return v;
        }

        const string Styles = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

  <Style x:Key='FocusNone'><Setter Property='Control.Template'><Setter.Value><ControlTemplate/></Setter.Value></Setter></Style>

  <Style x:Key='BtnBase' TargetType='Button'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FontFamily' Value='{DynamicResource BodySemi}'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='FontSize' Value='14'/>
    <Setter Property='Padding' Value='18,10'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
  </Style>

  <Style x:Key='Primary' TargetType='Button' BasedOn='{StaticResource BtnBase}'>
    <Setter Property='Foreground' Value='{DynamicResource OnAccent}'/>
    <Setter Property='Background' Value='{DynamicResource Accent}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='10' Padding='{TemplateBinding Padding}'>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource AccentHi}'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource AccentLo}'/></Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource AccentHi}'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.35'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Ghost' TargetType='Button' BasedOn='{StaticResource BtnBase}'>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{DynamicResource LineStrong}' BorderThickness='1' CornerRadius='10' Padding='{TemplateBinding Padding}'>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/><Setter Property='Foreground' Value='{DynamicResource AccentHi}'/></Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Glow}'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.35'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Nav' TargetType='RadioButton'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Foreground' Value='{DynamicResource Muted}'/>
    <Setter Property='FontFamily' Value='{DynamicResource Body}'/>
    <Setter Property='FontSize' Value='14'/>
    <Setter Property='Margin' Value='0,1'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Border x:Name='b' Background='Transparent' CornerRadius='8' Padding='12,8'>
          <Grid>
            <Grid.ColumnDefinitions><ColumnDefinition Width='34'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
            <TextBlock x:Name='n' Text='{TemplateBinding Tag}' FontFamily='{DynamicResource Mono}' FontSize='12' Foreground='{DynamicResource Muted}' Opacity='0.7' VerticalAlignment='Center'/>
            <ContentPresenter Grid.Column='1' VerticalAlignment='Center'/>
          </Grid>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Panel}'/><Setter Property='Foreground' Value='{DynamicResource Text}'/></Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='b' Property='Background' Value='{DynamicResource Panel2}'/>
            <Setter Property='Foreground' Value='{DynamicResource Text}'/>
            <Setter TargetName='n' Property='Foreground' Value='{DynamicResource Accent}'/>
            <Setter TargetName='n' Property='Opacity' Value='1'/>
          </Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.4'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Segment' TargetType='RadioButton'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Foreground' Value='{DynamicResource Muted}'/>
    <Setter Property='FontFamily' Value='{DynamicResource Body}'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='Margin' Value='0,0,8,0'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Border x:Name='b' Background='{DynamicResource Bg2}' BorderBrush='{DynamicResource Line}' BorderThickness='1' CornerRadius='8' Padding='12,8'>
          <ContentPresenter VerticalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource LineStrong}'/></Trigger>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/><Setter TargetName='b' Property='Background' Value='{DynamicResource Glow}'/><Setter Property='Foreground' Value='{DynamicResource Text}'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Tile' TargetType='Button'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Border x:Name='b' Background='{DynamicResource Panel}' BorderBrush='{DynamicResource Line}' BorderThickness='1' CornerRadius='10' Padding='22,20'>
          <ContentPresenter/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/><Setter TargetName='b' Property='Background' Value='{DynamicResource Panel2}'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Bg2}'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='Background' Value='{DynamicResource Bg2}'/>
    <Setter Property='CaretBrush' Value='{DynamicResource Accent}'/>
    <Setter Property='SelectionBrush' Value='{DynamicResource Accent}'/>
    <Setter Property='FontFamily' Value='{DynamicResource Body}'/>
    <Setter Property='FontSize' Value='14'/>
    <Setter Property='Padding' Value='12,8'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='TextBox'>
        <Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{DynamicResource LineStrong}' BorderThickness='1' CornerRadius='8'>
          <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' VerticalAlignment='Center' Focusable='False'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Muted}'/></Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.45'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='PasswordBox'>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='Background' Value='{DynamicResource Bg2}'/>
    <Setter Property='CaretBrush' Value='{DynamicResource Accent}'/>
    <Setter Property='SelectionBrush' Value='{DynamicResource Accent}'/>
    <Setter Property='FontSize' Value='14'/>
    <Setter Property='Padding' Value='12,9'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='PasswordBox'>
        <Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{DynamicResource LineStrong}' BorderThickness='1' CornerRadius='8'>
          <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' VerticalAlignment='Center' Focusable='False'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='CheckBox'>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='FontFamily' Value='{DynamicResource Body}'/>
    <Setter Property='FontSize' Value='14'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='CheckBox'>
        <StackPanel Orientation='Horizontal' Background='Transparent'>
          <Border x:Name='box' Width='20' Height='20' CornerRadius='6' Background='{DynamicResource Bg2}' BorderBrush='{DynamicResource LineStrong}' BorderThickness='1' VerticalAlignment='Center'>
            <Path x:Name='tick' Data='M4.5,10 L8.5,14 L15.5,6' Stroke='{DynamicResource OnAccent}' StrokeThickness='2.2' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>
          </Border>
          <ContentPresenter Margin='10,0,0,0' VerticalAlignment='Center'/>
        </StackPanel>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='box' Property='Background' Value='{DynamicResource Accent}'/><Setter TargetName='box' Property='BorderBrush' Value='{DynamicResource Accent}'/><Setter TargetName='tick' Property='Visibility' Value='Visible'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='10'/>
    <Setter Property='MinWidth' Value='10'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ScrollBar'>
        <Track x:Name='PART_Track' IsDirectionReversed='True'>
          <Track.Thumb>
            <Thumb>
              <Thumb.Template>
                <ControlTemplate TargetType='Thumb'>
                  <Border x:Name='t' Background='{DynamicResource LineStrong}' CornerRadius='4' Margin='2'/>
                  <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='t' Property='Background' Value='{DynamicResource Muted}'/></Trigger></ControlTemplate.Triggers>
                </ControlTemplate>
              </Thumb.Template>
            </Thumb>
          </Track.Thumb>
        </Track>
      </ControlTemplate>
    </Setter.Value></Setter>
    <Style.Triggers>
      <Trigger Property='Orientation' Value='Horizontal'>
        <Setter Property='Width' Value='Auto'/>
        <Setter Property='MinWidth' Value='0'/>
        <Setter Property='Height' Value='10'/>
        <Setter Property='Template'><Setter.Value>
          <ControlTemplate TargetType='ScrollBar'>
            <Track x:Name='PART_Track' IsDirectionReversed='False'>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'><Border Background='{DynamicResource LineStrong}' CornerRadius='4' Margin='2'/></ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </ControlTemplate>
        </Setter.Value></Setter>
      </Trigger>
    </Style.Triggers>
  </Style>

  <Style TargetType='DataGrid'>
    <Setter Property='Background' Value='{DynamicResource Bg2}'/>
    <Setter Property='RowBackground' Value='{DynamicResource Bg2}'/>
    <Setter Property='AlternatingRowBackground' Value='{DynamicResource Panel}'/>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource Line}'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='GridLinesVisibility' Value='None'/>
    <Setter Property='HeadersVisibility' Value='Column'/>
    <Setter Property='FontFamily' Value='{DynamicResource Body}'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='RowHeight' Value='32'/>
    <Setter Property='AutoGenerateColumns' Value='False'/>
    <Setter Property='CanUserAddRows' Value='False'/>
    <Setter Property='CanUserDeleteRows' Value='False'/>
    <Setter Property='IsReadOnly' Value='True'/>
    <Setter Property='SelectionMode' Value='Extended'/>
    <Setter Property='VirtualizingPanel.IsVirtualizing' Value='True'/>
    <Setter Property='VirtualizingPanel.VirtualizationMode' Value='Recycling'/>
    <Setter Property='ScrollViewer.CanContentScroll' Value='True'/>
  </Style>
  <Style TargetType='DataGridColumnHeader'>
    <Setter Property='Background' Value='{DynamicResource Panel2}'/>
    <Setter Property='Foreground' Value='{DynamicResource Muted}'/>
    <Setter Property='FontFamily' Value='{DynamicResource MonoMedium}'/>
    <Setter Property='FontSize' Value='11'/>
    <Setter Property='Padding' Value='12,9'/>
    <Setter Property='BorderBrush' Value='{DynamicResource Line}'/>
    <Setter Property='BorderThickness' Value='0,0,0,1'/>
  </Style>
  <Style TargetType='DataGridCell'>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Padding' Value='12,0'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='DataGridCell'>
        <Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
          <ContentPresenter VerticalAlignment='Center'/>
        </Border>
      </ControlTemplate>
    </Setter.Value></Setter>
    <Style.Triggers>
      <Trigger Property='IsSelected' Value='True'><Setter Property='Background' Value='{DynamicResource Glow}'/><Setter Property='Foreground' Value='{DynamicResource Text}'/></Trigger>
    </Style.Triggers>
  </Style>

  <Style TargetType='ListBox'>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='ScrollViewer.HorizontalScrollBarVisibility' Value='Disabled'/>
  </Style>
  <Style TargetType='ListBoxItem'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ListBoxItem'>
        <Border x:Name='b' Background='Transparent' CornerRadius='8' Padding='12,9' Margin='0,1'>
          <ContentPresenter/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Panel2}'/></Trigger>
          <Trigger Property='IsSelected' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Glow}'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='ToolTip'>
    <Setter Property='Background' Value='{DynamicResource Panel2}'/>
    <Setter Property='Foreground' Value='{DynamicResource Text}'/>
    <Setter Property='BorderBrush' Value='{DynamicResource LineStrong}'/>
    <Setter Property='FontFamily' Value='{DynamicResource Body}'/>
  </Style>

  <Style TargetType='ProgressBar'>
    <Setter Property='Height' Value='2'/>
    <Setter Property='Foreground' Value='{DynamicResource Accent}'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='0'/>
  </Style>
</ResourceDictionary>";
    }
}
