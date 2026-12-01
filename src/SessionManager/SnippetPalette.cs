using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SessionManager;

/// <summary>A small search window over the saved commands: type to filter, Enter to send.</summary>
public static class SnippetPalette
{
    /// <summary>Returns the chosen command, or null. "Manage" opens the editor and refreshes the list.</summary>
    public static SavedCommand? Pick(Window owner, List<SavedCommand> commands, Action manage)
    {
        SavedCommand? chosen = null;
        var win = new Window
        {
            Title = "Snippets", Width = 520, Height = 420, Owner = owner, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false, ResizeMode = ResizeMode.CanResize,
        };
        Theme.ApplyTo(win);

        var search = new TextBox { Margin = new Thickness(12, 12, 12, 8), ToolTip = "Type to filter, Enter to send, Esc to close" };
        var list = new ListBox { Margin = new Thickness(12, 0, 12, 0) };
        var preview = new TextBlock
        {
            Margin = new Thickness(12, 8, 12, 0), TextWrapping = TextWrapping.Wrap, MaxHeight = 70, FontSize = 12,
            FontFamily = new FontFamily("Cascadia Mono, Consolas"),
        };
        preview.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");

        void Fill()
        {
            var q = search.Text.Trim();
            list.Items.Clear();
            foreach (var c in commands.Where(c => q.Length == 0
                         || c.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase) || c.Text.Contains(q, StringComparison.CurrentCultureIgnoreCase)))
            {
                var title = new TextBlock { Text = c.Name.Length > 0 ? c.Name : c.Text.Split('\n')[0], FontWeight = FontWeights.SemiBold };
                var sub = new TextBlock { Text = c.Text.Replace("\n", " ⏎ "), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
                sub.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
                var row = new StackPanel();
                row.Children.Add(title);
                if (c.Name.Length > 0) row.Children.Add(sub);
                list.Items.Add(new ListBoxItem { Content = row, Tag = c, Padding = new Thickness(6, 4, 6, 4) });
            }
            if (list.Items.Count > 0) list.SelectedIndex = 0;
        }
        void Accept()
        {
            if ((list.SelectedItem as ListBoxItem)?.Tag is not SavedCommand c) return;
            chosen = c;
            win.DialogResult = true;
        }

        search.TextChanged += (_, _) => Fill();
        list.SelectionChanged += (_, _) =>
            preview.Text = (list.SelectedItem as ListBoxItem)?.Tag is SavedCommand c ? c.Text + (c.Run ? "" : "   (typed only)") : "";
        list.MouseDoubleClick += (_, _) => Accept();
        search.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { Accept(); e.Handled = true; }
            else if (e.Key == Key.Down && list.Items.Count > 0) { list.SelectedIndex = Math.Min(list.SelectedIndex + 1, list.Items.Count - 1); e.Handled = true; }
            else if (e.Key == Key.Up && list.Items.Count > 0) { list.SelectedIndex = Math.Max(list.SelectedIndex - 1, 0); e.Handled = true; }
        };
        win.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { win.DialogResult = false; e.Handled = true; } };

        var send = new Button { Content = "Send", IsDefault = false, MinWidth = 80 };
        send.Click += (_, _) => Accept();
        var edit = new Button { Content = "Manage…", MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        edit.Click += (_, _) => { manage(); Fill(); };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12) };
        buttons.Children.Add(edit);
        buttons.Children.Add(send);

        var dock = new DockPanel();
        DockPanel.SetDock(search, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        DockPanel.SetDock(preview, Dock.Bottom);
        dock.Children.Add(search);
        dock.Children.Add(buttons);
        dock.Children.Add(preview);
        dock.Children.Add(list);
        win.Content = dock;

        Fill();
        win.Loaded += (_, _) => search.Focus();
        return win.ShowDialog() == true ? chosen : null;
    }
}
