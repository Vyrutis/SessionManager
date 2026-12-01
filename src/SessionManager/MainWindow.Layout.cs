using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace SessionManager;

/// <summary>Tab layouts (several sessions shown at once), automatic reconnect, the mute memory and logging off Remote Desktop when a tab closes.</summary>
public partial class MainWindow
{
    // ───────────── Layouts ─────────────

    private enum TabLayout { Single, Columns, Rows, Grid }

    private TabLayout _layout = TabLayout.Single;
    /// <summary>The tabs shown now, in pane order. The selected tab is always one of them.</summary>
    private readonly List<OpenTab> _group = new();
    private OpenTab? _shownTab;
    private readonly Border _paneMark = new()
    {
        BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(3), IsHitTestVisible = false,
        Visibility = Visibility.Collapsed,
    };

    private static int PanesFor(TabLayout l) => l switch { TabLayout.Columns or TabLayout.Rows => 2, TabLayout.Grid => 4, _ => 1 };

    private void InitLayoutAndRetry()
    {
        _paneMark.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        Panel.SetZIndex(_paneMark, 100);
        TabHost.Children.Add(_paneMark);

        _retryTimer.Tick += (_, _) => RetryDroppedTabs();
        _retryTimer.Start();
    }

    private void SetLayout(TabLayout layout)
    {
        _layout = layout;
        ApplyLayout();
        SelectedTab?.View.FocusView();
    }

    /// <summary>Shows the selected tab and, in a multi-pane layout, the next ones; hides the others.</summary>
    private void ApplyLayout()
    {
        var selected = SelectedTab;
        int max = Math.Max(1, Math.Min(PanesFor(_layout), _tabs.Count));
        _group.RemoveAll(t => !_tabs.Contains(t));

        if (selected != null)
        {
            if (!_group.Contains(selected))
            {
                if (_group.Count < max) _group.Add(selected);
                else
                {
                    // Take over the pane of the tab that was shown before.
                    int slot = _shownTab != null ? _group.IndexOf(_shownTab) : -1;
                    _group[slot < 0 ? 0 : slot] = selected;
                }
            }
            while (_group.Count > max) _group.Remove(_group.Last(t => t != selected));
            foreach (var t in _tabs)
            {
                if (_group.Count >= max) break;
                if (!_group.Contains(t)) _group.Add(t);
            }
        }
        else _group.Clear();
        _shownTab = selected;

        int n = _group.Count;
        int rows = 1, cols = 1;
        switch (_layout)
        {
            case TabLayout.Columns: cols = Math.Max(1, n); break;
            case TabLayout.Rows: rows = Math.Max(1, n); break;
            case TabLayout.Grid: (rows, cols) = n <= 1 ? (1, 1) : n == 2 ? (1, 2) : (2, 2); break;
        }
        TabHost.RowDefinitions.Clear();
        TabHost.ColumnDefinitions.Clear();
        for (int i = 0; i < rows; i++) TabHost.RowDefinitions.Add(new RowDefinition());
        for (int i = 0; i < cols; i++) TabHost.ColumnDefinitions.Add(new ColumnDefinition());

        foreach (var t in _tabs)
        {
            int i = _group.IndexOf(t);
            var element = t.View.Element;
            if (i < 0)
            {
                element.Visibility = Visibility.Collapsed;
                continue;
            }
            Grid.SetRow(element, i / cols);
            Grid.SetColumn(element, i % cols);
            element.Margin = n > 1 ? new Thickness(1) : new Thickness(0);
            element.Visibility = Visibility.Visible;
        }

        int shown = selected == null ? -1 : _group.IndexOf(selected);
        _paneMark.Visibility = n > 1 && shown >= 0 ? Visibility.Visible : Visibility.Collapsed;
        if (shown >= 0)
        {
            Grid.SetRow(_paneMark, shown / cols);
            Grid.SetColumn(_paneMark, shown % cols);
        }
    }

    /// <summary>Clicking or typing in a pane makes its tab the selected one.</summary>
    private void HookPane(OpenTab tab)
    {
        void Pick()
        {
            if (_group.Count > 1 && _group.Contains(tab) && SelectedTab != tab) TabStrip.SelectedItem = tab;
        }
        tab.View.Element.PreviewMouseDown += (_, _) => Pick();
        tab.View.Element.IsKeyboardFocusWithinChanged += (_, e) => { if (e.NewValue is true) Pick(); };
    }

    private MenuItem LayoutMenu()
    {
        var menu = Item("Layout", "", () => { });
        void Add(string text, TabLayout layout)
        {
            var item = Item(text, "", () => SetLayout(layout));
            item.IsChecked = _layout == layout;
            menu.Items.Add(item);
        }
        Add("One tab at a time", TabLayout.Single);
        Add("Side by side (2)", TabLayout.Columns);
        Add("Stacked (2)", TabLayout.Rows);
        Add("Grid (4)", TabLayout.Grid);
        menu.ToolTip = "Show several tabs at once: the selected tab and the next ones in the strip. Click a pane to select it.";
        return menu;
    }

    // ───────────── Reconnect automatically ─────────────

    private readonly DispatcherTimer _retryTimer = new() { Interval = TimeSpan.FromSeconds(10) };

    private const int MaxAutoReconnects = 30;

    /// <summary>Every 10 seconds: a dropped tab that has automatic reconnect on tries again once its host answers.</summary>
    private void RetryDroppedTabs()
    {
        if (WindowState == WindowState.Minimized) return;
        foreach (var tab in _tabs.Where(t => t.AutoReconnect && !t.Retrying && t.WasConnected
                     && t.View.Status == TabStatus.Disconnected && t.Attempts < MaxAutoReconnects).ToList())
            _ = RetryTab(tab);
    }

    private async Task RetryTab(OpenTab tab)
    {
        tab.Retrying = true;
        try
        {
            tab.Attempts++;
            var s = tab.Request.Settings;
            // With a jump host the target can't be reached directly, so just try.
            if (tab.Request.Jump == null && s.JumpHostId == null)
            {
                var (online, _, _) = await Probe(s.Host, s.Port, CancellationToken.None);
                if (!online) return;
            }
            if (_tabs.Contains(tab) && tab.AutoReconnect && tab.View.Status == TabStatus.Disconnected) tab.View.Reconnect();
        }
        catch { /* try again in 10 seconds */ }
        finally { tab.Retrying = false; }
    }

    private MenuItem AutoReconnectItem(OpenTab tab)
    {
        var item = Item("Reconnect automatically", "", () =>
        {
            tab.AutoReconnect = !tab.AutoReconnect;
            tab.Attempts = 0;
        });
        item.IsChecked = tab.AutoReconnect;
        item.ToolTip = "When the connection drops, reconnect as soon as the host answers again (checked every 10 seconds, up to 30 tries).\n" +
                       "Typing exit also counts as a drop.";
        return item;
    }

    // ───────────── Mute (remembered per session) ─────────────

    private void ToggleMute(OpenTab tab)
    {
        tab.ToggleMute();
        // A saved session opens muted next time; quick-connect tabs are not saved.
        if (tab.Session.Parent != null && tab.Session.Settings != null && tab.Session.Settings.Muted != tab.IsMuted)
        {
            tab.Session.Settings.Muted = tab.IsMuted;
            Save();
        }
    }

    // ───────────── Closing a Remote Desktop tab ─────────────

    /// <summary>Remote Desktop has no logoff call, so the machine is asked (like "logoff" from a command line); needs the password.</summary>
    private static bool CanLogOffRdp(OpenTab tab) =>
        tab.View is RdpView && tab.View.Status == TabStatus.Connected && !string.IsNullOrEmpty(tab.Request.Password)
        && !string.IsNullOrWhiteSpace(tab.Request.Settings.Username) && tab.Request.Settings.JumpHostId == null;

    private async void LogOffRdpThenClose(OpenTab tab)
    {
        var s = tab.Request.Settings;
        var password = tab.Request.Password!;
        tab.AutoReconnect = false; // the drop caused by the log off must not reconnect
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            // Only the active session is the one this tab shows; disconnected ones are left alone.
            await Task.Run(() =>
            {
                var ids = RemoteSessions.Find(s.Host, s.Username, s.Domain ?? "", password)
                    .Where(r => r.State == "Active").Select(r => r.Id).ToList();
                if (ids.Count > 0) RemoteSessions.LogOff(s.Host, s.Username, s.Domain ?? "", password, ids);
            });
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            Error($"Could not log off {RemoteSessions.BareUser(s.Username)} on {s.Host}. The tab stays open", ex);
            return;
        }
        finally { Mouse.OverrideCursor = null; }
        CloseTab(tab);
    }
}
