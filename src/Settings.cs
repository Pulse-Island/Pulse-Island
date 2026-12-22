using System;
using System.Linq;
using IOPath = System.IO.Path;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace PulseIsland
{
    internal sealed class SettingsPanel : Window
    {
        const string View = @"
<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
    Background='#0F1015' BorderBrush='#35363F' BorderThickness='1' CornerRadius='27' Padding='22,19,22,18' UseLayoutRounding='True'>
  <Border.Resources>
    <Style x:Key='Caption' TargetType='TextBlock'>
      <Setter Property='Foreground' Value='#F5F5FA'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='FontSize' Value='15'/>
      <Setter Property='VerticalAlignment' Value='Center'/>
    </Style>
    <Style x:Key='Reading' TargetType='TextBlock' BasedOn='{StaticResource Caption}'>
      <Setter Property='HorizontalAlignment' Value='Right'/>
      <Setter Property='Foreground' Value='#B4CEFF'/>
      <Setter Property='Typography.NumeralAlignment' Value='Tabular'/>
    </Style>
    <Style TargetType='RadioButton'>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Foreground' Value='#ACB1C2'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='FontSize' Value='14'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='RadioButton'>
            <Border x:Name='surface' CornerRadius='12' Background='Transparent' Height='32'>
              <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'>
                <Setter Property='Foreground' Value='White'/>
              </Trigger>
              <Trigger Property='IsChecked' Value='True'>
                <Setter TargetName='surface' Property='Background' Value='#30394F'/>
                <Setter Property='Foreground' Value='#C8DCFF'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='Button'>
      <Setter Property='Background' Value='#23252F'/>
      <Setter Property='Foreground' Value='White'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FontSize' Value='14'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='surface' Background='{TemplateBinding Background}' CornerRadius='15' Padding='{TemplateBinding Padding}'>
              <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='Opacity' Value='.8'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter TargetName='surface' Property='Opacity' Value='.6'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <ControlTemplate x:Key='Rail' TargetType='RepeatButton'>
      <Grid Background='Transparent'>
        <Border Background='{TemplateBinding Background}' Height='6' VerticalAlignment='Center' CornerRadius='3' Margin='-2,0'/>
      </Grid>
    </ControlTemplate>
    <Style TargetType='Slider'>
      <Setter Property='Height' Value='36'/>
      <Setter Property='IsMoveToPointEnabled' Value='True'/>
      <Setter Property='IsSnapToTickEnabled' Value='True'/>
      <Setter Property='TickFrequency' Value='1'/>
      <Setter Property='SmallChange' Value='1'/>
      <Setter Property='LargeChange' Value='10'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Slider'>
            <Grid Background='Transparent'>
              <Border Height='6' Background='#373A46' CornerRadius='3' Margin='4,0'/>
              <Track x:Name='PART_Track'>
                <Track.DecreaseRepeatButton>
                  <RepeatButton Command='{x:Static Slider.DecreaseLarge}' Template='{StaticResource Rail}' Background='#96B9FF' Focusable='False'/>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
                  <Thumb Width='20' Height='20' Focusable='False'>
                    <Thumb.Template>
                      <ControlTemplate TargetType='Thumb'>
                        <Grid>
                          <Ellipse Fill='#F6F9FF'/>
                          <Ellipse x:Name='dot' Fill='#709AEF' Margin='6' Opacity='0'/>
                        </Grid>
                        <ControlTemplate.Triggers>
                          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='dot' Property='Opacity' Value='1'/></Trigger>
                          <Trigger Property='IsDragging' Value='True'><Setter TargetName='dot' Property='Opacity' Value='1'/></Trigger>
                        </ControlTemplate.Triggers>
                      </ControlTemplate>
                    </Thumb.Template>
                  </Thumb>
                </Track.Thumb>
                <Track.IncreaseRepeatButton>
                  <RepeatButton Command='{x:Static Slider.IncreaseLarge}' Template='{StaticResource Rail}' Background='Transparent' Focusable='False'/>
                </Track.IncreaseRepeatButton>
              </Track>
            </Grid>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style x:Key='Switch' TargetType='CheckBox'>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='CheckBox'>
            <Grid Height='34' Background='Transparent'>
              <TextBlock Text='{Binding Content,RelativeSource={RelativeSource TemplatedParent}}' Style='{StaticResource Caption}' Margin='1,0'/>
              <Border x:Name='toggle' HorizontalAlignment='Right' Width='44' Height='25' CornerRadius='13' Background='#494D5A'>
                <Ellipse x:Name='knob' Width='19' Height='19' Fill='White' Margin='3' HorizontalAlignment='Left' RenderTransformOrigin='.5,.5'/>
              </Border>
            </Grid>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Border.Resources>
  <StackPanel>
    <Grid Margin='0,0,0,14'>
      <TextBlock Text='Island settings' FontSize='21' FontWeight='SemiBold' VerticalAlignment='Center' Foreground='White'/>
      <Button x:Name='CloseButton' HorizontalAlignment='Right' Height='30' Width='30' AutomationProperties.Name='Close' ToolTip='Close'>
        <Path Data='M 0,0 L 9,9 M 9,0 L 0,9' StrokeThickness='1.7' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Stroke='#C6C7CF'/>
      </Button>
    </Grid>
    <Border Background='#1B1D25' CornerRadius='15' Padding='3' Margin='0,0,0,14'>
      <UniformGrid Columns='2'>
        <RadioButton x:Name='GeneralTab' Content='General' IsChecked='True' GroupName='Page'/>
        <RadioButton x:Name='GameTab' Content='Game mode' GroupName='Page'/>
      </UniformGrid>
    </Border>
    <Canvas Height='100' Width='348' HorizontalAlignment='Center' IsHitTestVisible='False'>
      <Canvas.Clip><RectangleGeometry Rect='0,0,348,100' RadiusX='16' RadiusY='16'/></Canvas.Clip>
      <Canvas.Background>
        <LinearGradientBrush StartPoint='.1,0' EndPoint='.48,1'>
          <GradientStop Color='#859BD7' Offset='0'/>
          <GradientStop Color='#DAB5D3' Offset='.56'/>
          <GradientStop Color='#FFCC95' Offset='1'/>
        </LinearGradientBrush>
      </Canvas.Background>
      <Ellipse Canvas.Left='231' Canvas.Top='30' Width='44' Height='44' Fill='#FFF1CA'/>
      <Path Fill='#C086A9' Data='M 0,53 Q 42,44 86,63 T 175,66 Q 240,38 305,60 L 350,55 L 350,100 L 0,100 Z'/>
      <Path Fill='#895F95' Data='M 0,57 Q 59,87 111,75 C 182,60 213,94 265,74 Q 318,55 350,68 L 350,100 L 0,100 Z'/>
      <Path Fill='#51467C' Data='M 0,82 C 59,64 98,89 143,85 S 222,83 245,86 Q 303,94 349,72 L 350,100 L 0,100 Z'/>
      <Path Fill='#322D57' Data='M 0,89 Q 47,85 93,94 T 240,93 Q 290,79 350,90 L 350,100 L 0,100 Z'/>
      <Border x:Name='Mini' Canvas.Left='129' Canvas.Top='12' Width='90' Height='24' CornerRadius='12' Background='#040406' BorderBrush='#35FFFFFF' BorderThickness='1'/>
    </Canvas>
    <Grid>
    <StackPanel x:Name='GeneralPanel'>
    <Grid Margin='1,22,1,0'>
      <TextBlock Style='{StaticResource Caption}' Text='Idle transparency'/>
      <TextBlock x:Name='OpacityValue' Style='{StaticResource Reading}'/>
    </Grid>
    <Slider x:Name='Transparency' Minimum='0' Maximum='95' AutomationProperties.Name='Idle transparency'/>
    <Grid Margin='1,18,1,0'>
      <TextBlock Style='{StaticResource Caption}' Text='Island size'/>
      <TextBlock x:Name='SizeValue' Style='{StaticResource Reading}'/>
    </Grid>
    <Slider x:Name='IslandSize' Minimum='70' Maximum='125' Value='100' AutomationProperties.Name='Island size'
            ToolTip='70% to 125% · Default 100%'/>
    <Grid Margin='1,18,1,0'>
      <TextBlock x:Name='Edge' Style='{StaticResource Caption}' Text='Distance from top'/>
      <TextBlock x:Name='GapValue' Style='{StaticResource Reading}'/>
    </Grid>
    <Slider x:Name='Gap' Minimum='0' AutomationProperties.Name='Distance from edge'/>
    <Border Height='1' Margin='0,18,0,18' Background='#2D303A'/>
    <CheckBox x:Name='Weather' Style='{StaticResource Switch}' Content='Weather when idle' AutomationProperties.Name='Weather when idle'/>
    <CheckBox x:Name='Startup' Style='{StaticResource Switch}' Content='Start with Windows' Margin='0,12,0,0'
              AutomationProperties.Name='Start with Windows' ToolTip='Open Pulse Island when you sign in to Windows'/>
    <TextBlock x:Name='StartupError' FontSize='12.5' Foreground='#FFB9AD' TextWrapping='Wrap' Margin='1,5,0,0' Visibility='Collapsed'/>
    </StackPanel>
    <StackPanel x:Name='GamePanel' Visibility='Hidden'>
      <CheckBox x:Name='Gaming' Style='{StaticResource Switch}' Content='Enable game mode' Margin='0,10,0,6'
                AutomationProperties.Name='Enable game mode' ToolTip='Use these settings while a game is in focus'/>
      <StackPanel x:Name='GameControls'>
      <Grid Margin='1,4,1,0'>
        <TextBlock Style='{StaticResource Caption}' Text='Game transparency'/>
        <TextBlock x:Name='GameOpacityValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='GameTransparency' Minimum='0' Maximum='95' AutomationProperties.Name='Game transparency'
              ToolTip='0% to 95% · Default 60%'/>
      <Grid Margin='1,7,1,0'>
        <TextBlock Style='{StaticResource Caption}' Text='Game size'/>
        <TextBlock x:Name='GameSizeValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='GameSize' Minimum='30' Maximum='100' AutomationProperties.Name='Game size'
              ToolTip='30% to 100% · Default 70%'/>
      <Grid Margin='1,7,1,0'>
        <TextBlock x:Name='GameEdge' Style='{StaticResource Caption}' Text='Distance from top'/>
        <TextBlock x:Name='GameGapValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='GameGap' Minimum='0' AutomationProperties.Name='Game distance from edge'/>
      <Border Height='1' Margin='0,6,0,10' Background='#2D303A'/>
      <Grid Margin='1,0,0,6'>
        <TextBlock Style='{StaticResource Caption}' Text='Custom games'/>
        <Button x:Name='AddGame' HorizontalAlignment='Right' Padding='13,6' Foreground='#B4CEFF' Background='#202B41'
                AutomationProperties.Name='Add game executable' ToolTip='Select one or more .exe files'>
          <StackPanel Orientation='Horizontal'>
            <Path Data='M 0,5 L 10,5 M 5,0 L 5,10' Stroke='#B4CEFF' StrokeThickness='1.6' StrokeStartLineCap='Round'
                  StrokeEndLineCap='Round' VerticalAlignment='Center' Margin='0,1,7,0'/>
            <TextBlock Text='Add .exe'/>
          </StackPanel>
        </Button>
      </Grid>
      <Grid Height='88'>
        <Border x:Name='EmptyGames' CornerRadius='12' Background='#191B23' Padding='14,0'>
          <TextBlock Text='Games are detected automatically. Add an .exe here if a game is missed.' TextWrapping='Wrap'
                     FontSize='13.5' LineHeight='20' VerticalAlignment='Center' Foreground='#ADB4C7'/>
        </Border>
        <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled' Focusable='False'>
          <ScrollViewer.Resources>
            <Style TargetType='ScrollBar'>
              <Setter Property='Width' Value='10'/>
              <Setter Property='Template'>
                <Setter.Value>
                  <ControlTemplate TargetType='ScrollBar'>
                    <Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
                      <Track.DecreaseRepeatButton>
                        <RepeatButton Command='{x:Static ScrollBar.PageUpCommand}' Background='Transparent' Template='{StaticResource Rail}' Focusable='False'/>
                      </Track.DecreaseRepeatButton>
                      <Track.Thumb>
                        <Thumb Cursor='Hand'>
                          <Thumb.Template>
                            <ControlTemplate TargetType='Thumb'>
                              <Border Background='#525A71' Margin='5,0,0,0' CornerRadius='3'/>
                            </ControlTemplate>
                          </Thumb.Template>
                        </Thumb>
                      </Track.Thumb>
                      <Track.IncreaseRepeatButton>
                        <RepeatButton Command='{x:Static ScrollBar.PageDownCommand}' Background='Transparent' Template='{StaticResource Rail}' Focusable='False'/>
                      </Track.IncreaseRepeatButton>
                    </Track>
                  </ControlTemplate>
                </Setter.Value>
              </Setter>
            </Style>
          </ScrollViewer.Resources>
          <ItemsControl x:Name='GameList'>
            <ItemsControl.ItemTemplate>
              <DataTemplate>
                <DockPanel Height='44' ToolTip='{Binding Key}'>
                  <Button DockPanel.Dock='Right' Width='26' Height='26' Margin='8,0,2,0' Tag='{Binding Key}'
                          ToolTip='Remove from list' AutomationProperties.Name='{Binding RemoveLabel}'>
                    <Path Data='M 0,0 L 8,8 M 8,0 L 0,8' StrokeThickness='1.5' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Stroke='#C6C7CF'/>
                  </Button>
                  <StackPanel VerticalAlignment='Center' Margin='1,0'>
                    <TextBlock Text='{Binding Name}' Foreground='#EDF1FE' FontSize='13.5' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/>
                    <TextBlock Text='{Binding Folder}' Foreground='#A4AABE' FontSize='12' TextTrimming='CharacterEllipsis'/>
                  </StackPanel>
                </DockPanel>
              </DataTemplate>
            </ItemsControl.ItemTemplate>
          </ItemsControl>
        </ScrollViewer>
      </Grid>
      </StackPanel>
    </StackPanel>
    </Grid>
    <Grid Margin='0,18,0,0'>
      <Button x:Name='Reset' Content='Reset sliders' HorizontalAlignment='Left' Padding='15,8'/>
      <Button x:Name='Done' Content='Done' IsDefault='True' HorizontalAlignment='Right' Background='#B4CDFF' Foreground='#0D172C' Padding='24,8'/>
    </Grid>
  </StackPanel>
</Border>";

        readonly Slider transparency, gap, islandSize;
        readonly TextBlock percent, pixels, sizeText;
        readonly Border mini;
        readonly Slider gameTransparency, gameSize, gameGap;
        readonly TextBlock gamePercent, gameSizeText, gamePixels;
        readonly CheckBox gaming;
        readonly RadioButton gameTab;
        readonly ItemsControl gameList;
        readonly Border emptyGames;
        readonly bool bottom;
        public event Action<int, int, int> Adjusted;
        public event Action<bool> WeatherChanged;
        public event Action<bool> GamingChanged;
        public event Action<bool> GamePreviewChanged;

        internal SettingsPanel(Overlay owner, int transparencyValue, int distance, int maximum, bool fromBottom, bool weather, StartupShortcut startup = null)
        {
            Owner = owner;
            Title = "Pulse Island • Settings";
            Width = 394;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            FontFamily = new FontFamily("Segoe UI");
            bottom = fromBottom;
            Left = owner.Left;
            Top = owner.Top;
            var root = (Border)XamlReader.Parse(View);
            Content = root;
            var edge = (TextBlock)root.FindName("Edge");
            edge.Text = fromBottom ? "Distance from bottom" : "Distance from top";
            transparency = (Slider)root.FindName("Transparency");
            islandSize = (Slider)root.FindName("IslandSize");
            islandSize.Value = owner.SizePercent;
            sizeText = (TextBlock)root.FindName("SizeValue");
            gap = (Slider)root.FindName("Gap");
            System.Windows.Automation.AutomationProperties.SetName(gap, edge.Text);
            percent = (TextBlock)root.FindName("OpacityValue");
            pixels = (TextBlock)root.FindName("GapValue");
            mini = (Border)root.FindName("Mini");
            gameTab = (RadioButton)root.FindName("GameTab");
            gaming = (CheckBox)root.FindName("Gaming");
            gaming.IsChecked = owner.ShrinkGames;
            AnimateSwitch(gaming);
            var gameControls = (StackPanel)root.FindName("GameControls");
            var reset = (Button)root.FindName("Reset");
            gameTransparency = (Slider)root.FindName("GameTransparency");
            gameSize = (Slider)root.FindName("GameSize");
            gameGap = (Slider)root.FindName("GameGap");
            gamePixels = (TextBlock)root.FindName("GameGapValue");
            ((TextBlock)root.FindName("GameEdge")).Text = edge.Text;
            System.Windows.Automation.AutomationProperties.SetName(gameGap, "Game " + edge.Text.ToLowerInvariant());
            gameGap.Maximum = maximum;
            gameGap.Value = owner.GameDistance;
            gamePercent = (TextBlock)root.FindName("GameOpacityValue");
            gameSizeText = (TextBlock)root.FindName("GameSizeValue");
            gameList = (ItemsControl)root.FindName("GameList");
            emptyGames = (Border)root.FindName("EmptyGames");
            gameSize.Value = owner.GameSizePercent;
            gameTransparency.Value = owner.GameTransparencyPercent;
            gameSize.ValueChanged += delegate { UpdateGameAppearance(owner); };
            gameTransparency.ValueChanged += delegate { UpdateGameAppearance(owner); };
            gameGap.ValueChanged += delegate {
                // A desktop size change can lower the safe maximum without changing the saved game gap.
                if (gameTab.IsChecked != true || gaming.IsChecked != true) return;
                owner.AdjustGameDistance((int)Math.Round(gameGap.Value));
                UpdatePreview(false);
            };
            ((Button)root.FindName("AddGame")).Click += delegate { if (gaming.IsChecked == true) ChooseGames(owner); };
            gameList.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object source, RoutedEventArgs args) {
                var button = args.OriginalSource as Button;
                if (gaming.IsChecked != true || button == null || !(button.Tag is string)) return;
                owner.RemoveCustomGame((string)button.Tag);
                RefreshGames(owner);
            }));
            RefreshGames(owner);
            Action updateControls = delegate {
                bool enabled = gaming.IsChecked == true;
                gameControls.IsEnabled = enabled;
                gameControls.Opacity = enabled ? 1 : .45;
                reset.IsEnabled = enabled || gameTab.IsChecked != true;
                reset.Opacity = reset.IsEnabled ? 1 : .45;
                UpdatePreview(false);
            };
            RoutedEventHandler switchPage = delegate {
                bool game = gameTab.IsChecked == true;
                ((StackPanel)root.FindName("GeneralPanel")).Visibility = game ? Visibility.Hidden : Visibility.Visible;
                ((StackPanel)root.FindName("GamePanel")).Visibility = game ? Visibility.Visible : Visibility.Hidden;
                updateControls();
                if (GamePreviewChanged != null) GamePreviewChanged(game);
            };
            gameTab.Checked += switchPage;
            ((RadioButton)root.FindName("GeneralTab")).Checked += switchPage;
            RoutedEventHandler toggleGaming = delegate {
                updateControls();
                if (GamingChanged != null) GamingChanged(gaming.IsChecked == true);
            };
            gaming.Checked += toggleGaming;
            gaming.Unchecked += toggleGaming;
            var toggle = (CheckBox)root.FindName("Weather");
            toggle.IsChecked = weather;
            AnimateSwitch(toggle);
            toggle.Click += delegate { if (WeatherChanged != null) WeatherChanged(toggle.IsChecked == true); };
            ConfigureStartup((CheckBox)root.FindName("Startup"), (TextBlock)root.FindName("StartupError"),
                startup ?? new StartupShortcut());
            gap.Maximum = maximum;
            gap.Value = distance;
            transparency.Value = transparencyValue;
            transparency.ValueChanged += delegate { UpdatePreview(); };
            gap.ValueChanged += delegate { UpdatePreview(); };
            islandSize.ValueChanged += delegate {
                gap.Maximum = owner.SizeLimit((int)Math.Round(islandSize.Value));
                gameGap.Maximum = gap.Maximum;
                UpdatePreview();
            };
            ((Button)root.FindName("CloseButton")).Click += delegate { Close(); };
            ((Button)root.FindName("Done")).Click += delegate { Close(); };
            reset.Click += delegate {
                if (gameTab.IsChecked == true)
                {
                    if (gaming.IsChecked != true) return;
                    gameSize.Value = Island.DefaultGameSize;
                    gameTransparency.Value = Island.DefaultGameTransparency;
                    gameGap.Value = bottom ? 6 : 16;
                    return;
                }
                transparency.Value = 44;
                islandSize.Value = 100;
                gap.Value = bottom ? 6 : 16;
            };
            PreviewKeyDown += delegate(object sender, KeyEventArgs args) {
                if (args.Key == Key.Escape) { args.Handled = true; Close(); }
            };
            Loaded += delegate { owner.PlacePanel(this, false); Activate(); };
            DpiChanged += delegate { Dispatcher.BeginInvoke(new Action(delegate { if (IsLoaded) owner.PlacePanel(this, false); })); };
            updateControls();
        }

        void ChooseGames(Overlay owner)
        {
            var picker = new Microsoft.Win32.OpenFileDialog {
                Title = "Choose game executables", Filter = "Applications (*.exe)|*.exe", DefaultExt = ".exe",
                CheckFileExists = true, CheckPathExists = true, Multiselect = true, RestoreDirectory = true
            };
            if (picker.ShowDialog(this) != true) return;
            if (!owner.AddCustomGames(picker.FileNames))
                MessageBox.Show(this, "Some files could not be added. Choose existing .exe files.",
                    "Custom games", MessageBoxButton.OK, MessageBoxImage.Information);
            RefreshGames(owner);
        }

        void RefreshGames(Overlay owner)
        {
            var rows = owner.CustomGames().Select(key => new {
                Key = key, Name = IOPath.GetFileName(key),
                Folder = IOPath.IsPathRooted(key) ? IOPath.GetDirectoryName(key) : "All locations",
                RemoveLabel = "Remove " + IOPath.GetFileName(key)
            }).ToArray();
            gameList.ItemsSource = rows;
            emptyGames.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        }

        void UpdateGameAppearance(Overlay owner)
        {
            if (gaming.IsChecked != true) return;
            owner.AdjustGameAppearance((int)Math.Round(gameSize.Value), (int)Math.Round(gameTransparency.Value));
            UpdatePreview(false);
        }

        static void ConfigureStartup(CheckBox box, TextBlock message, StartupShortcut startup)
        {
            bool confirmed = false;
            try { confirmed = startup.Enabled; }
            catch
            {
                message.Text = "Windows couldn't read the startup shortcut.";
                message.Visibility = Visibility.Visible;
            }
            box.IsChecked = confirmed;
            AnimateSwitch(box);
            box.Click += delegate {
                bool selected = box.IsChecked == true;
                try
                {
                    startup.SetEnabled(selected);
                    if (startup.Enabled != selected) throw new System.IO.IOException();
                    confirmed = selected;
                    message.Visibility = Visibility.Collapsed;
                }
                catch (Exception ex)
                {
                    box.IsChecked = confirmed;
                    message.Text = ex is InvalidOperationException ? ex.Message :
                        "Windows couldn't update startup. Check access to your Startup folder.";
                    message.Visibility = Visibility.Visible;
                }
            };
        }

        static void AnimateSwitch(CheckBox box)
        {
            box.ApplyTemplate();
            var rail = (Border)box.Template.FindName("toggle", box);
            var knob = (Ellipse)box.Template.FindName("knob", box);
            var background = new SolidColorBrush();
            var fill = new SolidColorBrush();
            rail.Background = background;
            knob.Fill = fill;
            var stretch = new ScaleTransform();
            var shift = new TranslateTransform();
            var transforms = new TransformGroup();
            transforms.Children.Add(stretch);
            transforms.Children.Add(shift);
            knob.RenderTransform = transforms;

            Action<bool> draw = delegate(bool animate) {
                bool on = box.IsChecked == true;
                var target = on ? 19.0 : 0.0;
                // Sample the currently rendered value to support reversing a switch mid-slide.
                double start = shift.X;
                double width = stretch.ScaleX;
                shift.X = target;
                stretch.ScaleX = 1;
                var blue = Color.FromRgb(150,185,255);
                var gray = Color.FromRgb(73,77,90);
                var navy = Color.FromRgb(18,33,62);
                FadeSwitchColor(background, on ? blue : gray, animate);
                FadeSwitchColor(fill, on ? navy : Colors.White, animate);
                if (!animate)
                {
                    shift.BeginAnimation(TranslateTransform.XProperty, null);
                    stretch.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    return;
                }
                var slide = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
                slide.KeyFrames.Add(new LinearDoubleKeyFrame(start, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                slide.KeyFrames.Add(new SplineDoubleKeyFrame(target + .035 * (target - start),
                    KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(175)), new KeySpline(.22,.15,.22,1)));
                slide.KeyFrames.Add(new SplineDoubleKeyFrame(target,
                    KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(250)), new KeySpline(.27,0,.4,1)));
                var pulse = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
                pulse.KeyFrames.Add(new LinearDoubleKeyFrame(width, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                pulse.KeyFrames.Add(new SplineDoubleKeyFrame(1.17,
                    KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(65)), new KeySpline(.2,0,.3,1)));
                pulse.KeyFrames.Add(new SplineDoubleKeyFrame(1,
                    KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), new KeySpline(.2,0,.35,1)));
                shift.BeginAnimation(TranslateTransform.XProperty, slide);
                stretch.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            };
            draw(false);
            RoutedEventHandler changed = delegate { draw(box.IsLoaded && SystemParameters.ClientAreaAnimation); };
            box.Checked += changed;
            box.Unchecked += changed;
        }

        static void FadeSwitchColor(SolidColorBrush brush, Color target, bool animate)
        {
            var start = brush.Color;
            brush.Color = target;
            brush.BeginAnimation(SolidColorBrush.ColorProperty, animate ?
                new ColorAnimation(start, target, TimeSpan.FromMilliseconds(185)) {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.Stop
                } : null);
        }

        void UpdatePreview(bool notifyGeneral = true)
        {
            int amount = (int)Math.Round(transparency.Value);
            int distance = (int)Math.Round(gap.Value);
            int size = (int)Math.Round(islandSize.Value);
            percent.Text = amount + "%";
            pixels.Text = distance + " px";
            sizeText.Text = size + "%";
            gamePercent.Text = Math.Round(gameTransparency.Value) + "%";
            gameSizeText.Text = Math.Round(gameSize.Value) + "%";
            gamePixels.Text = Math.Round(gameGap.Value) + " px";
            if (notifyGeneral && Adjusted != null) Adjusted(amount, distance, size);
            if (gameTab.IsChecked == true && gaming.IsChecked == true)
            {
                amount = (int)Math.Round(gameTransparency.Value);
                size = (int)Math.Round(gameSize.Value);
                distance = (int)Math.Round(gameGap.Value);
            }
            mini.Width = 90 * size / 100.0;
            mini.Height = 24 * size / 100.0;
            mini.CornerRadius = new CornerRadius(mini.Height * .5);
            Canvas.SetLeft(mini, (348 - mini.Width) * .5);
            mini.Opacity = 1 - amount / 100.0;
            double offset = 6 + (88 - mini.Height) * distance / Math.Max(1, gap.Maximum);
            Canvas.SetTop(mini, bottom ? 100 - mini.Height - offset : offset);
        }
    }
}
