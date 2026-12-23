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
      <Setter Property='Foreground' Value='{DynamicResource ReadingColor}'/>
      <Setter Property='Typography.NumeralAlignment' Value='Tabular'/>
    </Style>
    <Style x:Key='Section' TargetType='TextBlock'>
      <Setter Property='Foreground' Value='{DynamicResource ReadingColor}'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='FontSize' Value='13'/>
      <Setter Property='Margin' Value='2,0,0,7'/>
    </Style>
    <Style x:Key='SectionBox' TargetType='Border'>
      <Setter Property='Background' Value='{DynamicResource SectionFill}'/>
      <Setter Property='CornerRadius' Value='16'/>
      <Setter Property='BorderThickness' Value='1'/>
      <Setter Property='BorderBrush' Value='{DynamicResource PanelEdge}'/>
      <Setter Property='Padding' Value='12,8'/>
      <Setter Property='Margin' Value='0,0,0,17'/>
    </Style>
    <Style TargetType='RadioButton'>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Foreground' Value='{DynamicResource Muted}'/>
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
                <Setter Property='Foreground' Value='{DynamicResource Active}'/>
              </Trigger>
              <Trigger Property='IsEnabled' Value='False'>
                <Setter Property='Foreground' Value='#858A9B'/>
                <Setter Property='Cursor' Value='Arrow'/>
                <Setter TargetName='surface' Property='Background' Value='{DynamicResource Inset}'/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='Button'>
      <Setter Property='Background' Value='{DynamicResource Control}'/>
      <Setter Property='Foreground' Value='White'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FontSize' Value='14'/>
      <Setter Property='FontWeight' Value='SemiBold'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='surface' Background='{TemplateBinding Background}' CornerRadius='15' BorderThickness='1' BorderBrush='{DynamicResource PanelEdge}' Padding='{TemplateBinding Padding}'>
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
      <Setter Property='Height' Value='32'/>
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
              <Border Height='6' Background='{DynamicResource RailFill}' CornerRadius='3' Margin='4,0'/>
              <Track x:Name='PART_Track'>
                <Track.DecreaseRepeatButton>
                  <RepeatButton Command='{x:Static Slider.DecreaseLarge}' Template='{StaticResource Rail}' Background='{DynamicResource Progress}' Focusable='False'/>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
                  <Thumb Width='20' Height='20' Focusable='False'>
                    <Thumb.Template>
                      <ControlTemplate TargetType='Thumb'>
                        <Grid>
                          <Ellipse Fill='{DynamicResource ThumbFill}'/>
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
              <Border HorizontalAlignment='Right' Width='44' Height='25' CornerRadius='13' Background='{DynamicResource Gleam}'
                      BorderBrush='{DynamicResource PanelEdge}' BorderThickness='1' IsHitTestVisible='False'/>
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
    <Border Background='{DynamicResource Inset}' CornerRadius='15' Padding='3' Margin='0,0,0,14'>
      <Grid>
        <Canvas IsHitTestVisible='False'>
          <Border x:Name='PageMarker' Background='{DynamicResource Selection}' BorderBrush='{DynamicResource PanelEdge}' BorderThickness='1' CornerRadius='12'/>
        </Canvas>
        <UniformGrid x:Name='PageOptions' Columns='4'>
          <RadioButton x:Name='LayoutTab' Content='Layout' FontSize='13' IsChecked='True' GroupName='Page'/>
          <RadioButton x:Name='GeneralTab' Content='General' FontSize='13' GroupName='Page'/>
          <RadioButton x:Name='GameTab' Content='Game mode' FontSize='13' GroupName='Page'/>
          <RadioButton x:Name='LyricsTab' Content='Lyrics' FontSize='13' GroupName='Page'/>
        </UniformGrid>
      </Grid>
    </Border>
    <Grid ClipToBounds='True' Margin='-6,0'>
    <Grid x:Name='PageBody' Margin='6,0'>
    <StackPanel x:Name='AppearancePanel'>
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
      <TextBlock x:Name='MiniTime' Foreground='White' TextAlignment='Center' FontWeight='SemiBold'/>
    </Canvas>
    <Grid>
    <StackPanel x:Name='LayoutPanel'>
    <DockPanel Margin='1,12,0,0'>
      <TextBlock Style='{StaticResource Caption}' Text='Island position' Width='122'/>
      <Border Background='{DynamicResource Inset}' CornerRadius='14' Padding='3'>
        <Grid>
          <Canvas IsHitTestVisible='False'>
            <Border x:Name='IslandPositionMarker' Background='{DynamicResource Selection}' BorderBrush='{DynamicResource PanelEdge}' BorderThickness='1' CornerRadius='12'/>
          </Canvas>
          <UniformGrid x:Name='IslandPositionOptions' Columns='2'>
            <RadioButton x:Name='IslandTop' Content='Top center' FontSize='13' GroupName='IslandPosition'/>
            <RadioButton x:Name='IslandBottom' Content='Bottom center' FontSize='13' GroupName='IslandPosition'/>
          </UniformGrid>
        </Grid>
      </Border>
    </DockPanel>
    <Grid Margin='1,10,1,0'>
      <TextBlock Style='{StaticResource Caption}' Text='Idle transparency'/>
      <TextBlock x:Name='OpacityValue' Style='{StaticResource Reading}'/>
    </Grid>
    <Slider x:Name='Transparency' Minimum='0' Maximum='95' AutomationProperties.Name='Idle transparency'/>
    <Grid Margin='1,9,1,0'>
      <TextBlock Style='{StaticResource Caption}' Text='Island size'/>
      <TextBlock x:Name='SizeValue' Style='{StaticResource Reading}'/>
    </Grid>
    <Slider x:Name='IslandSize' Minimum='70' Maximum='125' Value='100' AutomationProperties.Name='Island size'
            ToolTip='70% to 125% · Default 100%'/>
    <Grid Margin='1,9,1,0'>
      <TextBlock Style='{StaticResource Caption}' Text='Island width'/>
      <TextBlock x:Name='WidthValue' Style='{StaticResource Reading}'/>
    </Grid>
    <Slider x:Name='IslandWidth' Minimum='80' Maximum='140' Value='100' AutomationProperties.Name='Island width'
            ToolTip='Adjust width without changing height · Default 100%'/>
    <Grid Margin='1,9,1,0'>
      <TextBlock x:Name='Edge' Style='{StaticResource Caption}' Text='Distance from top'/>
      <TextBlock x:Name='GapValue' Style='{StaticResource Reading}'/>
    </Grid>
    <Slider x:Name='Gap' Minimum='0' AutomationProperties.Name='Distance from edge'/>
    </StackPanel>
    <StackPanel x:Name='GamePanel' Visibility='Collapsed'>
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
        <TextBlock Style='{StaticResource Caption}' Text='Game width'/>
        <TextBlock x:Name='GameWidthValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='GameWidth' Minimum='80' Maximum='140' Value='100' AutomationProperties.Name='Game width'
              ToolTip='Adjust game width without changing height · Default 100%'/>
      <Grid Margin='1,7,1,0'>
        <TextBlock x:Name='GameEdge' Style='{StaticResource Caption}' Text='Distance from top'/>
        <TextBlock x:Name='GameGapValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='GameGap' Minimum='0' AutomationProperties.Name='Game distance from edge'/>
      <Border Height='1' Margin='0,6,0,10' Background='{DynamicResource Divider}'/>
      <Grid Margin='1,0,0,6'>
        <TextBlock Style='{StaticResource Caption}' Text='Custom games'/>
        <Button x:Name='AddGame' HorizontalAlignment='Right' Padding='13,6' Foreground='{DynamicResource ReadingColor}' Background='{DynamicResource ActionFill}'
                AutomationProperties.Name='Add game executable' ToolTip='Select one or more .exe files'>
          <StackPanel Orientation='Horizontal'>
            <Path Data='M 0,5 L 10,5 M 5,0 L 5,10' Stroke='{DynamicResource ReadingColor}' StrokeThickness='1.6' StrokeStartLineCap='Round'
                  StrokeEndLineCap='Round' VerticalAlignment='Center' Margin='0,1,7,0'/>
            <TextBlock Text='Add .exe'/>
          </StackPanel>
        </Button>
      </Grid>
      <Grid Height='88'>
        <Border x:Name='EmptyGames' CornerRadius='12' Background='{DynamicResource SectionFill}' Padding='14,0'>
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
    </StackPanel>
    <StackPanel x:Name='GeneralPanel' Visibility='Collapsed'>
      <TextBlock Text='Idle island' Style='{StaticResource Section}'/>
      <Border Style='{StaticResource SectionBox}'>
        <StackPanel>
          <CheckBox x:Name='Weather' Style='{StaticResource Switch}' Content='Weather when idle' AutomationProperties.Name='Weather when idle'/>
          <CheckBox x:Name='ShowTime' Style='{StaticResource Switch}' Content='Show time when idle' Margin='0,4,0,0'
                    ToolTip='Use the selected city or your PC clock if no city is selected'/>
          <DockPanel x:Name='ClockRow' Margin='1,6,0,2' Visibility='Collapsed'>
            <TextBlock Text='Time format' Style='{StaticResource Caption}' Width='126'/>
            <Border Background='{DynamicResource Inset}' CornerRadius='15' Padding='3'>
              <Grid>
                <Canvas IsHitTestVisible='False'>
                  <Border x:Name='FormatMarker' Background='{DynamicResource Selection}' BorderBrush='{DynamicResource PanelEdge}' BorderThickness='1' CornerRadius='12'/>
                </Canvas>
                <UniformGrid x:Name='FormatOptions' Columns='2'>
                  <RadioButton x:Name='Hour24' GroupName='Format' Content='24 hour' FontSize='13'/>
                  <RadioButton x:Name='Hour12' GroupName='Format' Content='12 hour' FontSize='13'/>
                </UniformGrid>
              </Grid>
            </Border>
          </DockPanel>
          <StackPanel x:Name='CityRow' Visibility='Collapsed'>
            <Border Height='1' Background='{DynamicResource Divider}' Margin='0,8,0,10'/>
            <DockPanel Margin='1,0,0,3'>
              <Button DockPanel.Dock='Right' x:Name='ChangeCity' Padding='12,7' FontSize='13' Background='{DynamicResource ActionFill}' Foreground='#C0D7FF' Margin='8,0,0,0'/>
              <Path DockPanel.Dock='Left' Data='M 7,18 C 6,16 0,11 0,7 A 7,7 0 1 1 14,7 C 14,11 8,16 7,18 Z M 9.5,7 A 2.5,2.5 0 1 1 4.5,7 A 2.5,2.5 0 1 1 9.5,7 Z'
                    Stroke='#A6B3CD' StrokeThickness='1.5' VerticalAlignment='Center' Margin='1,0,9,0'/>
              <TextBlock x:Name='CityLabel' FontSize='13.5' Foreground='#D3D7E5' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
            </DockPanel>
          </StackPanel>
        </StackPanel>
      </Border>
      <TextBlock Text='Playback' Style='{StaticResource Section}'/>
      <Border Style='{StaticResource SectionBox}'>
        <StackPanel>
          <CheckBox x:Name='CollapseInPlayer' Style='{StaticResource Switch}' Content='Collapse when player is focused'
                    ToolTip='Show the idle pill while the playback app is in front. For browsers this applies to all tabs.'/>
          <CheckBox x:Name='AnimateBars' Style='{StaticResource Switch}' Content='Animate equalizer bars' Margin='0,6,0,0'
                    ToolTip='Animate the five bars in the player and next to Lyrics'/>
          <StackPanel x:Name='SpeedRow' Visibility='Collapsed'>
            <Border Height='1' Background='{DynamicResource Divider}' Margin='0,8,0,12'/>
            <Grid Margin='1,0,1,1'>
              <StackPanel Orientation='Horizontal'>
                <TextBlock Text='Equalizer speed' Style='{StaticResource Caption}'/>
                <ContentControl x:Name='SpeedPreview' VerticalAlignment='Center' Margin='10,0,0,0'/>
              </StackPanel>
              <TextBlock x:Name='SpeedValue' Style='{StaticResource Reading}'/>
            </Grid>
            <Slider x:Name='BarSpeed' Minimum='25' Maximum='200' Value='100' TickFrequency='5' SmallChange='5' LargeChange='25'
                    AutomationProperties.Name='Equalizer speed' ToolTip='25% to 200% · Default 100%'/>
          </StackPanel>
        </StackPanel>
      </Border>
      <TextBlock Text='System' Style='{StaticResource Section}'/>
      <Border Style='{StaticResource SectionBox}' Margin='0'>
        <StackPanel>
          <CheckBox x:Name='SettingsAnimations' Content='Settings animations' Style='{StaticResource Switch}' Margin='0,0,0,4'
                    ToolTip='Animate tabs, option selectors and toggle switches in Settings'/>
          <CheckBox x:Name='LiquidGlass' Content='Liquid Glass' Style='{StaticResource Switch}' Margin='0,0,0,4'
                    ToolTip='Use translucent panels, reflective edges and soft highlights'/>
          <CheckBox x:Name='Startup' Style='{StaticResource Switch}' Content='Start with Windows'
                    AutomationProperties.Name='Start with Windows' ToolTip='Open Pulse Island when you sign in to Windows'/>
          <TextBlock x:Name='StartupError' FontSize='12.5' Foreground='#FFB9AD' TextWrapping='Wrap' Margin='1,5,0,0' Visibility='Collapsed'/>
          <Border Height='1' Margin='0,8,0,12' Background='{DynamicResource Divider}'/>
          <DockPanel Margin='1,0,0,5'>
            <Button x:Name='UpdateButton' DockPanel.Dock='Right' VerticalAlignment='Center' Padding='12,7' Margin='6,0,0,0'
                    Background='{DynamicResource ActionFill}' Foreground='#C0D7FF' FontSize='13'/>
            <StackPanel>
              <TextBlock x:Name='UpdateVersion' Style='{StaticResource Caption}'/>
              <TextBlock x:Name='UpdateStatus' FontSize='12.5' Foreground='#B8BED0' Margin='0,3,0,0' TextWrapping='Wrap'/>
            </StackPanel>
          </DockPanel>
        </StackPanel>
      </Border>
    </StackPanel>
    <StackPanel x:Name='LyricsPanel' Visibility='Collapsed'>
      <Border CornerRadius='18' Height='162' Padding='12,9'>
        <Border.Background>
          <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
            <GradientStop Color='#526AA6' Offset='0'/>
            <GradientStop Color='#886797' Offset='.6'/>
            <GradientStop Color='#E69B83' Offset='1'/>
          </LinearGradientBrush>
        </Border.Background>
        <Grid>
          <Viewbox x:Name='LyricPreview' StretchDirection='DownOnly' Stretch='Uniform'/>
        </Grid>
      </Border>
      <CheckBox x:Name='ShowLyrics' Style='{StaticResource Switch}' Content='Show lyrics'
                AutomationProperties.Name='Show lyrics' Margin='0,9,0,0'/>
      <TextBlock Text='When enabled, Pulse Island sends the title, artist and duration of playing media to LRCLIB, including browser videos.' TextWrapping='Wrap'
                 FontSize='13' LineHeight='18' Foreground='#B9BED0' Margin='1,4,0,12'/>
      <Border CornerRadius='11' Background='{DynamicResource SectionFill}' Padding='12,9'>
        <TextBlock x:Name='LyricStatus' FontSize='13' Foreground='{DynamicResource ReadingColor}' FontWeight='SemiBold' TextWrapping='Wrap'/>
      </Border>
      <TextBlock Style='{StaticResource Caption}' Text='Lyrics position' Margin='1,12,0,7'/>
      <Border Background='{DynamicResource Inset}' CornerRadius='15' Padding='2'>
        <Grid>
          <Canvas IsHitTestVisible='False'>
            <Border x:Name='LyricPositionMarker' Background='{DynamicResource Selection}' BorderBrush='{DynamicResource PanelEdge}' BorderThickness='1' CornerRadius='12'/>
          </Canvas>
          <UniformGrid x:Name='LyricPositionOptions' Columns='3' Rows='2'>
            <RadioButton x:Name='Slot0' Content='Top left' GroupName='LyricPosition' Margin='1' FontSize='13'/>
            <RadioButton x:Name='Slot1' Content='Top center' GroupName='LyricPosition' Margin='1' FontSize='13'/>
            <RadioButton x:Name='Slot2' Content='Top right' GroupName='LyricPosition' Margin='1' FontSize='13'/>
            <RadioButton x:Name='Slot3' Content='Bottom left' GroupName='LyricPosition' Margin='1' FontSize='13'/>
            <RadioButton x:Name='Slot4' Content='Bottom center' GroupName='LyricPosition' Margin='1' FontSize='13'/>
            <RadioButton x:Name='Slot5' Content='Bottom right' GroupName='LyricPosition' Margin='1' FontSize='13'/>
          </UniformGrid>
        </Grid>
      </Border>
      <Grid Margin='1,12,1,0'>
        <TextBlock Style='{StaticResource Caption}' Text='Text size'/>
        <TextBlock x:Name='LyricSizeValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='LyricSize' Minimum='14' Maximum='32' LargeChange='2' AutomationProperties.Name='Lyrics text size'/>
      <Grid Margin='1,9,1,0'>
        <TextBlock Style='{StaticResource Caption}' Text='Lines shown'/>
        <TextBlock x:Name='LyricLinesValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='LyricLines' Minimum='1' Maximum='5' LargeChange='1' AutomationProperties.Name='Lyric lines shown'/>
      <Grid Margin='1,9,1,0'>
        <TextBlock Style='{StaticResource Caption}' Text='Background transparency'/>
        <TextBlock x:Name='LyricTransparencyValue' Style='{StaticResource Reading}'/>
      </Grid>
      <Slider x:Name='LyricTransparency' Minimum='0' Maximum='100' AutomationProperties.Name='Lyrics background transparency'/>
      <TextBlock Text='Hold Alt to fade lyrics. Game mode shows text only.' FontSize='13' Foreground='#B9BED0' Margin='1,0,0,0'/>
    </StackPanel>
    </Grid>
    </Grid>
    <Grid Margin='0,18,0,0'>
      <Button x:Name='Reset' Content='Reset sliders' HorizontalAlignment='Left' Padding='15,8'/>
      <Button x:Name='Done' Content='Done' IsDefault='True' HorizontalAlignment='Right' Background='{DynamicResource Primary}' Foreground='#0D172C' Padding='24,8'/>
    </Grid>
  </StackPanel>
</Border>";

        readonly Slider transparency, gap, islandSize;
        readonly Slider islandWidth, gameWidth;
        readonly TextBlock widthText, gameWidthText, lyricStatus;
        readonly TextBlock percent, pixels, sizeText;
        readonly Border mini;
        readonly Slider gameTransparency, gameSize, gameGap;
        readonly TextBlock gamePercent, gameSizeText, gamePixels;
        readonly CheckBox gaming;
        readonly RadioButton gameTab;
        readonly ItemsControl gameList;
        readonly Border emptyGames;
        readonly LyricCard sample;
        readonly SolidColorBrush speedTint = new SolidColorBrush();
        double tallest;
        internal double PageHeight { get; private set; }
        bool bottom, changingEdge;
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
            owner.BindUpdates(this, root);
            var effects=(CheckBox)root.FindName("SettingsAnimations");
            effects.IsChecked=owner.SettingsAnimations;
            RoutedEventHandler changeEffects=delegate {
                owner.SetSettingsAnimations(effects.IsChecked==true);
                if (!owner.SettingsAnimations && stopMotion!=null) stopMotion();
            };
            effects.Checked+=changeEffects;
            effects.Unchecked+=changeEffects;
            AnimateSwitch(effects);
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
            islandWidth = (Slider)root.FindName("IslandWidth");
            gameWidth = (Slider)root.FindName("GameWidth");
            widthText = (TextBlock)root.FindName("WidthValue");
            gameWidthText = (TextBlock)root.FindName("GameWidthValue");
            islandWidth.Value = owner.NormalWidth;
            gameWidth.Value = owner.GameWidth;
            islandWidth.ValueChanged += delegate { owner.SetIslandWidth((int)Math.Round(islandWidth.Value),false); UpdatePreview(false); };
            gameWidth.ValueChanged += delegate {
                if (gaming.IsChecked != true) return;
                owner.SetIslandWidth((int)Math.Round(gameWidth.Value),true);
                UpdatePreview(false);
            };
            var collapse = (CheckBox)root.FindName("CollapseInPlayer");
            collapse.IsChecked = owner.CollapseInPlayer;
            AnimateSwitch(collapse);
            collapse.Click += delegate { owner.SetCollapse(collapse.IsChecked == true); };
            var lyricsTab = (RadioButton)root.FindName("LyricsTab");
            var showLyrics = (CheckBox)root.FindName("ShowLyrics");
            var lyricSize = (Slider)root.FindName("LyricSize");
            var lyricAlpha = (Slider)root.FindName("LyricTransparency");
            var lyricReading = (TextBlock)root.FindName("LyricTransparencyValue");
            lyricAlpha.Value=owner.LyricTransparency;
            var lyricLines = (Slider)root.FindName("LyricLines");
            lyricStatus = (TextBlock)root.FindName("LyricStatus");
            showLyrics.IsChecked = owner.LyricsEnabled;
            AnimateSwitch(showLyrics);
            lyricSize.Value = owner.LyricSize;
            lyricLines.Value = owner.LyricLines;
            sample = new LyricCard(owner.Motion) { Width = 318 };
            ((Viewbox)root.FindName("LyricPreview")).Child = sample;
            SetAccent(owner.PlayerTint);
            var glass=(CheckBox)root.FindName("LiquidGlass");
            glass.IsChecked=owner.Glass;
            AnimateSwitch(glass);
            Action surface=delegate {
                lyricReading.Text=owner.LyricTransparency+"%";
                sample.SetSurface(owner.LyricTransparency,false,owner.Glass);
            };
            surface();
            lyricAlpha.ValueChanged+=delegate {
                owner.SetLyricTransparency((int)Math.Round(lyricAlpha.Value));
                surface();
            };
            Material.Apply(root,owner.Glass);
            glass.Click+=delegate {
                owner.SetGlass(glass.IsChecked==true);
                Material.Apply(root,owner.Glass);
                surface();
                UpdatePreview(false);
            };
            var generalTab=(RadioButton)root.FindName("GeneralTab");
            var speedRow=(StackPanel)root.FindName("SpeedRow");
            var speed=(Slider)root.FindName("BarSpeed");
            var speedValue=(TextBlock)root.FindName("SpeedValue");
            var speedView=new EqualizerView(owner.Motion,speedTint) { Width=24, Height=17 };
            ((ContentControl)root.FindName("SpeedPreview")).Content=speedView;
            speed.Value=owner.Motion.Speed;
            speedValue.Text=owner.Motion.Speed+"%";
            speed.ValueChanged += delegate {
                owner.SetBarSpeed((int)Math.Round(speed.Value));
                speedValue.Text=owner.Motion.Speed+"%";
            };
            var bars = (CheckBox)root.FindName("AnimateBars");
            bars.IsChecked = owner.AnimateBars;
            AnimateSwitch(bars);
            Action updateBars=delegate {
                sample.SetBars(owner.AnimateBars);
                speedView.SetBars(owner.AnimateBars);
                speedRow.Visibility=owner.AnimateBars ? Visibility.Visible : Visibility.Collapsed;
                if (generalTab.IsChecked==true) reset.Visibility=speedRow.Visibility;
            };
            updateBars();
            bars.Click += delegate {
                owner.SetAnimateBars(bars.IsChecked == true);
                updateBars();
            };
            var demo = new [] { "On the last train", "Past the violet hills", "We watched", "The city lights", "Fall out of sight" };
            int demoIndex = 0;
            Action<bool> drawSample = delegate(bool animate) {
                sample.RenderLines(demo.Concat(demo).Skip(demoIndex).Take((int)Math.Round(lyricLines.Value)),
                    (int)Math.Round(lyricSize.Value),false,animate);
            };
            var demoClock = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
            demoClock.Tick += delegate {
                demoIndex = (demoIndex+1) % demo.Length;
                drawSample(true);
            };
            sample.IsVisibleChanged += delegate {
                if (sample.IsVisible && SystemParameters.ClientAreaAnimation) demoClock.Start();
                else demoClock.Stop();
            };
            Closed += delegate { demoClock.Stop(); sample.SetBars(false); speedView.SetBars(false); };
            Action<bool> updateLyrics = delegate(bool save) {
                int size = (int)Math.Round(lyricSize.Value), count = (int)Math.Round(lyricLines.Value);
                ((TextBlock)root.FindName("LyricSizeValue")).Text = size + " px";
                ((TextBlock)root.FindName("LyricLinesValue")).Text = count.ToString();
                drawSample(false);
                if (save) owner.ConfigureLyrics(showLyrics.IsChecked == true,size,count);
                SetLyricStatus(owner.LyricStatus);
            };
            updateLyrics(false);
            showLyrics.Click += delegate { updateLyrics(true); };
            lyricSize.ValueChanged += delegate { updateLyrics(true); };
            lyricLines.ValueChanged += delegate { updateLyrics(true); };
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
                if (changingEdge || gameTab.IsChecked != true || gaming.IsChecked != true) return;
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
            var body = (Grid)root.FindName("PageBody");
            var bodyX = new TranslateTransform();
            body.RenderTransform = bodyX;
            stopMotion+=delegate {
                bodyX.BeginAnimation(TranslateTransform.XProperty,null);
                body.BeginAnimation(OpacityProperty,null);
            };
            int currentPage = 0;
            RoutedEventHandler switchPage = delegate {
                bool game = gameTab.IsChecked == true;
                bool lyrics = lyricsTab.IsChecked == true;
                bool general=generalTab.IsChecked==true;
                int nextPage = lyrics ? 3 : game ? 2 : general ? 1 : 0;
                bool animate = IsLoaded && AnimateControls && nextPage != currentPage;
                bodyX.BeginAnimation(TranslateTransform.XProperty,
                    animate ? Slide(nextPage > currentPage ? 17 : -17,0,240) : null);
                body.BeginAnimation(OpacityProperty,animate ? Slide(.26,1,210) : null);
                currentPage = nextPage;
                ((StackPanel)root.FindName("AppearancePanel")).Visibility = lyrics || general ? Visibility.Collapsed : Visibility.Visible;
                ((StackPanel)root.FindName("LayoutPanel")).Visibility = game ? Visibility.Collapsed : Visibility.Visible;
                ((StackPanel)root.FindName("GeneralPanel")).Visibility = general ? Visibility.Visible : Visibility.Collapsed;
                ((StackPanel)root.FindName("GamePanel")).Visibility = game ? Visibility.Visible : Visibility.Collapsed;
                ((StackPanel)root.FindName("LyricsPanel")).Visibility = lyrics ? Visibility.Visible : Visibility.Collapsed;
                reset.Visibility=general && !owner.AnimateBars ? Visibility.Collapsed : Visibility.Visible;
                reset.Content=general ? "Reset speed" : "Reset sliders";
                updateControls();
                if (GamePreviewChanged != null) GamePreviewChanged(game);
            };
            gameTab.Checked += switchPage;
            lyricsTab.Checked += switchPage;
            generalTab.Checked += switchPage;
            ((RadioButton)root.FindName("LayoutTab")).Checked += switchPage;
            RoutedEventHandler toggleGaming = delegate {
                updateControls();
                if (GamingChanged != null) GamingChanged(gaming.IsChecked == true);
            };
            gaming.Checked += toggleGaming;
            gaming.Unchecked += toggleGaming;
            var toggle = (CheckBox)root.FindName("Weather");
            toggle.IsChecked = weather;
            AnimateSwitch(toggle);
            var cityRow=(StackPanel)root.FindName("CityRow");
            var cityButton=(Button)root.FindName("ChangeCity");
            var cityLabel=(TextBlock)root.FindName("CityLabel");
            var clock=(CheckBox)root.FindName("ShowTime");
            var format=(DockPanel)root.FindName("ClockRow");
            var hour12=(RadioButton)root.FindName("Hour12");
            var hour24=(RadioButton)root.FindName("Hour24");
            clock.IsChecked=owner.ShowTime;
            AnimateSwitch(clock);
            (owner.TwelveHour ? hour12 : hour24).IsChecked=true;
            Action updateCity=delegate {
                format.Visibility=owner.ShowTime ? Visibility.Visible : Visibility.Collapsed;
                cityRow.Visibility=toggle.IsChecked==true || owner.ShowTime ? Visibility.Visible : Visibility.Collapsed;
                bool chosen=!String.IsNullOrWhiteSpace(owner.WeatherCity);
                cityLabel.Text=chosen ? owner.WeatherCity : owner.ShowTime ? "PC time" : "No city selected";
                cityLabel.ToolTip=cityLabel.Text;
                cityButton.Content=chosen ? "Change city" : "Choose city";
            };
            updateCity();
            RoutedEventHandler changeClock=delegate {
                owner.SetClock(clock.IsChecked==true,hour12.IsChecked==true);
                updateCity();
            };
            clock.Click+=changeClock;
            hour12.Checked+=changeClock;
            hour24.Checked+=changeClock;
            toggle.Click += delegate {
                if (WeatherChanged != null) WeatherChanged(toggle.IsChecked == true);
                updateCity();
            };
            cityButton.Click += delegate {
                if (toggle.IsChecked!=true && !owner.ShowTime) return;
                owner.PickWeatherCity(this);
                updateCity();
            };
            ConfigureStartup((CheckBox)root.FindName("Startup"), (TextBlock)root.FindName("StartupError"),
                startup ?? new StartupShortcut());
            gap.Maximum = maximum;
            gap.Value = distance;
            BindPositions(owner,root,edge);
            transparency.Value = transparencyValue;
            transparency.ValueChanged += delegate { UpdatePreview(); };
            gap.ValueChanged += delegate { if (!changingEdge) UpdatePreview(); };
            islandSize.ValueChanged += delegate {
                gap.Maximum = owner.SizeLimit((int)Math.Round(islandSize.Value));
                gameGap.Maximum = gap.Maximum;
                UpdatePreview();
            };
            ((Button)root.FindName("CloseButton")).Click += delegate { Close(); };
            ((Button)root.FindName("Done")).Click += delegate { Close(); };
            reset.Click += delegate {
                if (generalTab.IsChecked==true)
                {
                    if (owner.AnimateBars) speed.Value=100;
                    return;
                }
                if (lyricsTab.IsChecked == true)
                {
                    lyricSize.Value = 20;
                    lyricLines.Value = 3;
                    lyricAlpha.Value = Overlay.DefaultLyricTransparency;
                    return;
                }
                if (gameTab.IsChecked == true)
                {
                    if (gaming.IsChecked != true) return;
                    gameSize.Value = Island.DefaultGameSize;
                    gameWidth.Value = 100;
                    gameTransparency.Value = Island.DefaultGameTransparency;
                    gameGap.Value = bottom ? 6 : 16;
                    return;
                }
                transparency.Value = 44;
                islandSize.Value = 100;
                islandWidth.Value = 100;
                gap.Value = bottom ? 6 : 16;
            };
            PreviewKeyDown += delegate(object sender, KeyEventArgs args) {
                if (args.Key == Key.Escape) { args.Handled = true; Close(); }
            };
            Loaded += delegate { owner.PlacePanel(this, false); Activate(); };
            DpiChanged += delegate { Dispatcher.BeginInvoke(new Action(delegate { if (IsLoaded) owner.PlacePanel(this, false); })); };
            updateControls();
            // Reserve enough room for every page, keeping the tabs stationary as the body resizes.
            var others=new [] {"GeneralPanel","GamePanel","LyricsPanel"}.Select(n=>(StackPanel)root.FindName(n)).ToArray();
            foreach (var panel in others) panel.Visibility=Visibility.Hidden;
            format.Visibility=speedRow.Visibility=cityRow.Visibility=Visibility.Visible;
            root.Measure(new Size(394,Double.PositiveInfinity));
            tallest=root.DesiredSize.Height;
            foreach (var panel in others) panel.Visibility=Visibility.Collapsed;
            updateCity();
            updateBars();
            switchPage(null,null);
            foreach (string group in new [] { "Page", "Format", "IslandPosition", "LyricPosition" })
                BindSelector(root,group);
        }

        internal void UpdateClockPreview(string clockText)
        {
            var text=(TextBlock)((Border)Content).FindName("MiniTime");
            text.Text=clockText;
            text.Width=mini.Width;
            text.FontSize=Math.Max(3,mini.Height*.43);
            text.Measure(new Size(mini.Width,Double.PositiveInfinity));
            Canvas.SetLeft(text,Canvas.GetLeft(mini));
            Canvas.SetTop(text,Canvas.GetTop(mini)+(mini.Height-text.DesiredSize.Height)*.5);
            text.Opacity=gameTab.IsChecked==true && gaming.IsChecked==true ? mini.Opacity : 1;
        }

        internal void SetAccent(Color color)
        {
            speedTint.Color=color;
            sample.SetAccent(color);
        }

        internal void SetLyricStatus(string status) { lyricStatus.Text = status; }

        Action stopMotion;
        bool AnimateControls
        {
            get { return ((Overlay)Owner).SettingsAnimations && SystemParameters.ClientAreaAnimation; }
        }

        // The highlight sits below the buttons, so the entire target stays clickable during a slide.
        void BindSelector(Border root,string name)
        {
            var options=(System.Windows.Controls.Primitives.UniformGrid)root.FindName(name+"Options");
            var marker=(Border)root.FindName(name+"Marker");
            var offset=new TranslateTransform();
            marker.RenderTransform=offset;
            var buttons=options.Children.Cast<RadioButton>().ToArray();
            Action<bool> place=delegate(bool transition) {
                int index=Array.FindIndex(buttons,b=>b.IsChecked==true);
                if (index<0 || options.ActualWidth<=0 || options.ActualHeight<=0) return;
                int cols=options.Columns;
                double w=options.ActualWidth/cols, h=options.ActualHeight/((buttons.Length+cols-1)/cols);
                Thickness margin=buttons[index].Margin;
                marker.Width=Math.Max(0,w-margin.Left-margin.Right);
                marker.Height=Math.Max(0,h-margin.Top-margin.Bottom);
                double x=w*(index%cols)+margin.Left, y=h*(index/cols)+margin.Top;
                // Start at the current animated position, even on a fast reversal or diagonal move.
                double oldX=offset.X, oldY=offset.Y;
                bool animate=transition && options.IsVisible && IsLoaded && AnimateControls;
                offset.X=x;
                offset.Y=y;
                offset.BeginAnimation(TranslateTransform.XProperty,animate ? Slide(oldX,x,245) : null);
                offset.BeginAnimation(TranslateTransform.YProperty,animate ? Slide(oldY,y,245) : null);
            };
            options.SizeChanged+=delegate { place(false); };
            options.IsVisibleChanged+=delegate { place(false); };
            foreach (var button in buttons) button.Checked+=delegate { place(true); };
            stopMotion+=delegate { place(false); };
            place(false);
        }

        static DoubleAnimation Slide(double from, double to, int milliseconds)
        {
            return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)) {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop
            };
        }

        void BindPositions(Overlay owner, Border root, TextBlock edge)
        {
            var top = (RadioButton)root.FindName("IslandTop");
            var lower = (RadioButton)root.FindName("IslandBottom");
            (bottom ? lower : top).IsChecked = true;
            var slots = Enumerable.Range(0,6).Select(i => (RadioButton)root.FindName("Slot"+i)).ToArray();
            var labels = slots.Select(s => (string)s.Content).ToArray();
            Action syncSlots = delegate {
                for (int i=0;i<slots.Length;i++)
                {
                    bool taken = i==owner.IslandSlot;
                    slots[i].IsEnabled = !taken;
                    slots[i].Content = taken ? "Island here" : labels[i];
                    slots[i].ToolTip = taken ? "Move the island in Layout to free this spot" : labels[i];
                    ToolTipService.SetShowOnDisabled(slots[i],true);
                }
                slots[owner.LyricSlot].IsChecked=true;
            };
            syncSlots();
            for (int i=0;i<slots.Length;i++)
            {
                int slot=i;
                slots[i].Checked += delegate {
                    if (slots[slot].IsEnabled) owner.SetLyricSlot(slot);
                    else syncSlots();
                };
            }
            RoutedEventHandler changeEdge = delegate {
                changingEdge = true;
                try
                {
                    bottom = lower.IsChecked == true;
                    owner.SetIslandEdge(bottom);
                    edge.Text = bottom ? "Distance from bottom" : "Distance from top";
                    ((TextBlock)root.FindName("GameEdge")).Text = edge.Text;
                    System.Windows.Automation.AutomationProperties.SetName(gap,edge.Text);
                    System.Windows.Automation.AutomationProperties.SetName(gameGap,"Game "+edge.Text.ToLowerInvariant());
                    gap.Maximum = gameGap.Maximum = owner.SizeLimit(owner.SizePercent);
                    gap.Value = owner.EdgeDistance;
                    gameGap.Value = owner.GameDistance;
                    syncSlots();
                    UpdatePreview(false);
                }
                finally { changingEdge=false; }
            };
            top.Checked += changeEdge;
            lower.Checked += changeEdge;
        }

        internal void FitPanel(double availableHeight)
        {
            var root = (Border)Content;
            root.Width = 394;
            double height = Math.Max(tallest,root.ActualHeight);
            if (height <= 0) return;
            double scale = Math.Min(1, Math.Max(.3, (availableHeight - 14) / height));
            PageHeight=Math.Ceiling(height*scale);
            root.LayoutTransform = new ScaleTransform(scale,scale);
            Width = Math.Ceiling(394*scale);
            UpdateLayout();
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

        void ConfigureStartup(CheckBox box, TextBlock message, StartupShortcut startup)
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

        void AnimateSwitch(CheckBox box)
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
            stopMotion+=delegate { draw(false); };
            RoutedEventHandler changed = delegate { draw(box.IsLoaded && AnimateControls); };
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
            widthText.Text = Math.Round(islandWidth.Value) + "%";
            gameWidthText.Text = Math.Round(gameWidth.Value) + "%";
            double width = islandWidth.Value;
            gamePercent.Text = Math.Round(gameTransparency.Value) + "%";
            gameSizeText.Text = Math.Round(gameSize.Value) + "%";
            gamePixels.Text = Math.Round(gameGap.Value) + " px";
            if (notifyGeneral && Adjusted != null) Adjusted(amount, distance, size);
            if (gameTab.IsChecked == true && gaming.IsChecked == true)
            {
                amount = (int)Math.Round(gameTransparency.Value);
                size = (int)Math.Round(gameSize.Value);
                width = gameWidth.Value;
                distance = (int)Math.Round(gameGap.Value);
            }
            mini.Width = 90 * size / 100.0 * width / 100.0;
            mini.Height = 24 * size / 100.0;
            mini.CornerRadius = new CornerRadius(mini.Height * .5);
            Canvas.SetLeft(mini, (348 - mini.Width) * .5);
            mini.Opacity = 1 - amount / 100.0;
            bool glass=((Overlay)Owner).Glass;
            mini.Background=glass ? Material.Lens : new SolidColorBrush(Color.FromRgb(4,4,6));
            mini.BorderBrush=glass ? (amount>=50 ? (Brush)Material.Subtle : Material.Rim) : amount>=50 ? new SolidColorBrush(Color.FromRgb(21,21,25)) :
                new SolidColorBrush(Color.FromArgb((byte)(53*Runtime.Limit((50-amount)/15.0)),255,255,255));
            double offset = 6 + (88 - mini.Height) * distance / Math.Max(1, gap.Maximum);
            Canvas.SetTop(mini, bottom ? 100 - mini.Height - offset : offset);
            UpdateClockPreview(((Overlay)Owner).ClockPreview);
        }
    }
}
