# Session Manager

A desktop app for SSH, Remote Desktop (RDP) and VNC connections, and (on Windows) the web pages of devices such as routers, switches and printers. Your servers are kept in a folder tree, sessions open as tabs in one window, and passwords are kept in the system's password store, never in the app's files.

There are two apps built from one code base:

| | Windows | Linux (Arch) |
|---|---|---|
| Interface | WPF | [Avalonia](https://avaloniaui.net) |
| SSH terminal | [xterm.js](https://xtermjs.org) in WebView2 | built-in terminal emulator |
| Remote Desktop | Windows Remote Desktop control, inside the tab | [FreeRDP](https://www.freerdp.com) 3, in its own window or inside the tab |
| VNC | built-in viewer, inside the tab | built-in viewer, inside the tab |
| Device web pages (https) | Edge (WebView2), inside the tab | opened in the default browser |
| Saved passwords | Windows Credential Manager | desktop keyring (GNOME Keyring, KWallet, KeePassXC) via Secret Service |
| Screenshot / PDF scan | Windows text recognition | [Tesseract](https://github.com/tesseract-ocr/tesseract) + poppler |
| Installer | `.msi` | Arch package (`PKGBUILD`) or tarball with `install.sh` |
| Version in this branch | 1.4.1 | 1.4.0 |
| Latest release download | [v1.4.1](../../releases/tag/v1.4.1) | [v1.2.0](../../releases/tag/v1.2.0) (no VNC yet) |

VNC is new in Windows 1.2.0 / Linux 1.3.0, and the SSH / RDP / VNC list tabs with multiple selection in Windows 1.3.0 / Linux 1.4.0. Windows 1.3.0 also adds web sessions, arranging the list by dragging, favourites, online dots, Wake-on-LAN, saved commands and daily backups, 1.3.1 shows only the tab icons when the list is narrow, and 1.3.2 adds Connect as (pick a saved user), a More submenu in the session menu, a "Login failed" dialog that offers saved credentials or a typed password, and a cleaner, more consistent look; 1.3.3 makes the corner icon follow the theme. Windows 1.4.0 adds the update check and a Lithuanian version, and 1.4.1 is a security release (see [Security](#security)). These Windows features are in the v1.4.1 release; the Linux ones are not released yet, so build those from source: [Windows](#build), [Arch](#install-on-arch-from-source-includes-vnc).

Both use [SSH.NET](https://github.com/sshnet/SSH.NET) and .NET 10, and read and write the same session files, so a list exported on one runs on the other.

- [Features](#features)
- [Security](#security): what is protected and what is not
- [Windows](#windows): install, build
- [Linux / Arch](#linux--arch): install, what to install alongside it, desktop notes
- [Building and developing on Linux](#building-and-developing-on-linux): step by step from a fresh clone
- [Project layout](#project-layout)

## Features

### Sessions
- **SSH, RDP and VNC in tabs.** Open many sessions side by side. You can reconnect, duplicate or close tabs, and use Ctrl+Tab and Ctrl+Shift+W.
- **Session list with SSH, RDP, VNC and Web tabs.** Each tab holds that kind of session in any number of folders. A tab you don't use can be hidden (right-click it, or the ⋯ button next to the tabs); the tabs show how many sessions they hold, or how many match the filter (Ctrl+F). You can drag and drop, and expand or collapse all. (The Linux app has no Web tab yet; it opens web sessions in the default browser.)
- **Your own order** (Windows). Drag an item above or below another to put it there, or onto the middle of a folder to move it inside; Alt+Up / Alt+Down move the selected item. The list then keeps your order; *Keep sorted A to Z* (right-click empty space, or ⋯) sorts it by name again.
- **Favourites** (Windows). Right-click → *Add to favourites* puts a star on a session; the star in the filter box shows only favourites.
- **Online dots** (Windows). A small green or red dot on each session's icon says whether its host answers on the session's port, checked about once a minute for the tab you're looking at (hover for details). Sessions behind a jump host aren't checked. Turn it off under ⋯.
- **Wake-on-LAN** (Windows). Right-click → *Wake up* sends the wake-up packet; the network card address is looked up automatically when the computer was on the network lately, and saved. It can connect as soon as the computer answers.
- **Several at once.** Ctrl+click adds or removes an item, Shift+click (or Shift+arrow keys on Windows) selects a range, Ctrl+A selects the whole tab. Then press Del to delete them all after one question, Enter to connect to all of them, drag them into a folder, or right-click to export them.
- **Quick connect.** Type `user@host[:port]`, `rdp://host`, `vnc://host` (also `vnc://host:1` for display 1, `vnc://host::5901` for a port) or `https://address` in the toolbar. On Windows the box also lists your recent sessions when you click into it, and finds saved sessions as you type (↓ to pick one, Enter to connect).
- **Edit several at once** (Windows). Select sessions with Ctrl+click, right-click → *Edit N sessions* and tick what to change: credential profile, user name, password, port, jump host.
- **Label colors and notes** (Windows). Give a session a colored stripe (e.g. red for production) that shows beside it in the list and on its tab, and a note that appears when you hover over it. Both are set in the session's edit window.
- **Tab layouts** (Windows). Right-click a tab → *Layout* to show two tabs side by side, stacked, or four in a grid, instead of one at a time. The selected tab and the next ones in the strip are shown; click a pane to select it.
- **Auto-reconnect** (Windows). Right-click a tab → *Reconnect automatically* to reconnect a dropped tab as soon as the host answers again (checked every 10 seconds, up to 30 tries). It is off by default and not remembered.
- **Duplicate check** (Windows). Adding a second session for the same address and user asks first.
- **Connect as…** Open a saved session with different credentials once.
- **Shortcuts.** On Windows, a desktop shortcut; on Linux, an entry in the application menu (launcher search finds it). Either opens one session directly, and a second launch hands the session to the window that is already open.
- **Ping host.** Checks ICMP and whether the session's TCP port answers.
- **Default presets.** Save one session's settings as the defaults for new sessions.

### SSH
- A full terminal with 256 and 24-bit colors, scrollback, search (Ctrl+Shift+F), clickable links (Ctrl+click on Linux), copy/paste (Ctrl+Shift+C / Ctrl+Shift+V) and resizing. Full-screen programs (vim, htop, mc, tmux) work, including mouse support. Several color schemes (Campbell, One Dark, Dracula, Solarized, Gruvbox, Nord), or "Auto" to follow the app theme.
- **SFTP file panel** next to the terminal: browse, upload (also by dropping files on it), download, rename, delete, and edit a remote file in your editor with upload on save.
- **Port forwarding:** local (`L 8080:db:5432`), remote (`R 9000:localhost:3000`) and dynamic SOCKS (`D 1080`). Forwards listen on this computer only (127.0.0.1), so other machines on the network can't use them.
- **Jump hosts.** Reach a server (SSH, RDP or VNC) through another SSH session.
- **Private key** authentication (`~/.ssh/id_ed25519`, `id_ecdsa`, `id_rsa` are tried automatically).
- **Host key checking.** Remembers fingerprints and warns when a server's key changes. If the remembered-keys file can't be read, connections are refused instead of trusting every server again.
- **Modern algorithms only.** Old key exchange, cipher, MAC and host key algorithms (SHA-1 based, CBC, 3DES, DSA and similar) are not offered, so a very old device may need its SSH settings updated.
- **Multi-exec.** Send what you type to several SSH tabs at once. Sending asks for confirmation first.
- **Saved commands and snippets** (Windows). Right-click an SSH tab → *Send command*: commands you save once and send with a click, to every included tab when multi-exec is on. *Snippets…* (Ctrl+Shift+P) opens a search window over the same commands. `{host}`, `{user}`, `{name}` and `{date}` in a command are filled in for each tab; values with special characters are quoted.
- **Run a command on a folder** (Windows). Right-click a folder → *Run a command on all sessions here…* runs one command on every SSH session in it (6 at a time) with each session's saved login, and lists the result and output per host. It never asks for a password, and there is no terminal, so use commands that don't ask questions (e.g. `sudo -n`). A host whose key you haven't trusted yet is skipped with a message: open that session once first.

### Web pages of devices (Windows)
- **Web sessions** open a device's page (router, switch, firewall, iLO / iDRAC, NAS, printer, camera…) in a tab, with back / forward / reload, the address, *Fill login* and *Open in browser*. Paste a whole address such as `https://10.0.0.1:8443/admin` into Host, or type it into quick connect.
- **Self-signed certificates:** the first time, the certificate is shown (issued to, by, valid until, SHA-256 fingerprint) and you decide whether to trust it. That exact certificate is remembered for the session; if it ever changes you're warned and asked again. Certificates of other sites are never trusted this way.
- **Logins** are saved in Windows Credential Manager like other sessions. Pages that ask with the browser's login box get them automatically; for login forms, click *Fill login*. The browser doesn't store passwords itself.
- **SSH gateway:** reach a device on another network through a saved SSH session.
- mRemoteNG HTTP / HTTPS connections are imported as web sessions.

### Remote Desktop
- Fit to the window or a fixed resolution, color depth and scaling.
- **Mute** (Windows). The speaker button on a tab silences the remote sound; it is remembered per saved session. Muting an RDP tab reconnects it.
- **Log off** (Windows). Closing an RDP tab asks whether to log off your user on the machine or just close the tab (the session then keeps running). Right-click a session → ⋯ → *Log off my user on the machine…* ends all of that user's sessions there. It uses the Windows remote session API with the session's password, which is never put on a command line; it isn't offered for sessions that use a jump host.
- Clipboard, drive (home folder on Linux) and printer redirection. Clipboard redirection is off by default (turn it on per session) so a remote computer can't read what you copy.
- Domain support. Domains you use are offered before the user name.

### VNC
- A VNC viewer built into the app (no extra program needed), showing the remote screen inside the tab. Works with UltraVNC, TightVNC, TigerVNC, x11vnc, RealVNC (with its VNC password option) and other RFB 3.3–3.8 servers.
- **Login:** the classic VNC password, or none. The password is saved like any other (Credential Manager / keyring) and can come from a credential profile, so many machines can share one VNC password. Servers that only offer other login methods (UltraVNC MS-Logon, encryption plugins, VeNCrypt/TLS, macOS Screen Sharing) get a clear message saying so; set them to use a VNC password.
- **Screen updates** in the ZRLE, Hextile, Zlib, CopyRect and Raw encodings; the remote desktop may change size during the session.
- **Toolbar:** Ctrl+Alt+Del, Windows key, *Scale to fit* (off: actual size with scroll bars), *View only*, Refresh, Disconnect.
- **Keyboard, mouse and wheel** go to the remote computer; Ctrl/Alt shortcuts work, typed characters (including accents and other alphabets) are sent as characters.
- **Clipboard:** text copied on the remote computer arrives on yours; text you copy is sent when you click back into the VNC tab. Can be turned off per session.
- **Encryption:** plain VNC is not encrypted. Choose an *SSH gateway* (jump host) in the session to tunnel the connection through SSH.

### Credentials and backups
- Passwords are saved only in the system's password store (see the table above).
- **Encrypted files (Windows).** `sessions.json`, the daily backups and the remembered server keys are encrypted for your Windows account (DPAPI), so a copied or stolen file can't be read on another PC or by another user. Files from older versions are encrypted the first time the new version starts. For more, the menu has *Master password…*: the app then asks for it at startup and the files stay unreadable even to someone using your Windows account. If you forget it the sessions can't be recovered, so keep an exported copy. (The Linux version keeps these files as plain text for now.)
- **Updates are opt-in.** *Check for updates on startup* is off by default; *Check for updates now* is always there. An installer is only installed from the app when GitHub's published SHA-256 of the file matches the download.
- **Daily backups.** A copy of the session list (without passwords) is kept each day the app is used, for the last 30 days, in `Backups` next to `sessions.json`. *Import / Export → Restore a backup…* goes back to one (Windows); the list before the restore is kept as a file.
- **Credential profiles.** One user name and password shared by many sessions; change it once and every session uses the new one.

### Import and export
- **Session lists** (`.smlist`) hold the whole tree or one folder, with credential profiles. Saved passwords can be included, encrypted with a passphrase you choose. The rest of the file (host names, users, folders) is plain text, so keep exports somewhere safe and delete them after use. On import you can merge (duplicates are skipped) or replace.
- **Single sessions** as `.smsession` files, `.rdp` files in both directions, and `.vnc` files (UltraVNC, TightVNC, RealVNC) for import.
- **Import from other tools.** Hosts, ports, users, domains and folders are imported. Passwords that other programs keep encrypted are not read; you can type them in the review screen.

  | Source | Windows | Linux | What is read |
  |---|---|---|---|
  | Remmina | | ✓ | `~/.local/share/remmina/*.remmina` (also Flatpak): RDP, SSH and VNC profiles, groups, display options |
  | PuTTY | ✓ (registry) | ✓ (`~/.putty/sessions`) | Saved SSH sessions |
  | OpenSSH | ✓ | ✓ | `~/.ssh/config` (aliases, HostName, Port, User, IdentityFile) |
  | Windows Remote Desktop (mstsc) | ✓ | | Computers you have connected to, with the remembered user name |
  | `.rdp` files | ✓ | ✓ | Searches Desktop, Documents, Downloads (and OneDrive on Windows), up to 5 levels deep |
  | mRemoteNG | ✓ | ✓ | `confCons.xml` (SSH, RDP, VNC), including its folder structure |
  | MobaXterm | ✓ | ✓ | `.mxtsessions` / `MobaXterm.ini` bookmarks (SSH, RDP, VNC) |
  | VNC viewers | ✓ | ✓ | `.vnc` connection files from UltraVNC, TightVNC and RealVNC: host, port or display number, view-only and scaling (the stored password is not read) |
  | CSV | ✓ | ✓ | KeePass, Bitwarden and spreadsheet exports. Columns are found by name (host / IP / URL, user, password, port, protocol, group). Web logins are skipped. |

- **Scan a screenshot or PDF.** Paste a screenshot (Ctrl+Shift+V), or pick an image or PDF. Text recognition runs on your computer; nothing is uploaded. Server addresses are found along with the user name and password next to each one:
  - tables with a header (`Name | IP | User | Password`), even when a column title is misread;
  - values written beside an IP with no header (`10.0.0.5  admin  Secret1`, `admin:Secret1`, `admin / Secret1`);
  - labelled blocks (`Host: …` / `Username: …` / `Password: …`);
  - `user@host:port`, `ssh://`, `rdp://` and `vnc://` addresses;
  - RDP rows with `DOMAIN\user`.

  The protocol is guessed from words like *RDP*, *VNC*, *UltraVNC*, *Windows* or *Linux* (also in a heading right above the address) and from ports 22, 3389 and 5900–5999. VNC entries keep only the password.
- **Review before adding.** Every import opens an editable list: tick or untick entries and fix misread values, show or hide passwords, optionally put everything in a new folder, skip connections you already have, and save identical logins as one shared credential profile.

### Appearance
- Light and dark themes, switched from the toolbar.
- Accent color (presets or any hex color) and interface size, 80–150 %.
- Windows only: main color, background picture, close animation.

## Security

What the Windows app (1.4.1) does to protect your data and connections:

- **Passwords** are never in the app's files; they are in Windows Credential Manager (Linux: the desktop keyring).
- **Data files are encrypted** (sessions, daily backups, remembered server keys): by default with your Windows account key, optionally with a master password (AES-256-GCM, PBKDF2-SHA256 with 300,000 rounds). A damaged or edited file is detected and refused. Without a master password, another program running as you can still open the files.
- **Updates are opt-in**, come only from this project's GitHub releases over https, and are installed only when GitHub's SHA-256 matches the download. The installer is not code-signed yet.
- **SSH** uses modern algorithms only, remembers host keys and refuses to connect if that record can't be read, and tunnels listen on 127.0.0.1 only.
- **RDP** uses network-level authentication; **web sessions** trust a self-signed certificate only after you confirm that exact certificate; **VNC** shows when a connection is not encrypted.
- **Clipboard redirection** to remote desktops is off by default.
- **Imports** reject files with XML external entities, and multi-exec asks before sending to several tabs.
- **The error log** is limited in size and rotated.

Not covered: the Linux app keeps its files as plain text for now; VNC itself has no encryption (use an SSH gateway); there is no audit log or per-user access control; files an older version left behind, and exported `.smlist` files, are not encrypted.

## Windows

### Requirements
- Windows 10 1809 or later, or Windows 11, x64
- Microsoft Edge WebView2 Runtime (included in Windows 11 and current Windows 10)
- For screenshot and PDF scanning: a Windows display language with text recognition support (English and most others)

### Install
Download `SessionManager-<version>.msi` from [Releases](../../releases) and run it. Installing a newer build over an older one replaces it and keeps your sessions and settings. The installer is self-contained (it includes the .NET runtime), installs per-machine, and adds Start-menu and optional desktop shortcuts.

The MSI is **not code-signed**, so Windows SmartScreen may show "Windows protected your PC". Choose *More info → Run anyway*.

App data (the session tree, settings and known host keys) is stored in `%APPDATA%\SessionManager`. Set the `SESSIONMANAGER_DATA` environment variable to use another folder; that copy then runs as a separate instance.

### Build
Requires the .NET 10 SDK.

```powershell
dotnet build src/SessionManager
dotnet run --project src/SessionManager
dotnet run --project tests/SessionManager.Tests        # tests, including real OCR of a generated image and PDF, and the VNC tab against a test server
powershell -ExecutionPolicy Bypass -File installer\build.ps1   # MSI (WiX v5 via NuGet) → artifacts\installer\
```

## Linux / Arch

### Install on Arch (prebuilt, no .NET SDK needed)

The repository is private, so download the release with the GitHub CLI:

```bash
sudo pacman -S --needed git github-cli base-devel
gh auth login
gh repo clone Vyrutis/SessionManager
cd SessionManager/packaging/arch-bin
gh release download v1.2.0 -p 'sessionmanager-*-linux-x64.tar.gz'
makepkg -si
```

`makepkg -si` installs the dependencies from the table below, then the package `sessionmanager-bin`: the app in `/usr/lib/sessionmanager`, the `sessionmanager` command, an application-menu entry, icons and the file types `.smlist` / `.smsession`. Remove it with `sudo pacman -R sessionmanager-bin`.

### Install on Arch from source (includes VNC)

The released v1.2.0 package has no VNC yet. To get the current version (1.4.0, with VNC), build the package from the repository. This needs the .NET 10 SDK, which `makepkg` installs for the build:

```bash
sudo pacman -S --needed git github-cli base-devel
gh auth login
gh repo clone Vyrutis/SessionManager      # or, if you cloned before: cd SessionManager && git pull
cd SessionManager/packaging/arch
makepkg -si
```

This installs the package `sessionmanager` (it replaces `sessionmanager-bin` if that is installed). More detail in [Building and developing on Linux](#building-and-developing-on-linux).

### Other distributions (or without pacman)

```bash
tar xzf sessionmanager-1.2.0-linux-x64.tar.gz
cd sessionmanager-1.2.0-linux-x64
./install.sh               # for your user, into ~/.local      (sudo ./install.sh --system → /usr/local)
./install.sh --uninstall   # removes it again; your sessions stay
```

`install.sh` lists any of the optional programs below that are missing.

### What it uses on the system

| Package (Arch) | Needed for | Installed by the PKGBUILD |
|---|---|---|
| `freerdp` (3.x) | Remote Desktop sessions (`xfreerdp3`, or `sdl-freerdp3`) | yes |
| `libsecret` | saving passwords (`secret-tool`) | yes |
| `gnome-keyring` **or** KWallet **or** KeePassXC (Secret Service on) | the keyring itself | optional: install one if your desktop has none (KDE Plasma has KWallet; GNOME has GNOME Keyring) |
| `tesseract`, `tesseract-data-eng` | scanning screenshots and PDFs (add e.g. `tesseract-data-deu` for other languages; your desktop language is used when installed) | optional |
| `poppler` | scanning PDFs (`pdftoppm`) | optional |
| `wl-clipboard` (Wayland) / `xclip` (X11) | pasting screenshots when the clipboard isn't read directly | optional |
| `xdg-utils` | opening links and files edited over SFTP | optional |
| `ttf-dejavu` | terminal font (any monospace font works; JetBrains Mono, Hack or Noto Sans Mono are used if installed) | yes |

```bash
sudo pacman -S --needed gnome-keyring tesseract tesseract-data-eng poppler wl-clipboard xclip xdg-utils
```

### Where things are
- Sessions, settings, known host keys: `~/.config/SessionManager/` (`sessions.json` is the same format as on Windows; `linux.json` holds the Linux-only settings). `SESSIONMANAGER_DATA=/some/dir sessionmanager` runs a separate copy.
- Passwords: in the keyring, labelled "Session Manager", with the attributes `application=sessionmanager id=<session id>`. See them in Seahorse ("Passwords and Keys") or KWalletManager; look one up with `secret-tool lookup application sessionmanager id <id>`.
- FreeRDP's trusted server certificates: `~/.config/freerdp/server/`.
- Crash log, if something goes wrong: `~/.config/SessionManager/crash.log`.
- Application-menu entries for single sessions: `~/.local/share/applications/sessionmanager-<id>.desktop`.

### Desktop notes
- **Wayland and X11.** The app runs on X11, and on Wayland (KDE Plasma, GNOME, Hyprland, Sway…) through XWayland, which those desktops include. If text is too small or large, change *Settings → Interface size*.
- **Remote Desktop** opens in FreeRDP's own window by default: it can go full screen (Ctrl+Alt+Enter), resizes the remote desktop with the window, and grabs the keyboard. *Settings → Show the remote desktop inside the tab* draws it inside the tab instead (X11/XWayland, experimental). The password is handed to FreeRDP on its standard input, so it never shows in the process list. A server's certificate is trusted the first time and checked after that.
- **VNC** is drawn inside the tab by the app itself; nothing extra needs to be installed. The VNC password is the only login it uses, so the session dialog has no user name for VNC. To encrypt the connection, pick an *SSH gateway* in the session.
- **Keyring.** If saving a password fails, no Secret Service keyring is running or it is locked. On minimal window managers start `gnome-keyring-daemon` with your session, or enable "Secret Service" in KeePassXC. Without a keyring the app still works and asks for passwords when connecting.
- **Keyboard in the terminal.** Ctrl+Shift+C / Ctrl+Shift+V copy and paste, Shift+Insert pastes, Shift+PageUp/PageDown scroll, Ctrl+Shift+F finds, Ctrl+Shift+Plus/Minus change the font size, middle-click pastes. Every other key goes to the server.

## Building and developing on Linux

Everything below runs from a fresh clone on Arch. Other distributions work the same once the .NET 10 SDK is installed.

### 1. Tools

```bash
sudo pacman -S --needed git github-cli base-devel dotnet-sdk
dotnet --list-sdks          # must show 10.x
```

If `dotnet --list-sdks` shows an older version, install `dotnet-sdk-bin` from the AUR, or Microsoft's install script: `curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0` (then add `~/.dotnet` to `PATH`).

### 2. Get the code

```bash
gh auth login
gh repo clone Vyrutis/SessionManager
cd SessionManager
```

### 3. Run it from source

```bash
dotnet run --project src/SessionManager.Linux
```

Use a throw-away data folder while developing, so your real sessions aren't touched:

```bash
SESSIONMANAGER_DATA=/tmp/sm-dev dotnet run --project src/SessionManager.Linux
```

### 4. Test

```bash
dotnet run --project tests/SessionManager.Linux.Tests                 # terminal emulator, importers, FreeRDP arguments, OCR parsing, VNC client against a test server, window rendering
dotnet run --project tests/SessionManager.Linux.Tests -- /tmp/sm-shots # the same, and saves pictures of the windows there
```

The Windows test project (`tests/SessionManager.Tests`) only builds on Windows. The shared code it covers lives in `src/SessionManager.Core`, so run both suites when changing it.

### 5. Build the package

Arch package straight from your checkout (uses the `PKGBUILD` in `packaging/arch`):

```bash
cd packaging/arch
makepkg -si          # build, then install with pacman
cd ../..
```

Release tarball for any distribution (plus the prebuilt Arch package with `--arch`):

```bash
packaging/linux/build.sh            # → artifacts/linux/sessionmanager-<version>-linux-x64.tar.gz (+ .sha256)
packaging/linux/build.sh --arch     # also makes packaging/arch-bin/sessionmanager-bin-<version>-1-x86_64.pkg.tar.zst
```

### 6. Make a new version

1. Raise `<Version>` in `src/SessionManager.Linux/SessionManager.Linux.csproj` and `pkgver` in both `packaging/arch/PKGBUILD` and `packaging/arch-bin/PKGBUILD` (reset `pkgrel` to 1).
2. Run the tests and `packaging/linux/build.sh`.
3. Commit, tag and publish:
   ```bash
   git commit -am "Session Manager 1.2.1"
   git tag v1.2.1 && git push && git push --tags
   gh release create v1.2.1 artifacts/linux/sessionmanager-1.2.1-linux-x64.tar.gz{,.sha256} --title "Session Manager 1.2.1" --notes "…"
   ```

### Where to change what

| To change | Look in |
|---|---|
| Session tree, file formats, imports, OCR parsing, SSH connection, keyring | `src/SessionManager.Core` (shared by both apps) |
| Linux window, toolbar, menus, tree, tabs | `src/SessionManager.Linux/MainWindow*.cs` |
| Session list: SSH / RDP / VNC / Web tabs, multiple selection, drag and drop, your own order, filter, favourites | `src/SessionManager.Linux/MainWindow.List.cs`, Windows: `src/SessionManager/MainWindow.List.cs` |
| Windows: online dots, quick-connect list, Wake-on-LAN, editing several sessions, saved commands, duplicates | `src/SessionManager/MainWindow.Status.cs`, `MainWindow.Quick.cs`, `MainWindow.Tools.cs` |
| Windows: web sessions (certificates, logins) | `src/SessionManager/WebSessionView.cs` |
| Terminal (escape sequences / drawing / keys) | `src/SessionManager.Linux/Terminal/VtTerminal.cs`, `TerminalView.cs` |
| Remote Desktop (FreeRDP command line, exit messages) | `src/SessionManager.Linux/FreeRdp.cs`, `RdpTab.cs` |
| VNC protocol (login, screen encodings, keys) | `src/SessionManager.Core/Vnc/` (shared) |
| VNC tab (drawing, mouse, keyboard, clipboard, toolbar) | `src/SessionManager.Linux/VncTab.cs`, Windows: `src/SessionManager/VncView.cs` |
| Colors, theme | `src/SessionManager.Linux/UiTheme.cs`, `Terminal/TerminalScheme.cs` |
| Package contents, dependencies | `packaging/arch/PKGBUILD`, `packaging/arch-bin/PKGBUILD`, `packaging/linux/` |

## Project layout

```
src/SessionManager.Core/     shared by both apps (no UI)
  Models, SessionStore       session tree and sessions.json
  SessionFile, SessionList   .smsession / .rdp / .smlist import and export
  ConnectionImport           Remmina / PuTTY / ssh config / mstsc / .rdp search / mRemoteNG / MobaXterm / .vnc / CSV
  ScreenshotScan             finding connections in recognized text (rows, columns, labels)
  SshConnector, KnownHosts   SSH login, jump hosts, port forwards, host keys
  CredentialStore            Windows Credential Manager, or SecretService (Linux keyring)
  SessionBackup              daily copies of sessions.json and restoring them
  WakeOnLan, HostProbe       wake-up packets, network card lookup, the online check
  CertificateFingerprint     SHA-256 fingerprints of web certificates
  Vnc/                       VNC client: VncClient (RFB 3.3–3.8, ZRLE/Hextile/Zlib/CopyRect/Raw), VncAuth (DES), VncKeys
src/SessionManager/          the Windows app (WPF)
  MainWindow.*, SessionDialog, ImportReviewWindow, Theme*, ColorPicker, CloseAnimation
  SshTerminalView, SftpPanel, RdpView, VncView, WebSessionView, WindowsOcr, wwwroot/ (xterm.js)
src/SessionManager.Linux/    the Linux app (Avalonia)
  MainWindow*.cs             window, tree, tabs, import / export / scan
  SshTab, SftpPanel          SSH tab and file panel
  Terminal/                  terminal emulator (VtTerminal) and its view
  RdpTab, FreeRdp            Remote Desktop through FreeRDP
  VncTab                     VNC tab (screen, input, clipboard, toolbar)
  TesseractOcr, ClipboardImage   scanning on Linux
  SessionDialog, CredentialsWindow, ImportReviewWindow, SettingsWindow, Dialogs, UiTheme
tests/SessionManager.Tests/        Windows test runner
tests/SessionManager.Linux.Tests/  Linux test runner (also runs on Windows)
installer/                   WiX MSI project and build script (Windows)
packaging/linux/             desktop entry, icons, file types, install.sh, build.sh (tarball)
packaging/arch/              PKGBUILD that builds from this checkout
packaging/arch-bin/          PKGBUILD for the prebuilt release tarball
```

## License and author

MIT License, see [LICENSE](LICENSE). Created by [Vyrutis](https://github.com/Vyrutis).
