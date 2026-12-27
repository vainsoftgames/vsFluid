using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
namespace VsFluid;
public static class Surfaces
{
    public static void Install()
    {
        var resources=(ResourceDictionary)XamlReader.Parse("""
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Style TargetType="Button">
            <Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="Background" Value="Transparent"/>
            <Setter Property="BorderBrush" Value="Transparent"/><Setter Property="BorderThickness" Value="1"/>
            <Setter Property="Tag"><Setter.Value><CornerRadius>9</CornerRadius></Setter.Value></Setter>
            <Setter Property="Cursor" Value="Hand"/><Setter Property="FontSize" Value="13"/>
            <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
              <Grid><Border CornerRadius="{TemplateBinding Tag}" Background="{TemplateBinding Background}"/>
                <Border x:Name="Hover" CornerRadius="{TemplateBinding Tag}" Background="{DynamicResource Ink}" Opacity="0"/>
                <Border x:Name="Focus" CornerRadius="{TemplateBinding Tag}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" Padding="{TemplateBinding Padding}">
                  <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center"/>
                </Border>
              </Grid>
              <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Hover" Property="Opacity" Value="0.07"/></Trigger>
                <Trigger Property="IsPressed" Value="True"><Setter TargetName="Hover" Property="Opacity" Value="0.13"/></Trigger>
                <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Focus" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
                <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.4"/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate></Setter.Value></Setter>
          </Style>
          <Style x:Key="TabPill" TargetType="Border">
            <Style.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter Property="Background" Value="{DynamicResource Nav}"/></Trigger>
            </Style.Triggers>
          </Style>
          <ControlTemplate x:Key="TabSelector" TargetType="Button">
            <Border x:Name="Focus" CornerRadius="8" BorderThickness="1" Padding="{TemplateBinding Padding}" Background="Transparent">
              <ContentPresenter HorizontalAlignment="Left" VerticalAlignment="Center"/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Focus" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
          <Style TargetType="TextBox">
            <Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="Background" Value="{DynamicResource Field}"/>
            <Setter Property="CaretBrush" Value="{DynamicResource Ink}"/><Setter Property="SelectionBrush" Value="{DynamicResource Accent}"/>
            <Setter Property="BorderBrush" Value="{DynamicResource Line}"/><Setter Property="BorderThickness" Value="1"/>
            <Setter Property="Padding" Value="12,9"/><Setter Property="FontSize" Value="13"/><Setter Property="VerticalContentAlignment" Value="Center"/>
            <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="TextBox"><Border x:Name="Frame" CornerRadius="9" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}"><ScrollViewer x:Name="PART_ContentHost"/></Border>
            <ControlTemplate.Triggers><Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Frame" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger></ControlTemplate.Triggers>
            </ControlTemplate></Setter.Value></Setter>
          </Style>
          <Style TargetType="CheckBox"><Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="FontSize" Value="13"/><Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="CheckBox"><StackPanel Orientation="Horizontal"><Border x:Name="Track" Width="30" Height="18" CornerRadius="9" Background="{DynamicResource Line}" VerticalAlignment="Center"><Ellipse x:Name="Knob" Width="12" Height="12" Fill="White" HorizontalAlignment="Left" Margin="3"/></Border><ContentPresenter Margin="10,4,0,4" VerticalAlignment="Center"/></StackPanel><ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="Track" Property="Background" Value="{DynamicResource Accent}"/><Setter TargetName="Knob" Property="HorizontalAlignment" Value="Right"/></Trigger><Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Track" Property="BorderThickness" Value="1"/><Setter TargetName="Track" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
          </Style>
          <Style TargetType="RadioButton"><Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="FontSize" Value="13"/><Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="RadioButton"><StackPanel Orientation="Horizontal"><Border x:Name="Ring" Width="15" Height="15" CornerRadius="8" BorderThickness="1.5" BorderBrush="{DynamicResource Muted}" VerticalAlignment="Center"><Ellipse x:Name="Dot" Width="7" Height="7" Fill="{DynamicResource Accent}" Visibility="Hidden"/></Border><ContentPresenter Margin="9,5,0,5" VerticalAlignment="Center"/></StackPanel><ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="Dot" Property="Visibility" Value="Visible"/><Setter TargetName="Ring" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger><Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Ring" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
          </Style>
          <Style TargetType="ScrollBar">
            <Setter Property="Background" Value="Transparent"/>
            <Setter Property="Template"><Setter.Value>
              <ControlTemplate TargetType="ScrollBar">
                <Grid Background="Transparent">
                  <Track x:Name="PART_Track" Orientation="{TemplateBinding Orientation}" IsDirectionReversed="True">
                    <Track.DecreaseRepeatButton>
                      <RepeatButton x:Name="Back" Command="ScrollBar.PageUpCommand" Opacity="0" Focusable="False"/>
                    </Track.DecreaseRepeatButton>
                    <Track.Thumb>
                      <Thumb x:Name="Handle">
                        <Thumb.Template><ControlTemplate TargetType="Thumb">
                          <Grid Background="Transparent">
                            <Border x:Name="Pill" Background="{DynamicResource Muted}" CornerRadius="5" Margin="3" Opacity="0.65"/>
                          </Grid>
                          <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Pill" Property="Margin" Value="1"/></Trigger>
                            <Trigger Property="IsDragging" Value="True">
                              <Setter TargetName="Pill" Property="Margin" Value="1"/>
                              <Setter TargetName="Pill" Property="Opacity" Value="1"/>
                              <Setter TargetName="Pill" Property="Background" Value="{DynamicResource Accent}"/>
                            </Trigger>
                          </ControlTemplate.Triggers>
                        </ControlTemplate></Thumb.Template>
                      </Thumb>
                    </Track.Thumb>
                    <Track.IncreaseRepeatButton>
                      <RepeatButton x:Name="Forward" Command="ScrollBar.PageDownCommand" Opacity="0" Focusable="False"/>
                    </Track.IncreaseRepeatButton>
                  </Track>
                </Grid>
                <ControlTemplate.Triggers>
                  <Trigger Property="Orientation" Value="Horizontal">
                    <Setter TargetName="PART_Track" Property="IsDirectionReversed" Value="False"/>
                    <Setter TargetName="Back" Property="Command" Value="ScrollBar.PageLeftCommand"/>
                    <Setter TargetName="Forward" Property="Command" Value="ScrollBar.PageRightCommand"/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </Setter.Value></Setter>
            <Style.Triggers>
              <Trigger Property="Orientation" Value="Vertical"><Setter Property="Width" Value="11"/></Trigger>
              <Trigger Property="Orientation" Value="Horizontal"><Setter Property="Height" Value="11"/></Trigger>
              <Trigger Property="IsEnabled" Value="False"><Setter Property="Visibility" Value="Collapsed"/></Trigger>
            </Style.Triggers>
          </Style>
          <Style TargetType="ListBox"><Setter Property="ScrollViewer.VerticalScrollBarVisibility" Value="Auto"/><Setter Property="Background" Value="{DynamicResource Field}"/><Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="BorderThickness" Value="0"/><Setter Property="Padding" Value="6"/><Setter Property="ScrollViewer.HorizontalScrollBarVisibility" Value="Disabled"/></Style>
          <Style TargetType="ListBoxItem"><Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="Padding" Value="12,11"/><Setter Property="Margin" Value="0,2"/><Setter Property="HorizontalContentAlignment" Value="Stretch"/>
            <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ListBoxItem"><Border x:Name="Row" CornerRadius="8" Background="Transparent" Padding="{TemplateBinding Padding}"><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Row" Property="Background" Value="{DynamicResource Surface}"/></Trigger><Trigger Property="IsSelected" Value="True"><Setter TargetName="Row" Property="Background" Value="{DynamicResource Selected}"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
          </Style>
          <Style TargetType="ContextMenu"><Setter Property="Background" Value="{DynamicResource Surface}"/><Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="BorderBrush" Value="{DynamicResource Line}"/><Setter Property="Padding" Value="6"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ContextMenu"><Border CornerRadius="12" BorderThickness="1" BorderBrush="{TemplateBinding BorderBrush}" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}"><ItemsPresenter KeyboardNavigation.DirectionalNavigation="Cycle"/></Border></ControlTemplate></Setter.Value></Setter></Style>
          <Style TargetType="MenuItem"><Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="Padding" Value="12,9"/>
            <Setter Property="HorizontalAlignment" Value="Stretch"/>
            <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="MenuItem">
              <Border x:Name="Row" CornerRadius="7" Padding="{TemplateBinding Padding}" Background="Transparent">
                <Grid>
                  <Grid.ColumnDefinitions><ColumnDefinition Width="*"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
                  <TextBlock Text="{Binding Header, RelativeSource={RelativeSource TemplatedParent}}" Foreground="{DynamicResource Ink}" FontSize="14" FontWeight="Medium"/>
                  <TextBlock Grid.Column="1" Text="{TemplateBinding InputGestureText}" Foreground="{DynamicResource MenuShortcut}" FontSize="13" VerticalAlignment="Center" Margin="28,0,0,0"/>
                </Grid>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Row" Property="Background" Value="{DynamicResource MenuHighlight}"/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate></Setter.Value></Setter>
          </Style>
          <Style TargetType="ToolTip"><Setter Property="Background" Value="{DynamicResource Surface}"/><Setter Property="Foreground" Value="{DynamicResource Ink}"/><Setter Property="BorderBrush" Value="{DynamicResource Line}"/><Setter Property="Padding" Value="10,6"/></Style>
        </ResourceDictionary>
        """);
        SmartScrollbars.Install((Style)resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]);
        foreach(var key in resources.Keys) Application.Current.Resources[key]=resources[key];
    }
    public static TextBlock Muted(string text,double size=13)
    {var block=Ui.Text(text,size);block.SetResourceReference(TextBlock.ForegroundProperty,"Muted");return block;}
    public static Border Card(UIElement child,Thickness? padding=null)
    {var card=new Border{CornerRadius=new CornerRadius(14),Padding=padding??new Thickness(16),BorderThickness=new Thickness(1),Child=child};card.SetResourceReference(Border.BackgroundProperty,"Surface");card.SetResourceReference(Border.BorderBrushProperty,"Line");return card;}
    public static Button Primary(string text,Action action)
    {var button=Ui.Button(text,action);button.Background=Ui.Brush("#1876EA");button.Foreground=Brushes.White;button.Padding=new Thickness(16,9,16,9);button.FontWeight=FontWeights.SemiBold;button.MinHeight=36;return button;}
    public static Window Dialog(Window owner,string title,string subtitle,double width,out StackPanel panel)
    {
        var window=new Window{Title=title,Owner=owner,Icon=App.WindowIcon(),Width=width,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=new FontFamily("Segoe UI"),FontSize=13,ShowInTaskbar=false};
        window.SetResourceReference(Window.BackgroundProperty,"Nav");window.SetResourceReference(Window.ForegroundProperty,"Ink");panel=new StackPanel{Margin=new Thickness(24)};window.MaxHeight=SystemParameters.WorkArea.Height-60;window.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        panel.Children.Add(Ui.Text(title,24,true));var sub=Muted(subtitle);sub.Margin=new Thickness(0,8,0,22);panel.Children.Add(sub);return window;
    }
    public static StackPanel Actions(StackPanel panel)
    {var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0)};panel.Children.Add(row);return row;}
    public static bool Confirm(Window owner,string title,string details,string allow="Allow",string deny="Cancel")
    {
        bool accepted=false;var dialog=Dialog(owner,title,details,450,out var panel);var actions=Actions(panel);actions.Children.Add(Cancel(dialog,deny));actions.Children.Add(Primary(allow,()=>{accepted=true;dialog.Close();}));dialog.ShowDialog();return accepted;
    }
    public static Button Cancel(Window window,string label="Cancel")
    {var button=Ui.Button(label,()=>window.Close());button.IsCancel=true;button.Padding=new Thickness(14,9,14,9);return button;}
}





