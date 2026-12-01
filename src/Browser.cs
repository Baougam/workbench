using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Workbench
{
    /// <summary>
    /// Browser-Erweiterung „Download with Workbench“ (Chrome, Edge, Brave …).
    /// Steckt in der exe, wird nach %LOCALAPPDATA%\Workbench\Browser ausgepackt. Verbindung über Native Messaging:
    /// der Browser startet Workbench.exe mit „chrome-extension://…“, schickt eine Nachricht, Workbench stellt sie als Auftrag ein.
    /// Fremde Erweiterungen darf kein Programm selbst installieren – Workbench kopiert die Adresse der Seite
    /// und trägt ihn ins Ordner-Fenster des Browsers ein; den Rest klickt man selbst.
    /// </summary>
    static class Browser
    {
        public const string Host = "com.workbench.host";
        public const string Id = "mffnoocgaogljpgadglahpfhiaodlgab";   // aus dem festen Schlüssel im manifest.json (selbst geladen)
        // Die Stores vergeben eigene IDs – nach der Freigabe hier eintragen (siehe store\ANLEITUNG.md)
        public const string ChromeStoreId = "edemmbeiphjpkckooicmbelgogegjejh";   // Chrome Web Store (gilt auch für Brave, Vivaldi)
        public const string EdgeStoreId = "";

        static string[] Herkuenfte { get { return new[] { Id, ChromeStoreId, EdgeStoreId }.Where(x => x.Length == 32).Select(x => "chrome-extension://" + x + "/").ToArray(); } }

        /// <summary>Store-Seite für diesen Browser, sobald die Erweiterung dort veröffentlicht ist – sonst null.</summary>
        public static string StoreSeite(Ziel z)
        {
            if (z.Name == "Edge") return EdgeStoreId.Length == 32 ? "https://microsoftedge.microsoft.com/addons/detail/" + EdgeStoreId : null;
            return ChromeStoreId.Length == 32 ? "https://chromewebstore.google.com/detail/" + ChromeStoreId : null;
        }

        static readonly string[] HostSchluessel =
        {
            @"Software\Google\Chrome\NativeMessagingHosts\",
            @"Software\Microsoft\Edge\NativeMessagingHosts\",
            @"Software\BraveSoftware\Brave-Browser\NativeMessagingHosts\",
            @"Software\Chromium\NativeMessagingHosts\",
            @"Software\Vivaldi\NativeMessagingHosts\"
        };

        public static string Ordner { get { return Path.Combine(Paths.Daten, "Browser"); } }
        static string HostDatei { get { return Path.Combine(Paths.Daten, "browser-host.json"); } }

        public static string Exe
        {
            get { return Install.IstInstallierteKopie() || !File.Exists(Install.Ziel) ? System.Reflection.Assembly.GetExecutingAssembly().Location : Install.Ziel; }
        }

        // ---------- Auspacken + Anmelden ----------

        /// <summary>Erweiterung aus der exe in den Ordner schreiben (nur was sich geändert hat).</summary>
        public static void Auspacken(string ziel)
        {
            Directory.CreateDirectory(ziel);
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            foreach (var name in asm.GetManifestResourceNames())
            {
                if (!name.StartsWith("browser/")) continue;
                byte[] daten;
                using (var s = asm.GetManifestResourceStream(name)) using (var ms = new MemoryStream()) { s.CopyTo(ms); daten = ms.ToArray(); }
                string datei = Path.Combine(ziel, name.Substring(8));
                if (name.EndsWith(".json") || name.EndsWith(".js"))
                    daten = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(daten).Replace("__VERSION__", Program.Version));
                if (File.Exists(datei) && File.ReadAllBytes(datei).SequenceEqual(daten)) continue;
                File.WriteAllBytes(datei, daten);
            }
        }

        /// <summary>Native-Messaging-Host für alle Chromium-Browser eintragen (HKCU, keine Adminrechte).</summary>
        public static void Anmelden()
        {
            try
            {
                Auspacken(Ordner);
                var host = new Dictionary<string, object>
                {
                    { "name", Host },
                    { "description", "Workbench" },
                    { "path", Exe },
                    { "type", "stdio" },
                    { "allowed_origins", Herkuenfte }
                };
                File.WriteAllText(HostDatei, Store.Json().Serialize(host), new UTF8Encoding(false));
                foreach (var k in HostSchluessel)
                    using (var r = Registry.CurrentUser.CreateSubKey(k + Host)) r.SetValue("", HostDatei);
            }
            catch (Exception ex) { Log.Fehler("Browser.Anmelden", ex); }
        }

        public static void Abmelden()
        {
            foreach (var k in HostSchluessel)
                try { Registry.CurrentUser.DeleteSubKeyTree(k + Host, false); } catch { }
            try { if (File.Exists(HostDatei)) File.Delete(HostDatei); } catch { }
            try { if (Directory.Exists(Ordner)) Directory.Delete(Ordner, true); } catch { }
        }

        // ---------- Native Messaging (Workbench.exe als Host) ----------

        /// <summary>Eine Nachricht lesen (4 Byte Länge + JSON) und in eine Auftragszeile übersetzen; null = nichts zu tun.</summary>
        public static string NachrichtLesen(Stream ein)
        {
            var len = new byte[4];
            if (Lesen(ein, len) < 4) return null;
            int n = BitConverter.ToInt32(len, 0);
            if (n <= 0 || n > 1 << 20) return null;
            var buf = new byte[n];
            if (Lesen(ein, buf) < n) return null;
            var d = Store.Json().Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(buf));
            object op, zeit, pfad;
            d.TryGetValue("op", out op);
            d.TryGetValue("time", out zeit);
            d.TryGetValue("path", out pfad);
            string o = op as string, z = zeit as string, p = pfad as string;
            if (o == "hello")
            {
                object br; d.TryGetValue("browser", out br);
                string bn = br as string;
                return new[] { "Chrome", "Edge", "Brave", "Vivaldi" }.Contains(bn) ? "browser\thallo\t" + bn : null;
            }
            if ((o == "plan" || o == "done") && !string.IsNullOrEmpty(p) && (ZeitUI.Stationen.Contains(z)))
            {
                if (p.IndexOf('\t') >= 0 || p.IndexOf('\n') >= 0 || !Path.IsPathRooted(p)) return null;
                return (o == "plan" ? "vormerken\t" : "fertig\t") + z + "\t" + Path.GetFullPath(p);
            }
            return null;
        }

        static int Lesen(Stream s, byte[] b)
        {
            int ges = 0;
            while (ges < b.Length) { int r = s.Read(b, ges, b.Length - ges); if (r <= 0) break; ges += r; }
            return ges;
        }

        public static void Antworten(Stream aus)
        {
            var j = Encoding.UTF8.GetBytes("{\"ok\":true}");
            aus.Write(BitConverter.GetBytes(j.Length), 0, 4);
            aus.Write(j, 0, j.Length);
            aus.Flush();
        }

        // ---------- Einrichten ----------

        public class Ziel { public string Name, Exe, Seite; }

        /// <summary>Läuft dieser Browser gerade?</summary>
        public static bool Laeuft(Ziel z) { try { return Process.GetProcessesByName(Path.GetFileNameWithoutExtension(z.Exe)).Length > 0; } catch { return false; } }

        /// <summary>Name des Standard-Browsers (aus der Windows-Zuordnung für Links), oder null.</summary>
        public static string Standard()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice"))
                {
                    string id = k != null ? (k.GetValue("ProgId") as string ?? "") : "";
                    id = id.ToLowerInvariant();
                    if (id.Contains("brave")) return "Brave";
                    if (id.Contains("msedge")) return "Edge";
                    if (id.Contains("vivaldi")) return "Vivaldi";
                    if (id.Contains("chrome")) return "Chrome";
                }
            }
            catch { }
            return null;
        }

        /// <summary>Alle installierten Browser, die Chrome-Erweiterungen können.</summary>
        public static List<Ziel> Finden()
        {
            var l = new List<Ziel>();
            string[][] alle = { new[] { "Chrome", "chrome" }, new[] { "Edge", "msedge" }, new[] { "Brave", "brave" }, new[] { "Vivaldi", "vivaldi" } };
            foreach (var b in alle)
            {
                string exe = AppPfad(Registry.CurrentUser, b[1]) ?? AppPfad(Registry.LocalMachine, b[1]);
                if (exe != null) l.Add(new Ziel { Name = b[0], Exe = exe, Seite = b[0].ToLowerInvariant() + "://extensions" });
            }
            return l;
        }

        static string AppPfad(RegistryKey wurzel, string name)
        {
            try
            {
                using (var k = wurzel.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + name + ".exe"))
                {
                    string p = k == null ? null : k.GetValue("") as string;
                    if (string.IsNullOrEmpty(p)) return null;
                    p = p.Trim('"');
                    return File.Exists(p) ? p : null;
                }
            }
            catch { return null; }
        }

        static BrowserKarte karte;

        /// <summary>
        /// Vorbereiten, Browserfenster öffnen, Hilfekarte zeigen. Browser öffnen „…://extensions“ nicht auf Zuruf eines Programms
        /// (geprüft: es kommt ein leerer Tab) – darum liegt die Adresse in der Zwischenablage.
        /// </summary>
        public static void Einrichten(Einstellungen cfg, Ziel z)
        {
            cfg.Browser = true;
            cfg.Speichern();
            Anmelden();
            // Im Store veröffentlicht: einfach die Store-Seite öffnen – dort ein Klick auf „Hinzufügen“
            string store = StoreSeite(z);
            if (store != null)
            {
                try { Process.Start(new ProcessStartInfo(z.Exe, store) { UseShellExecute = false }); } catch (Exception ex) { Log.Fehler("Store öffnen", ex); }
                return;
            }
            try { Clipboard.SetText(z.Seite); } catch { }
            string proz = Path.GetFileNameWithoutExtension(z.Exe).ToLowerInvariant();
            var vorher = Fenster(proz);
            try { Process.Start(new ProcessStartInfo(z.Exe, "--new-window") { UseShellExecute = false }); } catch (Exception ex) { Log.Fehler("Browser öffnen", ex); }
            AdresseTippen(proz, vorher, z.Seite);
            if (karte != null) karte.Schliessen();
            karte = new BrowserKarte(z);
            karte.Show();
        }

        public static bool IstVerbunden(Einstellungen cfg, string name) { return ("," + cfg.BrowserNamen + ",").Contains("," + name + ","); }

        /// <summary>Die Erweiterung hat sich gemeldet.</summary>
        public static void Verbunden(Einstellungen cfg, string name)
        {
            if (!cfg.Browser || !IstVerbunden(cfg, name))
            {
                cfg.Browser = true;
                if (!IstVerbunden(cfg, name)) cfg.BrowserNamen = (cfg.BrowserNamen + "," + name).Trim(',');
                cfg.Speichern();
            }
            if (karte != null && karte.BrowserName == name) { karte.Fertig(); karte = null; }
        }

        // ---------- Erweiterungsseite selbst öffnen: die Adresse ins neue Fenster tippen ----------

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public KEYBDINPUT ki; public long pad1; }
        [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
        const uint KEYUP = 0x2, UNICODE = 0x4;

        /// <summary>Sichtbare Hauptfenster eines Browsers.</summary>
        static HashSet<IntPtr> Fenster(string prozessName)
        {
            var l = new HashSet<IntPtr>();
            EnumWindows((h, x) =>
            {
                if (!IsWindowVisible(h)) return true;
                uint pid; GetWindowThreadProcessId(h, out pid);
                try { using (var p = Process.GetProcessById((int)pid)) if (p.ProcessName.ToLowerInvariant() == prozessName && Klasse(h).StartsWith("Chrome_WidgetWin")) l.Add(h); } catch { }
                return true;
            }, IntPtr.Zero);
            return l;
        }

        /// <summary>
        /// Browser öffnen „…://extensions“ nicht auf Zuruf. Darum: warten, bis das neu geöffnete Fenster vorn ist, dann
        /// Strg+L, Adresse, Enter tippen. Nur in dieses neue Fenster – ist etwas anderes vorn, wird nichts getippt (Zwischenablage bleibt).
        /// </summary>
        static void AdresseTippen(string prozessName, HashSet<IntPtr> vorher, string adresse)
        {
            var t = new System.Threading.Thread(() =>
            {
                for (int i = 0; i < 40; i++)
                {
                    System.Threading.Thread.Sleep(150);
                    var vorn = GetForegroundWindow();
                    if (vorn == IntPtr.Zero || vorher.Contains(vorn) || !Fenster(prozessName).Contains(vorn)) continue;
                    System.Threading.Thread.Sleep(350);   // Fenster fertig aufgebaut, Adressleiste bereit
                    if (GetForegroundWindow() != vorn) return;
                    var tasten = new List<INPUT>();
                    Action<ushort, bool> vk = (k, hoch) => tasten.Add(new INPUT { type = 1, ki = new KEYBDINPUT { wVk = k, dwFlags = hoch ? KEYUP : 0 } });
                    vk(0x11, false); vk(0x4C, false); vk(0x4C, true); vk(0x11, true);           // Strg+L
                    foreach (char c in adresse) { tasten.Add(new INPUT { type = 1, ki = new KEYBDINPUT { wScan = c, dwFlags = UNICODE } }); tasten.Add(new INPUT { type = 1, ki = new KEYBDINPUT { wScan = c, dwFlags = UNICODE | KEYUP } }); }
                    vk(0x0D, false); vk(0x0D, true);                                             // Enter
                    SendInput((uint)tasten.Count, tasten.ToArray(), Marshal.SizeOf(typeof(INPUT)));
                    if (AdresseGetippt != null) AdresseGetippt();
                    return;
                }
            }) { IsBackground = true };
            t.Start();
        }

        public static event Action AdresseGetippt;

        // ---------- Pfad ins Ordner-Fenster des Browsers eintragen ----------

        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr h, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        const int WM_SETTEXT = 0x000C;

        static string Klasse(IntPtr h) { var sb = new StringBuilder(64); GetClassName(h, sb, 64); return sb.ToString(); }

        /// <summary>
        /// Offenes Ordner-Fenster des Browsers suchen und den Pfad eintragen. Nur das Ordner-Fenster hat ein Edit 1152 direkt im
        /// Dialog; „Öffnen“ (1148) und „Speichern“ (1001) bleiben unberührt. Noch nicht fertig aufgebaut → nächstes Mal wieder.
        /// </summary>
        public static bool PfadEintragen(HashSet<IntPtr> schon, string prozessName)
        {
            bool ok = false;
            EnumWindows((h, l) =>
            {
                if (schon.Contains(h) || !IsWindowVisible(h) || Klasse(h) != "#32770") return true;
                uint pid; GetWindowThreadProcessId(h, out pid);
                try { using (var p = Process.GetProcessById((int)pid)) if (p.ProcessName.ToLowerInvariant() != prozessName) return true; } catch { return true; }
                IntPtr feld = GetDlgItem(h, 1152);
                if (feld == IntPtr.Zero || Klasse(feld) != "Edit" || !IsWindowVisible(feld)) return true;
                schon.Add(h);
                SendMessage(feld, WM_SETTEXT, IntPtr.Zero, Ordner);
                // gleich bestätigen („Ordner auswählen“); falls das Fenster dabei nur hineinspringt, ein zweites Mal
                var dlg = h;
                PostMessage(dlg, 0x0111, new IntPtr(1), IntPtr.Zero);
                var nach = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                nach.Tick += delegate { nach.Stop(); if (IsWindow(dlg) && IsWindowVisible(dlg)) PostMessage(dlg, 0x0111, new IntPtr(1), IntPtr.Zero); };
                nach.Start();
                ok = true;
                return false;
            }, IntPtr.Zero);
            return ok;
        }
    }

    /// <summary>
    /// Glas-Pille unten mittig, solange man im Browser klickt: nur der aktuelle Schritt in Worten, daneben vier Punkte als Fortschritt.
    /// Kein Titel, keine Liste. Die Erklärung steht nur als Tooltip.
    /// </summary>
    class BrowserKarte : Window
    {
        readonly DispatcherTimer suche;
        readonly HashSet<IntPtr> gesehen = new HashSet<IntPtr>();
        readonly Grid huelle;
        readonly TranslateTransform schiebe = new TranslateTransform(0, 18);
        readonly DateTime seit = DateTime.UtcNow;
        readonly TextBlock text;
        readonly StackPanel punkte = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 4, 0) };
        readonly Border pille;
        bool zu;
        int jetzt = -1;

        public readonly string BrowserName;
        readonly string prozess;
        static readonly string[] schritte = { "Opening the extensions page …", "Turn on Developer mode", "Click Load unpacked", "Selecting the folder …", "Connected" };
        readonly string[] hilfe;

        public BrowserKarte(Browser.Ziel ziel)
        {
            BrowserName = ziel.Name;
            prozess = Path.GetFileNameWithoutExtension(ziel.Exe).ToLowerInvariant();
            hilfe = new[] { "If nothing opens: paste " + ziel.Seite + " into the address bar (it's on your clipboard)", "The switch at the top right of the extensions page", "Appears once Developer mode is on", "Workbench picks the folder for you", "Right-click a link › Download with Workbench" };
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            FontFamily = UI.Schrift;
            Title = "Workbench";

            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = Farbe.B("#FF8FB4FF"), VerticalAlignment = VerticalAlignment.Center, ToolTip = ziel.Name });
            text = new TextBlock { FontSize = 12.5, Foreground = Farbe.Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            sp.Children.Add(text);
            sp.Children.Add(punkte);
            sp.Children.Add(Pille.Symbol(Ikon.X, "Close", Farbe.Text3, Schliessen));
            pille = Pille.Neu(sp);
            huelle = new Grid { Margin = new Thickness(24, 12, 24, 18), RenderTransform = schiebe, Opacity = 0 };
            huelle.Children.Add(pille);
            Content = huelle;
            Schritt(0);

            SourceInitialized += delegate { Native.NichtAktivieren(new WindowInteropHelper(this).Handle); };
            SizeChanged += delegate { Platzieren(); };
            Loaded += delegate
            {
                Platzieren();
                huelle.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = UI.Weich });
                schiebe.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = UI.Weich });
            };

            // Sobald der Browser sein Ordner-Fenster öffnet: Pfad eintragen und bestätigen
            suche = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(350) };
            suche.Tick += delegate
            {
                if ((DateTime.UtcNow - seit).TotalMinutes > 15) { suche.Stop(); return; }
                if (Browser.PfadEintragen(gesehen, prozess)) Schritt(3);
            };
            suche.Start();
            Action getippt = null;
            getippt = () => Dispatcher.BeginInvoke(new Action(() => { Browser.AdresseGetippt -= getippt; if (!zu && jetzt < 1) Schritt(1); }));
            Browser.AdresseGetippt += getippt;
        }

        /// <summary>Text wechselt weich; Punkte: erledigt grün, aktuell als kleine Bernstein-Pille.</summary>
        void Schritt(int aktiv)
        {
            if (aktiv == jetzt) return;
            jetzt = aktiv;
            text.Text = schritte[Math.Min(aktiv, schritte.Length - 1)];
            text.ToolTip = hilfe[Math.Min(aktiv, hilfe.Length - 1)];
            if (!Vorschau.Sofort) text.BeginAnimation(OpacityProperty, new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(200)));
            punkte.Children.Clear();
            for (int i = 0; i < 4; i++)
            {
                bool fertig = i < aktiv, an = i == aktiv;
                punkte.Children.Add(new Border { Width = an ? 14 : 5, Height = 5, CornerRadius = new CornerRadius(2.5), Margin = new Thickness(2, 0, 2, 0),
                    Background = fertig ? Farbe.Gut : an ? Farbe.Akzent : Farbe.B("#33FFFFFF") });
            }
        }

        /// <summary>Nur für --render: Inhalt ohne Fenster, Schritt gesetzt.</summary>
        public FrameworkElement FuerBild(int schritt)
        {
            suche.Stop();
            Schritt(schritt);
            Content = null;
            huelle.Opacity = 1;
            schiebe.Y = 0;
            return huelle;
        }

        public void Fertig()
        {
            Schritt(4);
            suche.Stop();
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) };
            t.Tick += delegate { t.Stop(); Schliessen(); };
            t.Start();
        }

        public void Schliessen()
        {
            if (zu) return;
            zu = true;
            suche.Stop();
            var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
            a.Completed += delegate { Close(); };
            huelle.BeginAnimation(OpacityProperty, a);
            schiebe.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 12, TimeSpan.FromMilliseconds(180)));
        }

        void Platzieren()
        {
            var src = PresentationSource.FromVisual(this);
            var wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
            Matrix m = src != null && src.CompositionTarget != null ? src.CompositionTarget.TransformFromDevice : Matrix.Identity;
            var u = m.Transform(new Point(wa.Right, wa.Bottom));
            var o = m.Transform(new Point(wa.Left, wa.Top));
            Left = o.X + (u.X - o.X - ActualWidth) / 2;
            Top = Math.Max(o.Y, u.Y - ActualHeight);
        }
    }
}
