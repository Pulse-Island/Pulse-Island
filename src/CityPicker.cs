using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace PulseIsland
{
    internal sealed class CityPicker : Window
    {
        const string View = @"
<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
    Background='#0D0E12' BorderBrush='#34353C' BorderThickness='1' CornerRadius='27' Padding='18,17,18,14'>
  <Border.Resources>
    <Style TargetType='Button'>
      <Setter Property='Foreground' Value='White'/>
      <Setter Property='Background' Value='Transparent'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='surface' Background='{TemplateBinding Background}' CornerRadius='12' Padding='{TemplateBinding Padding}'>
              <ContentPresenter VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='Background' Value='{DynamicResource Hover}'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='surface' Property='Background' Value='{DynamicResource ActionFill}'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter TargetName='surface' Property='Background' Value='{DynamicResource Selection}'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Border.Resources>
  <StackPanel>
    <Grid Margin='5,0,0,14'>
      <StackPanel Orientation='Horizontal'>
        <Canvas Width='32' Height='26'>
          <Ellipse Canvas.Left='13' Width='14' Height='14' Fill='#FFD376'/>
          <Path Fill='#EAF2FF' Data='M 6,23 A 5.3,5.3 0 0 1 4,12.7 A 8,8 0 0 1 19.5,12 A 5.5,5.5 0 1 1 21,23 Z'/>
        </Canvas>
        <TextBlock Text='Choose a city' Foreground='White' FontSize='19' FontWeight='SemiBold' Margin='5,0,0,0' VerticalAlignment='Center'/>
      </StackPanel>
      <Button x:Name='CancelButton' HorizontalAlignment='Right' Height='30' Width='30' Background='{DynamicResource Control}' ToolTip='Close' AutomationProperties.Name='Close'>
        <Path Data='M 0,0 L 9,9 M 9,0 L 0,9' StrokeThickness='1.7' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Stroke='#C6C7CF' HorizontalAlignment='Center'/>
      </Button>
    </Grid>
    <Border Background='{DynamicResource SearchFill}' CornerRadius='14' BorderThickness='1' BorderBrush='{DynamicResource SearchEdge}' Padding='13,0,6,0'>
      <Grid Height='43'>
        <Grid.ColumnDefinitions><ColumnDefinition Width='25'/><ColumnDefinition/><ColumnDefinition Width='34'/></Grid.ColumnDefinitions>
        <Path Stroke='#B6BCC9' StrokeThickness='1.7' StrokeEndLineCap='Round' VerticalAlignment='Center'
              Data='M 12,6 A 6,6 0 1 1 0,6 A 6,6 0 1 1 12,6 M 10.5,10.5 L 15,15'/>
        <TextBlock x:Name='Hint' Text='City or town' Grid.Column='1' FontSize='15' Margin='2,0' Foreground='#959AA8' VerticalAlignment='Center' IsHitTestVisible='False'/>
        <TextBox x:Name='Search' Grid.Column='1' VerticalAlignment='Center' FontSize='15' Foreground='White' CaretBrush='White'
                MaxLength='90' Background='Transparent' BorderThickness='0' AutomationProperties.Name='City or town'/>
        <Button Grid.Column='2' x:Name='Find' Width='30' Height='30' ToolTip='Search' AutomationProperties.Name='Search'>
          <Path Stroke='#BCCFF7' StrokeThickness='1.9' StrokeStartLineCap='Round' StrokeEndLineCap='Round' HorizontalAlignment='Center' Data='M 0,6 L 13,6 M 7,0 L 13,6 L 7,12'/>
        </Button>
      </Grid>
    </Border>
    <TextBlock x:Name='Status' FontSize='13' Foreground='#BBC1CC' TextWrapping='Wrap' Margin='6,13,4,4'/>
    <StackPanel x:Name='Choices' Margin='0,5,0,0'/>
    <TextBlock Text='Weather by Open-Meteo   ·   Cities by GeoNames' Foreground='#8E94A1' Margin='6,10,0,1' FontSize='11.5'/>
  </StackPanel>
</Border>";
        readonly TextBox search;
        readonly TextBlock status, hint;
        readonly StackPanel choices;
        readonly City saved;
        CancellationTokenSource pending;
        bool closed;
        public City Selected { get; private set; }

        public CityPicker(Overlay owner, City current, bool bottom, Window host=null)
        {
            Owner = host ?? owner;
            saved = current;
            Title = "Pulse Island • Weather";
            Width = 392;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            FontFamily = new FontFamily("Segoe UI");
            var root = (Border)XamlReader.Parse(View);
            Material.Apply(root,owner.Glass,true);
            Content = root;
            search = (TextBox)root.FindName("Search");
            choices = (StackPanel)root.FindName("Choices");
            status = (TextBlock)root.FindName("Status");
            hint = (TextBlock)root.FindName("Hint");
            ((Button)root.FindName("Find")).Click += delegate { Query(false); };
            ((Button)root.FindName("CancelButton")).Click += delegate { Close(); };
            search.TextChanged += delegate { Query(true); };
            PreviewKeyDown += OnKey;
            Left = owner.Left + (owner.Width - Width) / 2;
            Top = bottom ? owner.Top + owner.Height - 175 : owner.Top;
            SizeChanged += delegate { owner.PlacePanel(this, true); };
            Loaded += delegate { owner.PlacePanel(this, true); Activate(); search.Focus(); };
            Deactivated += delegate { if (IsLoaded && !closed) Close(); };
            Closing += delegate { closed = true; if (pending != null) pending.Cancel(); };
            Query(true);
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); return; }
            if (e.Key == Key.Enter && search.IsKeyboardFocused)
            {
                e.Handled = true;
                if (choices.Children.Count > 0) SelectCity((City)((Button)choices.Children[0]).Tag);
                else Query(false);
            }
            if (e.Key != Key.Down && e.Key != Key.Up) return;
            e.Handled = true;
            int index = choices.Children.IndexOf(Keyboard.FocusedElement as UIElement);
            index = Math.Min(choices.Children.Count - 1, index + (e.Key == Key.Down ? 1 : -1));
            if (index < 0) search.Focus(); else choices.Children[index].Focus();
        }

        void SelectCity(City place)
        {
            Selected = place;
            Close();
        }

        async void Query(bool wait)
        {
            if (pending != null) pending.Cancel();
            string query = search.Text.Trim();
            choices.Children.Clear();
            hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
            status.Visibility = Visibility.Visible;
            if (query.Length < 2)
            {
                status.Text = query.Length == 0 && saved != null ? "Current city is " + saved.Label :
                    "Enter at least two letters to search.";
                return;
            }
            status.Text = "Searching…";
            var request = new CancellationTokenSource();
            pending = request;
            try
            {
                if (wait) await Task.Delay(390, request.Token);
                var list = await WeatherApi.Search(query, request.Token);
                if (request.IsCancellationRequested || closed) return;
                if (list.Count == 0) { status.Text = "No matching cities. Try a nearby town."; return; }
                status.Visibility = Visibility.Collapsed;
                foreach (var city in list) Add(city);
            }
            catch (Exception)
            {
                if (!request.IsCancellationRequested && !closed) status.Text = "Search unavailable. Check your connection and retry.";
            }
            finally
            {
                if (pending == request) pending = null;
                request.Dispose();
            }
        }

        void Add(City city)
        {
            var row = new Button { Padding = new Thickness(12,7,10,7), Tag = city, ToolTip = city.Name + ", " + city.Area };
            var columns = new DockPanel();
            var arrow = new TextBlock { Text = "›", FontSize = 23, Foreground = Brushes.LightSteelBlue, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(arrow, Dock.Right);
            columns.Children.Add(arrow);
            var pair = new StackPanel { Margin = new Thickness(0,0,10,0) };
            pair.Children.Add(new TextBlock { Text = city.Name, Foreground = Brushes.White, FontSize = 15,
                FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            pair.Children.Add(new TextBlock { Text = city.Area, Foreground = Brushes.Silver, FontSize = 12.5,
                TextTrimming = TextTrimming.CharacterEllipsis });
            columns.Children.Add(pair);
            row.Content = columns;
            row.Click += delegate { SelectCity(city); };
            choices.Children.Add(row);
        }
    }
}
