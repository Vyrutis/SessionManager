using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace SessionManager;

/// <summary>One open connection shown in the tab strip.</summary>
public sealed class OpenTab : INotifyPropertyChanged
{
    private static readonly Brush ConnectingBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xE3, 0xA0, 0x08)));
    private static readonly Brush ConnectedBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x2D, 0xB0, 0x4B)));
    private static readonly Brush DisconnectedBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C)));

    public Node Session { get; }
    public ConnectRequest Request { get; }
    public ISessionView View { get; }

    public OpenTab(Node session, ConnectRequest request, ISessionView view)
    {
        Session = session;
        Request = request;
        View = view;
        view.StatusChanged += status =>
        {
            if (status == TabStatus.Connected) { WasConnected = true; Attempts = 0; }
            OnChanged(nameof(StatusBrush));
            OnChanged(nameof(ToolTip));
        };
        session.PropertyChanged += OnSessionChanged;
    }

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Node.Name)) OnChanged(nameof(Title));
        else if (e.PropertyName == nameof(Node.ColorHex)) OnChanged(nameof(ColorHex));
    }

    /// <summary>Called when the tab closes, so the session node doesn't keep the closed tab alive.</summary>
    public void Detach() => Session.PropertyChanged -= OnSessionChanged;

    /// <summary>Reconnect by itself when the connection drops and the host answers again.</summary>
    public bool AutoReconnect { get; set; }
    /// <summary>The tab has been connected at least once (a first login that never worked is not retried).</summary>
    public bool WasConnected { get; private set; }
    public int Attempts { get; set; }
    public bool Retrying { get; set; }

    private bool _isBroadcasting;

    /// <summary>Whether this tab takes part when multi-exec is turned on.</summary>
    public bool IncludeInBroadcast { get; set; } = true;

    /// <summary>True while multi-exec is on and this tab is included.</summary>
    public bool IsBroadcasting
    {
        get => _isBroadcasting;
        set
        {
            if (_isBroadcasting == value) return;
            _isBroadcasting = value;
            if (View is SshTerminalView t) t.Broadcast = value;
            OnChanged();
        }
    }

    public string Title => Request.IsOverride ? $"{Session.Name} ({Request.Settings.Username})" : Session.Name;
    public string Glyph => Session.Glyph;
    /// <summary>The session's label color (#RRGGBB), or empty.</summary>
    public string ColorHex => Session.ColorHex;

    /// <summary>Only Remote Desktop and web tabs have sound to mute.</summary>
    public bool CanMute => View.CanMute;
    public bool IsMuted => View.Muted;
    public string MuteGlyph => IsMuted ? "" : "";
    // Remote Desktop can only change its sound routing when it connects.
    public string MuteToolTip => (IsMuted ? "Sound is off. Click to turn it on" : "Mute this tab") + (View is RdpView ? " (reconnects)" : "");

    public void ToggleMute()
    {
        if (!View.CanMute) return;
        View.SetMuted(!View.Muted);
        OnChanged(nameof(IsMuted));
        OnChanged(nameof(MuteGlyph));
        OnChanged(nameof(MuteToolTip));
    }

    public Brush StatusBrush => View.Status switch
    {
        TabStatus.Connected => ConnectedBrush,
        TabStatus.Connecting => ConnectingBrush,
        _ => DisconnectedBrush,
    };

    public string ToolTip
    {
        get
        {
            var s = Request.Settings;
            if (Session.Protocol == Protocol.Web) return $"{s.WebUrl()} — {View.Status}";
            var user = string.IsNullOrEmpty(s.Username) ? "" : s.Username + "@";
            return $"{user}{s.Host}:{s.Port} — {View.Status}";
        }
    }

    private static Brush Freeze(Brush b) { b.Freeze(); return b; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
