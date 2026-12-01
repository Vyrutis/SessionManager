using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SessionManager;

/// <summary>One Remote Desktop login on a Windows machine.</summary>
public sealed record RemoteSession(int Id, string User, string State);

/// <summary>Lists and ends Remote Desktop logins on another Windows PC or server (the same thing as "query user" and "logoff").</summary>
public static class RemoteSessions
{
    /// <summary>Finds the logins of <paramref name="user"/> on <paramref name="host"/>.</summary>
    public static List<RemoteSession> Find(string host, string user, string domain, string password)
    {
        var name = BareUser(user);
        return WithConnection(host, user, domain, password, server =>
        {
            var found = new List<RemoteSession>();
            if (!WTSEnumerateSessionsW(server, 0, 1, out var buffer, out var count))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                var size = Marshal.SizeOf<WtsSessionInfo>();
                for (var i = 0; i < count; i++)
                {
                    var info = Marshal.PtrToStructure<WtsSessionInfo>(buffer + i * size);
                    if (info.SessionId == 0) continue;
                    var owner = Query(server, info.SessionId, WtsUserName);
                    if (!string.Equals(owner, name, StringComparison.OrdinalIgnoreCase)) continue;
                    found.Add(new RemoteSession(info.SessionId, owner, StateName(info.State)));
                }
            }
            finally { WTSFreeMemory(buffer); }
            return found;
        });
    }

    /// <summary>Logs the given sessions off (this closes the programs running in them).</summary>
    public static void LogOff(string host, string user, string domain, string password, IEnumerable<int> sessionIds)
    {
        var ids = sessionIds.ToList();
        WithConnection(host, user, domain, password, server =>
        {
            foreach (var id in ids)
                if (!WTSLogoffSession(server, id, true))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            return 0;
        });
    }

    /// <summary>"DOMAIN\name" and "name@domain" both become "name".</summary>
    public static string BareUser(string user)
    {
        var i = user.IndexOf('\\');
        if (i >= 0) user = user[(i + 1)..];
        i = user.IndexOf('@');
        return i > 0 ? user[..i] : user;
    }

    private static T WithConnection<T>(string host, string user, string domain, string password, Func<IntPtr, T> work)
    {
        // Sign in to the machine with the saved login, so this works even when this PC is not in the same domain.
        var share = $@"\\{host}\IPC$";
        var login = string.IsNullOrEmpty(domain) || user.Contains('\\') || user.Contains('@') ? user : $@"{domain}\{user}";
        var resource = new NetResource { Type = 0, RemoteName = share };
        var added = false;
        if (!IsThisPc(host))
        {
            var rc = WNetAddConnection2W(ref resource, password, login, 0);
            // 1219/1202: this PC already has a connection to the machine; use that one.
            if (rc == 0) added = true;
            else if (rc != 1219 && rc != 1202) throw new Win32Exception(rc);
        }

        var server = WTSOpenServerW(host);
        try { return work(server); }
        finally
        {
            if (server != IntPtr.Zero) WTSCloseServer(server);
            if (added) WNetCancelConnection2W(share, 0, true);
        }
    }

    private static bool IsThisPc(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1" || host == "::1" ||
        host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase);

    private static string Query(IntPtr server, int sessionId, int kind)
    {
        if (!WTSQuerySessionInformationW(server, sessionId, kind, out var buffer, out _)) return "";
        try { return Marshal.PtrToStringUni(buffer) ?? ""; }
        finally { WTSFreeMemory(buffer); }
    }

    private static string StateName(int state) => state switch
    {
        0 => "Active",
        1 => "Connected",
        4 => "Disconnected",
        5 => "Idle",
        _ => "Other",
    };

    private const int WtsUserName = 5;

    [StructLayout(LayoutKind.Sequential)]
    private struct WtsSessionInfo
    {
        public int SessionId;
        public IntPtr WinStationName;
        public int State;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NetResource
    {
        public int Scope;
        public int Type;
        public int DisplayType;
        public int Usage;
        public string? LocalName;
        public string RemoteName;
        public string? Comment;
        public string? Provider;
    }

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    private static extern int WNetAddConnection2W(ref NetResource resource, string? password, string? user, int flags);

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    private static extern int WNetCancelConnection2W(string name, int flags, bool force);

    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr WTSOpenServerW(string serverName);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSCloseServer(IntPtr server);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSEnumerateSessionsW(IntPtr server, int reserved, int version, out IntPtr info, out int count);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSQuerySessionInformationW(IntPtr server, int sessionId, int infoClass, out IntPtr buffer, out int bytes);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSLogoffSession(IntPtr server, int sessionId, bool wait);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr memory);
}
