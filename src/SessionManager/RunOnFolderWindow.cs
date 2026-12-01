using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SessionManager;

/// <summary>Runs one command on every SSH session of a folder and lists the result of each host.</summary>
public sealed class RunOnFolderWindow : Window
{
    private sealed class Row : INotifyPropertyChanged
    {
        private string _status = "Waiting";
        public Node Node { get; init; } = null!;
        public string Name => Node.Name;
        public string Host => Node.Settings?.Host ?? "";
        public string Output { get; set; } = "";
        public string Status
        {
            get => _status;
            set { _status = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private readonly ObservableCollection<Row> _rows = new();
    private readonly Func<Node, string, CancellationToken, Task<(int Exit, string Output)>> _exec;
    private readonly TextBox _command = new()
    {
        AcceptsReturn = true, Height = 72, TextWrapping = TextWrapping.NoWrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12,
    };
    private readonly ListView _list = new() { MinHeight = 120 };
    private readonly TextBox _output = new()
    {
        IsReadOnly = true, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12, MinHeight = 120,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        TextWrapping = TextWrapping.NoWrap, Padding = new Thickness(6),
    };
    private readonly Button _run = new() { Content = "Run on all", MinWidth = 96, IsDefault = false };
    private readonly Button _copy = new() { Content = "Copy all output", Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
    private readonly TextBlock _summary = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    private CancellationTokenSource _cts = new();
    private bool _running;

    /// <param name="exec">Runs a command on a session (placeholders already expanded by the caller) and returns the exit code and output.</param>
    public RunOnFolderWindow(Window owner, string folder, IEnumerable<Node> sessions, IEnumerable<SavedCommand> saved,
        Func<Node, string, CancellationToken, Task<(int Exit, string Output)>> exec)
    {
        _exec = exec;
        Owner = owner;
        Title = $"Run a command on {folder}";
        Width = 760;
        Height = 640;
        MinWidth = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Theme.ApplyTo(this);
        foreach (var n in sessions) _rows.Add(new Row { Node = n });

        var hint = new TextBlock
        {
            Text = "Runs on every SSH session in this folder, a few at a time, with the saved login of each (no password prompts).\n" +
                   "There is no terminal, so use commands that don't ask questions, e.g. sudo -n. You can use {host}, {user} and {name}.",
            TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 0, 0, 8),
        };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");

        var savedBox = new ComboBox { MinWidth = 200, Margin = new Thickness(0, 0, 8, 0) };
        savedBox.Items.Add(new ComboBoxItem { Content = "Pick a saved command…" });
        foreach (var c in saved)
            savedBox.Items.Add(new ComboBoxItem { Content = c.Name.Length > 0 ? c.Name : c.Text, Tag = c, ToolTip = c.Text });
        savedBox.SelectedIndex = 0;
        savedBox.SelectionChanged += (_, _) =>
        {
            if ((savedBox.SelectedItem as ComboBoxItem)?.Tag is SavedCommand c) _command.Text = c.Text;
        };

        var grid = new GridView();
        grid.Columns.Add(new GridViewColumn { Header = "Session", Width = 200, DisplayMemberBinding = new System.Windows.Data.Binding(nameof(Row.Name)) });
        grid.Columns.Add(new GridViewColumn { Header = "Host", Width = 170, DisplayMemberBinding = new System.Windows.Data.Binding(nameof(Row.Host)) });
        grid.Columns.Add(new GridViewColumn { Header = "Result", Width = 300, DisplayMemberBinding = new System.Windows.Data.Binding(nameof(Row.Status)) });
        _list.View = grid;
        _list.ItemsSource = _rows;
        _list.SelectionChanged += (_, _) => ShowOutput();

        _run.Click += async (_, _) => await RunAsync();
        _copy.Click += (_, _) =>
        {
            var text = string.Join("\n\n", _rows.Select(r => $"=== {r.Name} ({r.Host}): {r.Status}\n{r.Output}".TrimEnd()));
            try { Clipboard.SetText(text); } catch { }
        };
        var close = new Button { Content = "Close", IsCancel = true, MinWidth = 80, Margin = new Thickness(8, 0, 0, 0) };
        close.Click += (_, _) => Close();

        var top = new StackPanel { Margin = new Thickness(12, 12, 12, 0) };
        top.Children.Add(hint);
        top.Children.Add(_command);
        var pick = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8) };
        pick.Children.Add(savedBox);
        pick.Children.Add(_run);
        pick.Children.Add(_summary);
        top.Children.Add(pick);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12) };
        buttons.Children.Add(_copy);
        buttons.Children.Add(close);

        var split = new Grid { Margin = new Thickness(12, 0, 12, 0) };
        split.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        split.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        split.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.3, GridUnitType.Star) });
        var splitter = new GridSplitter { Height = 6, HorizontalAlignment = HorizontalAlignment.Stretch, Background = Brushes.Transparent };
        Grid.SetRow(_list, 0);
        Grid.SetRow(splitter, 1);
        Grid.SetRow(_output, 2);
        split.Children.Add(_list);
        split.Children.Add(splitter);
        split.Children.Add(_output);

        var dock = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        dock.Children.Add(top);
        dock.Children.Add(buttons);
        dock.Children.Add(split);
        Content = dock;

        Loaded += (_, _) => _command.Focus();
        Closing += (_, e) =>
        {
            if (_running && MessageBox.Show(this, "Commands are still running. Stop and close?", Title, MessageBoxButton.YesNo,
                    MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            _cts.Cancel();
        };
    }

    private void ShowOutput() => _output.Text = (_list.SelectedItem as Row)?.Output ?? "";

    private async Task RunAsync()
    {
        if (_running) return;
        var command = _command.Text.Trim();
        if (command.Length == 0) { MessageBox.Show(this, "Type the command to run.", Title); return; }
        if (_rows.Count == 0) { MessageBox.Show(this, "There are no SSH sessions in this folder.", Title); return; }
        var first = command.Split('\n')[0].Trim();
        if (MessageBox.Show(this, $"Run this on {_rows.Count} session{(_rows.Count == 1 ? "" : "s")}?\n\n{first}{(command.Contains('\n') ? " …" : "")}",
                "Run on all", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        _running = true;
        _run.IsEnabled = _copy.IsEnabled = false;
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        foreach (var r in _rows) { r.Status = "Waiting"; r.Output = ""; }
        ShowOutput();
        int done = 0, failed = 0;
        void Update() => _summary.Text = $"{done} of {_rows.Count} done" + (failed > 0 ? $", {failed} failed" : "");
        Update();

        var gate = new SemaphoreSlim(6);
        await Task.WhenAll(_rows.Select(async row =>
        {
            var acquired = false;
            try
            {
                await gate.WaitAsync(ct);
                acquired = true;
                row.Status = "Running…";
                var (exit, output) = await _exec(row.Node, command, ct);
                row.Output = output;
                row.Status = exit == 0 ? "OK" : $"Failed (exit code {exit})";
                if (exit != 0) failed++;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { row.Status = "Stopped"; }
            catch (Exception ex)
            {
                row.Status = "Could not run: " + ex.Message;
                row.Output = ex.Message;
                failed++;
            }
            finally
            {
                if (acquired) gate.Release();
                done++;
                Update();
                if (_list.SelectedItem == row) ShowOutput();
            }
        }));

        _running = false;
        _run.IsEnabled = _copy.IsEnabled = true;
        if (_list.SelectedItem == null && _rows.Count > 0) _list.SelectedIndex = 0;
        ShowOutput();
    }
}
