using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace VsFluid;

internal sealed class AddressCompletion
{
    readonly MainWindow owner;
    readonly StackPanel rows = new();
    readonly Popup popup = new() { Placement = PlacementMode.Bottom, AllowsTransparency = true, VerticalOffset = 5 };
    TextBox? editor;
    Suggestion[] matches = [];
    string typed = "";
    int selected = -1;
    int revision;
    bool changing;
    bool inline;
    string? accepted;
    readonly List<(Button Button, TextBlock Title, TextBlock Url)> slots = new();

    internal AddressCompletion(MainWindow window)
    {
        owner = window;
        var card = Surfaces.Card(rows,new Thickness(5));
        card.SetResourceReference(Border.BackgroundProperty,"Surface");
        card.SetResourceReference(TextElement.ForegroundProperty,"Ink");
        popup.Child = card;
        window.Deactivated += (_,_) => Close();
        window.LocationChanged += (_,_) => Close();
        window.SizeChanged += (_,_) => Close();
        window.Closed += (_,_) => Close();
    }

    internal void Attach(TextBox box, FrameworkElement anchor)
    {
        box.TextChanged += (_,e) =>
        {
            if (changing || !box.IsKeyboardFocusWithin || owner.Selected?.Agent != null) return;
            accepted = null;
            selected = -1;
            inline = false;
            bool append = e.Changes.Any(c => c.AddedLength > 0);
            int id = ++revision;
            box.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(() =>
            {
                if (id != revision || !box.IsKeyboardFocusWithin || owner.Selected?.Agent != null) return;
                Show(box,anchor,append && box.CaretIndex == box.Text.Length && box.SelectionLength == 0);
            }));
        };
        box.LostKeyboardFocus += (_,_) => { accepted = null; if (editor == box) Close(); };
        box.PreviewKeyDown += (_,e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Submit(box);
            }
            else if (editor == box && popup.IsOpen && e.Key is Key.Down or Key.Up)
            {
                e.Handled = true;
                Restore();
                selected = e.Key == Key.Down ? (selected + 1) % matches.Length :
                    selected <= 0 ? matches.Length - 1 : selected - 1;
                Highlight();
            }
            else if (editor == box && popup.IsOpen && e.Key is Key.Left or Key.Right or Key.Home or Key.End)
            {
                if (e.Key == Key.Right && inline)
                {
                    accepted = matches[0].Visit.Url;
                    box.Select(box.Text.Length,0);
                    e.Handled = true;
                }
                inline = false;
                Close();
            }
        };
    }

    void Show(TextBox box, FrameworkElement anchor, bool append)
    {
        inline = false;
        selected = -1;
        typed = box.Text;
        matches = App.History.Find(typed);
        if (matches.Length == 0) { Close(); return; }
        editor = box;
        popup.PlacementTarget = anchor;
        popup.Width = anchor.ActualWidth;
        while (slots.Count < matches.Length)
        {
            int index = slots.Count;
            var button = Ui.Button("", () => { if (index < matches.Length) Open(matches[index].Visit.Url); });
            button.Focusable = false;
            button.Margin = new Thickness(0);
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            button.Height = 45;
            var row = new DockPanel();
            var icon = Ui.Text("\uE81C",15);
            icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
            icon.Margin = new Thickness(2,0,14,0);
            row.Children.Add(icon);
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            void Line(TextBlock line)
            {
                line.TextWrapping = TextWrapping.NoWrap;
                line.TextTrimming = TextTrimming.CharacterEllipsis;
                text.Children.Add(line);
            }
            var title = Ui.Text("",13,true);
            var url = Surfaces.Muted("",12);
            Line(title);
            Line(url);
            slots.Add((button,title,url));
            row.Children.Add(text);
            button.Content = row;
            rows.Children.Add(button);
        }
        for (int i=0; i<slots.Count; i++)
        {
            var slot = slots[i];
            slot.Button.Visibility = i < matches.Length ? Visibility.Visible : Visibility.Collapsed;
            if (i >= matches.Length) continue;
            var visit = matches[i].Visit;
            slot.Title.Text = visit.Title.Length == 0 ? new Uri(visit.Url).Authority : visit.Title;
            slot.Url.Text = visit.Url;
            slot.Button.ToolTip = visit.Url;
            System.Windows.Automation.AutomationProperties.SetName(slot.Button,slot.Title.Text + ", " + visit.Url);
        }
        if (append && matches[0].Completion is { } value && value.Length > typed.Length &&
            value.StartsWith(typed,StringComparison.OrdinalIgnoreCase))
        {
            changing = true;
            box.Text = typed + value[typed.Length..];
            box.Select(typed.Length,value.Length-typed.Length);
            changing = false;
            inline = true;
        }
        Highlight();
        popup.IsOpen = true;
    }

    void Highlight()
    {
        for (int i=0; i<rows.Children.Count; i++)
        {
            var button = (Button)rows.Children[i];
            if (i == selected || (inline && i == 0)) button.SetResourceReference(Control.BackgroundProperty,"Selected");
            else button.Background = Brushes.Transparent;
        }
    }

    void Restore()
    {
        if (inline && editor != null && editor.Text.Length > typed.Length &&
            editor.SelectionStart == typed.Length && editor.SelectionLength == editor.Text.Length-typed.Length)
        {
            changing = true;
            editor.Text = typed;
            editor.CaretIndex = typed.Length;
            changing = false;
        }
        inline = false;
    }

    internal bool Close()
    {
        revision++;
        bool open = popup.IsOpen;
        popup.IsOpen = false;
        popup.PlacementTarget = null;
        Restore();
        editor = null;
        matches = [];
        selected = -1;
        return open;
    }

    internal void Submit(TextBox box)
    {
        if (editor == box && popup.IsOpen && (selected >= 0 || inline)) Open(matches[Math.Max(selected,0)].Visit.Url);
        else Open(accepted ?? box.Text);
    }

    void Open(string url)
    {
        Close();
        accepted = null;
        Keyboard.ClearFocus();
        owner.NavigateInput(url);
    }
}


