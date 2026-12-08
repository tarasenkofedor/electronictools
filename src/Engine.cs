// ElectronicTools - engine. C# 5 / .NET Framework 4.x (ships with Windows 10 and 11).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using Microsoft.Win32;

namespace ElectronicTools
{
    public enum LangState { Ready, Missing, Unknown }

    public sealed class LocaleOption
    {
        public string Code;
        public LangState State;
        public List<string> MissingFiles = new List<string>();
    }

    public sealed class RegValue
    {
        public RegistryView View;
        public string Path;
        public string Locale;
    }

    public sealed class Game
    {
        public string Name;
        public string InstallDir;
        public List<RegValue> Values = new List<RegValue>();
        public List<LocaleOption> Options = new List<LocaleOption>();
        public string RegistryLocale { get { return Values.Count == 0 ? "" : Values[0].Locale; } }
        public bool IsSetTo(string locale) { return Values.All(v => v.Locale == locale); }
        public override string ToString() { return Name; }
    }

    public enum Problem { Other, GameOpen, EaOpen }

    public sealed class UserError : Exception
    {
        public readonly Problem Kind;
        public string What = "";   // the name of the game that is open
        public UserError(string m, Problem kind = Problem.Other) : base(m) { Kind = kind; }
    }

    public sealed class Change { public string Folder, From, To; public DateTime When; }

    public delegate void StepReport(int step, int of, string text);

    /// <summary>Where the engine looks. Tests replace these with a sandbox.</summary>
    public sealed class Config
    {
        // SHA3-256("allUsersGenericId"): the EA app uses this same folder name on every PC.
        public const string StoreFolder = "530c11479fe252fc5aabc24935b9776d4900eb3ba58fdc271e0d6229413ad40e";

        public RegistryHive Hive = RegistryHive.LocalMachine;
        public RegistryView[] Views = Environment.Is64BitOperatingSystem
            ? new[] { RegistryView.Registry32, RegistryView.Registry64 } : new[] { RegistryView.Registry32 };
        public string Software = "SOFTWARE";
        public string EaData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "EA Desktop");
        public string Backups = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ElectronicTools");
        public string Settings = @"Software\ElectronicTools";   // in the current user's part of the registry
        public bool LockBackups = true;
        public UpdateConfig Updates = new UpdateConfig();
        public Func<IList<Game>, UserError> FindOpen = SystemState.FindOpen;   // null when the games and the EA app are closed
        public Action StopLauncher = SystemState.StopLauncher;
        public string Record { get { return Path.Combine(EaData, StoreFolder, "IS"); } }
    }

    public sealed class Engine
    {
        static readonly Regex LocaleRx = new Regex(@"\A[a-z]{2}_[A-Z]{2}\z");
        static readonly Regex IdRx = new Regex(@"\A[A-Za-z0-9_.\-]+\z");
        static readonly string[] SkipVendors = { "Classes", "Microsoft", "Policies", "WOW6432Node", "Clients", "Origin Games" };
        readonly Config cfg;
        public Engine(Config c) { cfg = c; }

        // ---------- settings ----------

        /// <summary>What the user chose. SeenVersion: the last version whose news they have seen. Language: the app's own. AutoCheck: "no" turns
        /// the search for updates at the start off. LaterVersion: an update they don't want to be asked about again. UpdatedTo: the version an update has just installed. All are null at first.</summary>
        public string this[string setting]
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(cfg.Settings)) return k == null ? null : k.GetValue(setting) as string; }
            set
            {
                // Not worth an error: the app works without them.
                try { using (var k = Registry.CurrentUser.CreateSubKey(cfg.Settings)) k.SetValue(setting, value); }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
                catch (System.Security.SecurityException) { }
            }
        }

        /// <summary>The updater works with its own small set of outside things.</summary>
        public UpdateConfig Updates { get { return cfg.Updates; } }

        // ---------- discovery ----------

        public List<Game> FindGames()
        {
            var games = new Dictionary<string, Game>(StringComparer.OrdinalIgnoreCase);
            foreach (var view in cfg.Views)
                using (var hive = RegistryKey.OpenBaseKey(cfg.Hive, view))
                using (var software = hive.OpenSubKey(cfg.Software))
                {
                    if (software == null) continue;
                    foreach (var vendor in software.GetSubKeyNames())
                    {
                        if (SkipVendors.Contains(vendor, StringComparer.OrdinalIgnoreCase)) continue;
                        using (var vk = TryOpen(software, vendor))
                        {
                            if (vk == null) continue;
                            foreach (var title in vk.GetSubKeyNames())
                                using (var gk = TryOpen(vk, title))
                                    if (gk != null) AddGame(games, hive, view, gk, cfg.Software + "\\" + vendor + "\\" + title);
                        }
                    }
                }
            var found = games.Values.Where(g => g.Values.Count > 0 && g.Options.Count > 0).OrderBy(g => g.Name).ToList();
            AddDlcValue(found);
            return found;
        }

        // An add-on without a content ID is saved in "Origin Games" itself (Dead Space 3 Awakened does this).
        // Only the game it belongs to may change it: the one with the longest name that the add-on's name starts with.
        void AddDlcValue(List<Game> games)
        {
            foreach (var view in cfg.Views)
                using (var hive = RegistryKey.OpenBaseKey(cfg.Hive, view))
                using (var root = TryOpen(hive, cfg.Software + "\\Origin Games"))
                {
                    var dlc = root == null ? null : root.GetValue("DisplayName") as string;
                    if (string.IsNullOrWhiteSpace(dlc)) continue;
                    var owner = games.Where(g => Plain(dlc).StartsWith(Plain(g.Name) + " ", StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(g => g.Name.Length).FirstOrDefault();
                    if (owner != null) AddValue(owner, hive, view, cfg.Software + "\\Origin Games");
                }
        }

        static string Plain(string name) { return Regex.Replace(Regex.Replace(name, "[\u2122\u00AE\u00A9]", " "), @"\s+", " ").Trim(); }

        void AddGame(Dictionary<string, Game> games, RegistryKey hive, RegistryView view, RegistryKey key, string path)
        {
            var dir = key.GetValue("Install Dir") as string;
            if (string.IsNullOrWhiteSpace(dir)) return;
            try
            {
                dir = Path.GetFullPath(dir.Trim().Trim('"')).TrimEnd('\\');
                var manifest = Path.Combine(dir, "__Installer", "installerdata.xml");
                if (!File.Exists(manifest)) return;

                Game game;
                if (!games.TryGetValue(dir, out game))
                {
                    game = new Game { InstallDir = dir, Name = key.GetValue("DisplayName") as string ?? Path.GetFileName(dir) };
                    game.Options = ReadLocales(manifest, dir);
                    games[dir] = game;
                }
                AddValue(game, hive, view, path);
                foreach (var id in ReadContentIds(manifest)) AddValue(game, hive, view, cfg.Software + "\\Origin Games\\" + id);
            }
            catch (XmlException) { }
            catch (IOException) { }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (UnauthorizedAccessException) { }
        }

        static void AddValue(Game game, RegistryKey hive, RegistryView view, string path)
        {
            using (var k = TryOpen(hive, path))
            {
                var loc = k == null ? null : k.GetValue("Locale") as string;
                if (loc == null || !LocaleRx.IsMatch(loc)) return;   // only ever change values that already exist
                if (game.Values.Any(v => v.View == view && v.Path.Equals(path, StringComparison.OrdinalIgnoreCase))) return;
                game.Values.Add(new RegValue { View = view, Path = path, Locale = loc });
            }
        }

        static RegistryKey TryOpen(RegistryKey parent, string name)
        {
            try { return parent.OpenSubKey(name); }
            catch (System.Security.SecurityException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (IOException) { return null; }
        }

        // ---------- manifest ----------

        static XmlDocument Load(string file)
        {
            var doc = new XmlDocument { XmlResolver = null };
            using (var r = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                doc.Load(r);
            return doc;
        }

        static IEnumerable<string> ReadContentIds(string manifest)
        {
            return Load(manifest).SelectNodes("//*[local-name()='contentID']").Cast<XmlNode>()
                .Select(n => n.InnerText.Trim()).Where(s => IdRx.IsMatch(s)).Distinct().ToList();
        }

        public static List<LocaleOption> ReadLocales(string manifest, string dir)
        {
            var doc = Load(manifest);
            var result = new List<LocaleOption>();
            var infos = doc.SelectNodes("/*[local-name()='game']/*[local-name()='metadata']/*[local-name()='localeInfo']").Cast<XmlElement>()
                .Where(e => LocaleRx.IsMatch(e.GetAttribute("locale"))).ToList();
            if (infos.Count > 0)
            {
                // Old format: each language lists the files it does NOT use. A file that some language skips
                // but this one doesn't is needed by this one, so it has to be on disk.
                var skips = infos.GroupBy(e => e.GetAttribute("locale")).ToDictionary(g => g.Key,
                    g => new HashSet<string>(g.SelectMany(e => e.ChildNodes.Cast<XmlNode>()).Where(n => n.LocalName == "exclude")
                        .Select(n => n.InnerText.Trim()), StringComparer.OrdinalIgnoreCase));
                var all = new HashSet<string>(skips.Values.SelectMany(s => s), StringComparer.OrdinalIgnoreCase);
                foreach (var s in skips)
                {
                    var missing = all.Where(f => !s.Value.Contains(f) && IsGameData(f) && !OnDisk(dir, f)).OrderBy(f => f).ToList();
                    result.Add(new LocaleOption { Code = s.Key, MissingFiles = missing, State = missing.Count > 0 ? LangState.Missing : LangState.Ready });
                }
            }
            else
            {
                // Newer format (DiPManifest): each language may list extra files that only it uses. If those are absent it can't work.
                // If not, it still only "might": these games can refuse a language that the player's copy doesn't include.
                var extra = doc.SelectNodes("//*[local-name()='localeFilters']/*[local-name()='includes']").Cast<XmlElement>()
                    .ToLookup(e => e.GetAttribute("locale"), e => e.ChildNodes.Cast<XmlNode>().Where(n => n.LocalName == "include").Select(n => n.InnerText.Trim()));
                var codes = doc.SelectNodes("//*[local-name()='installMetaData']/*[local-name()='locales']").Cast<XmlNode>()
                    .SelectMany(n => n.InnerText.Split(',', ';', ' ')).Select(s => s.Trim()).Where(s => LocaleRx.IsMatch(s)).ToList();
                if (codes.Count == 0)
                    codes = doc.SelectNodes("//*[local-name()='gameTitle']").Cast<XmlElement>()
                        .Select(e => e.GetAttribute("locale")).Where(s => LocaleRx.IsMatch(s)).ToList();
                foreach (var c in codes.Distinct())
                {
                    var missing = extra[c].SelectMany(f => f).Where(f => IsGameData(f) && !OnDisk(dir, f)).Distinct().OrderBy(f => f).ToList();
                    result.Add(new LocaleOption { Code = c, MissingFiles = missing, State = missing.Count > 0 ? LangState.Missing : LangState.Unknown });
                }
            }
            return result.OrderBy(o => o.State == LangState.Missing).ThenBy(o => o.Code).ToList();
        }

        // Licence texts, readmes and the Game Explorer DLL don't affect the language inside the game.
        static bool IsGameData(string f)
        {
            var p = f.TrimStart('/', '\\').Replace('\\', '/');
            return !(p.StartsWith("Support/", StringComparison.OrdinalIgnoreCase) || p.StartsWith("__Installer/", StringComparison.OrdinalIgnoreCase)
                || p.StartsWith("GDFBinary_", StringComparison.OrdinalIgnoreCase));
        }

        static bool OnDisk(string dir, string rel)
        {
            rel = rel.TrimStart('/', '\\').Replace('/', '\\');
            if (rel.Length == 0 || rel.Contains("..") || rel.Contains(":")) return false;
            try
            {
                if (rel.IndexOfAny(new[] { '*', '?' }) < 0)
                {
                    var full = Path.Combine(dir, rel);
                    return File.Exists(full) || Directory.Exists(full);
                }
                var cut = rel.LastIndexOf('\\');
                var parent = cut < 0 ? dir : Path.Combine(dir, rel.Substring(0, cut));
                return Directory.Exists(parent) && Directory.EnumerateFileSystemEntries(parent, rel.Substring(cut + 1)).Any();
            }
            catch (ArgumentException) { return false; }
            catch (IOException) { return false; }
        }

        // ---------- apply / undo ----------

        public UserError FindOpen(IList<Game> games) { return cfg.FindOpen(games); }

        void CheckClosed(IList<Game> games) { var open = cfg.FindOpen(games); if (open != null) throw open; }

        public void Apply(Game game, string locale, IList<Game> allGames, StepReport report = null)
        {
            report = report ?? delegate { };
            var opt = game.Options.FirstOrDefault(o => o.Code == locale);
            if (opt == null || !LocaleRx.IsMatch(locale)) throw new UserError(Words.Get("error.unlisted"));
            if (game.IsSetTo(locale)) throw new UserError(Words.Get("error.same"));
            if (opt.State == LangState.Missing) throw new UserError(Words.Get("error.missing"));
            if (!Directory.Exists(Path.GetDirectoryName(cfg.Record)))
                throw new UserError(Words.Get("error.nodata"));
            report(1, 5, Words.Get("step.check"));
            CheckClosed(allGames);
            report(2, 5, Words.Get("step.service"));
            cfg.StopLauncher();

            report(3, 5, Words.Get("step.backup"));
            var targets = game.Values;
            PrepareBackups();
            var folder = Path.Combine(cfg.Backups, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(folder);
            var saved = Path.Combine(folder, "IS");
            if (File.Exists(cfg.Record))
            {
                File.Copy(cfg.Record, saved);
                if (Hash(cfg.Record) != Hash(saved)) throw new UserError(Words.Get("error.backup"));
            }
            File.WriteAllLines(Path.Combine(folder, "changes.tsv"),
                targets.Select(t => string.Join("\t", t.View.ToString(), t.Path, t.Locale, locale)), Encoding.UTF8);

            var done = new List<RegValue>();
            try
            {
                report(4, 5, Words.Get("step.write"));
                foreach (var t in targets) { Write(t.View, t.Path, locale); done.Add(t); }
                report(5, 5, Words.Get("step.reset"));
                File.Delete(cfg.Record);   // the EA app rebuilds this on its next start, reading Locale from the registry
            }
            catch
            {
                foreach (var t in done) Write(t.View, t.Path, t.Locale);
                Directory.Delete(folder, true);
                throw;
            }
        }

        /// <summary>The change to this game that Undo would reverse, or null. Changes to games that are gone never match.</summary>
        public Change LatestChange(Game game)
        {
            if (game.Values.Count == 0 || !Directory.Exists(cfg.Backups)) return null;
            try
            {
                foreach (var folder in Directory.GetDirectories(cfg.Backups).OrderByDescending(d => d, StringComparer.Ordinal))
                {
                    var file = Path.Combine(folder, "changes.tsv");
                    if (!File.Exists(file)) continue;
                    var row = (File.ReadLines(file).FirstOrDefault() ?? "").Split('\t');
                    if (row.Length != 4 || row[2] == row[3] || !game.Values.Any(v => v.View.ToString() == row[0] && v.Path.Equals(row[1], StringComparison.OrdinalIgnoreCase))) continue;
                    // If the language is different now, something else (a repair or reinstall) already replaced our change.
                    return row[3] != game.RegistryLocale ? null : new Change { Folder = folder, From = row[2], To = row[3], When = File.GetLastWriteTime(file) };
                }
            }
            catch (UnauthorizedAccessException) { }
            return null;
        }

        // Puts the registry values back and lets the EA app rebuild its record from them, like Apply does. The saved copy of the
        // record isn't copied back: it doesn't know about games that were installed, updated or removed since then.
        public void Undo(Game game, IList<Game> allGames, StepReport report = null)
        {
            report = report ?? delegate { };
            PrepareBackups();
            var change = LatestChange(game);
            if (change == null) throw new UserError(Words.Get("error.nothing"));
            var log = Path.Combine(change.Folder, "changes.tsv");
            var rows = File.ReadAllLines(log).Select(l => l.Split('\t')).ToList();
            if (rows.Any(r => r.Length != 4 || !LocaleRx.IsMatch(r[2]) || !r[1].StartsWith(cfg.Software + "\\", StringComparison.Ordinal)))
                throw new UserError(Words.Get("error.damaged"));
            report(1, 4, Words.Get("step.check"));
            CheckClosed(allGames);
            report(2, 4, Words.Get("step.service"));
            cfg.StopLauncher();
            report(3, 4, Words.Get("step.restore"));
            foreach (var r in rows) Write((RegistryView)Enum.Parse(typeof(RegistryView), r[0]), r[1], r[2]);
            report(4, 4, Words.Get("step.reset"));
            File.Delete(cfg.Record);
            File.Move(log, Path.Combine(change.Folder, "undone.tsv"));
        }

        void Write(RegistryView view, string path, string locale)
        {
            using (var hive = RegistryKey.OpenBaseKey(cfg.Hive, view))
            using (var k = hive.OpenSubKey(path, true))
                if (k != null && k.GetValue("Locale") != null) k.SetValue("Locale", locale, RegistryValueKind.String);
        }

        static string Hash(string f)
        {
            using (var s = File.OpenRead(f))
            using (var h = SHA256.Create())
                return Convert.ToBase64String(h.ComputeHash(s));
        }

        static readonly SecurityIdentifier Admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), System = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);

        /// <summary>For a new folder that only administrators and Windows itself can open.</summary>
        public static DirectorySecurity AdminsOnly()
        {
            var sec = new DirectorySecurity();
            sec.SetOwner(Admins);
            sec.SetAccessRuleProtection(true, false);
            foreach (var sid in new[] { Admins, System })
                sec.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            return sec;
        }

        // We run as admin and any user can create folders in ProgramData, so only trust a backup folder that administrators own.
        void PrepareBackups()
        {
            if (!cfg.LockBackups) { Directory.CreateDirectory(cfg.Backups); return; }
            Directory.CreateDirectory(cfg.Backups, AdminsOnly());
            var sec = Directory.GetAccessControl(cfg.Backups, AccessControlSections.Owner | AccessControlSections.Access);
            var owner = sec.GetOwner(typeof(SecurityIdentifier));
            if ((File.GetAttributes(cfg.Backups) & FileAttributes.ReparsePoint) != 0 || !(owner.Equals(Admins) || owner.Equals(System)))
                throw new UserError(Words.Get("error.folder", cfg.Backups));
            // Whoever opened the folder in Explorer got lasting access to it. Take that back, but keep the backups: Undo needs them.
            if (!OnlyAdmins(sec)) Directory.SetAccessControl(cfg.Backups, AdminsOnly());
        }

        public static bool OnlyAdmins(DirectorySecurity sec)
        {
            return sec.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>()
                .All(r => r.AccessControlType == AccessControlType.Deny || r.IdentityReference.Equals(Admins) || r.IdentityReference.Equals(System));
        }
    }

    static class SystemState
    {
        const string Service = "EABackgroundService";
        static readonly string[] Helpers = { "EABackgroundService", "EACefSubProcess", "EALocalHostSvc", "EALauncher", "EALaunchHelper" };

        // The window calls this every second or so, so it avoids Process.MainModule (slow, and throws for protected processes).
        public static UserError FindOpen(IList<Game> games)
        {
            var eaOpen = false;
            foreach (var p in Process.GetProcesses())
                using (p)
                {
                    if (p.ProcessName.Equals("EADesktop", StringComparison.OrdinalIgnoreCase)) eaOpen = true;
                    var exe = ExePath(p.Id);
                    var g = exe == null ? null : games.FirstOrDefault(x => exe.StartsWith(x.InstallDir + "\\", StringComparison.OrdinalIgnoreCase));
                    if (g != null) return new UserError(Words.Get("error.game", g.Name), Problem.GameOpen) { What = g.Name };
                }
            return eaOpen ? new UserError(Words.Get("error.ea"), Problem.EaOpen) : null;
        }

        static string ExePath(int pid)
        {
            var h = OpenProcess(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                var len = sb.Capacity;
                return QueryFullProcessImageName(h, 0, sb, ref len) ? sb.ToString() : null;
            }
            finally { CloseHandle(h); }
        }

        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);

        public static void StopLauncher()
        {
            try
            {
                using (var s = new ServiceController(Service))
                    if (s.Status != ServiceControllerStatus.Stopped)
                    {
                        if (s.Status != ServiceControllerStatus.StopPending) s.Stop();
                        s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                    }
            }
            catch (InvalidOperationException) { throw new UserError(Words.Get("error.service")); }
            catch (System.ServiceProcess.TimeoutException) { throw new UserError(Words.Get("error.stuck")); }

            for (var i = 0; i < 20; i++)
            {
                var left = Helpers.SelectMany(n => Process.GetProcessesByName(n)).ToList();
                if (left.Count == 0) return;
                foreach (var p in left)
                {
                    try { p.Kill(); }
                    catch (InvalidOperationException) { }
                    catch (System.ComponentModel.Win32Exception) { }
                }
                Thread.Sleep(500);
            }
            throw new UserError(Words.Get("error.close"));
        }
    }
}
