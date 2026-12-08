// Runs against a throwaway HKCU key and temp folder. Only reads (never changes) the real EA app setup.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using ElectronicTools;
using Microsoft.Win32;

static partial class Tests
{
    const string Root = @"Software\ElectronicToolsTest";
    static string tmp, root;   // root: the project folder
    static int failed;

    static void Check(string name, bool ok) { Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name); if (!ok) failed++; }
    static bool Throws(Action a) { try { a(); return false; } catch (Exception) { return true; } }
    static string Loc(string p) { using (var k = Registry.CurrentUser.OpenSubKey(Root + "\\" + p)) return k == null ? null : k.GetValue("Locale") as string; }
    static void SetLocale(string p, string l) { using (var k = Registry.CurrentUser.CreateSubKey(Root + "\\" + p)) k.SetValue("Locale", l); }

    static void SetName(string dlc) { using (var k = Registry.CurrentUser.CreateSubKey(Root + @"\Origin Games")) k.SetValue("DisplayName", dlc); }

    static void MakeGame(string vendor, string name, string locale, string xml, params string[] files)
    {
        var dir = Path.Combine(tmp, "games", name);
        Directory.CreateDirectory(Path.Combine(dir, "__Installer"));
        File.WriteAllText(Path.Combine(dir, "__Installer", "installerdata.xml"), xml);
        foreach (var f in files) File.WriteAllText(Path.Combine(dir, f), "x");
        using (var k = Registry.CurrentUser.CreateSubKey(Root + "\\" + vendor + "\\" + name))
        {
            k.SetValue("Install Dir", dir + "\\");
            if (locale != null) k.SetValue("Locale", locale);
        }
    }

    static void RemoveGame(string vendor, string name)
    {
        Registry.CurrentUser.DeleteSubKeyTree(Root + "\\" + vendor + "\\" + name);
        Directory.Delete(Path.Combine(tmp, "games", name), true);
    }

    const string Old = "<game manifestVersion='2.1'><contentIDs><contentID>100</contentID><contentID>..\\evil</contentID></contentIDs><metadata>"
        + "<localeInfo locale='en_US'><exclude>/GDFBinary_ru_RU.dll</exclude><exclude>/Support/ru.rtf</exclude><exclude>/es.viv</exclude></localeInfo>"
        + "<localeInfo locale='ru_RU'><exclude>/GDFBinary_en_US.dll</exclude><exclude>/Support/en.rtf</exclude><exclude>/es.viv</exclude></localeInfo>"
        + "<localeInfo locale='es_ES'><exclude>/GDFBinary_en_US.dll</exclude></localeInfo></metadata></game>";
    const string Dip = "<DiPManifest version='4.0'><contentIDs><contentID>200</contentID></contentIDs><gameTitles>"
        + "<gameTitle locale='en_US'>New</gameTitle><gameTitle locale='fr_FR'>New</gameTitle></gameTitles></DiPManifest>";

    [STAThread]
    static int Main(string[] args)
    {
        root = args[0];
        tmp = Path.Combine(Path.GetTempPath(), "electronictools-test-" + Guid.NewGuid().ToString("N"));
        Registry.CurrentUser.DeleteSubKeyTree(Root, false);
        try
        {
            MakeGame("Old Studio", "OldGame", "ru_RU", Old, "data.viv");
            MakeGame("New Studio", "NewGame", "en_US", Dip);
            MakeGame("New Studio", "NoLocale", null, Dip.Replace("200", "300"));
            MakeGame("New Studio", "BrokenXml", "en_US", "<game><oops");
            MakeGame("New Studio", "Dtd", "en_US", "<!DOCTYPE g [<!ENTITY x 'y'>]>" + Dip);
            SetLocale(@"Origin Games", "ru_RU");
            SetName("OldGame\u2122 Extra Pack");
            SetLocale(@"Origin Games\100", "ru_RU");
            SetLocale(@"Origin Games\200", "en_US");
            SetLocale("evil", "ru_RU");

            var cfg = new Config
            {
                Hive = RegistryHive.CurrentUser, Views = new[] { RegistryView.Default }, Software = Root,
                EaData = Path.Combine(tmp, "EA Desktop"), Backups = Path.Combine(tmp, "backups"), LockBackups = false,
                Settings = Root + @"\Settings",
                FindOpen = delegate { return null; }, StopLauncher = delegate { }
            };
            Directory.CreateDirectory(Path.GetDirectoryName(cfg.Record));
            File.WriteAllText(cfg.Record, "original");
            var e = new Engine(cfg);
            var games = e.FindGames();
            Check("finds only supported games", games.Count == 2 && games.Any(g => g.Name == "OldGame") && games.Any(g => g.Name == "NewGame"));
            var old = games.First(g => g.Name == "OldGame");
            var es = old.Options.First(o => o.Code == "es_ES");
            Check("language with shared files is ready", old.Options.First(o => o.Code == "en_US").State == LangState.Ready);
            Check("language with absent files is missing", es.State == LangState.Missing && es.MissingFiles.SequenceEqual(new[] { "/es.viv" }));
            Check("new manifest format is 'unknown'", games.First(g => g.Name == "NewGame").Options.All(o => o.State == LangState.Unknown));
            MakeGame("New Studio", "Filtered", "fr_FR", Dip.Replace("200", "500").Replace("</DiPManifest>", "<installMetaData><locales>en_US,fr_FR,de_DE</locales><localeFilters>"
                + "<includes locale='en_US'><include>/Support/en.rtf</include></includes><includes locale='fr_FR'><include>/fr.cas</include></includes>"
                + "<includes locale='de_DE'><include>/Support/de.rtf</include><include>/de.cas</include></includes></localeFilters></installMetaData></DiPManifest>"), "fr.cas");
            Check("new manifest format: absent files are noticed", string.Join(" ", e.FindGames().First(g => g.Name == "Filtered").Options.Select(o => o.Code + "=" + o.State))
                == "en_US=Unknown fr_FR=Unknown de_DE=Missing");
            RemoveGame("New Studio", "Filtered");
            Check("refuses missing language", Throws(delegate { e.Apply(old, "es_ES", games); }));
            Check("refuses the language it already has", Throws(delegate { e.Apply(old, "ru_RU", games); }) && File.Exists(cfg.Record));
            Check("refuses unlisted language", Throws(delegate { e.Apply(old, "pl_PL", games); }));

            cfg.FindOpen = delegate { return new UserError("running"); };
            Check("changes nothing while something is running", Throws(delegate { e.Apply(old, "en_US", games); })
                && Loc(@"Old Studio\OldGame") == "ru_RU" && File.Exists(cfg.Record));
            cfg.FindOpen = delegate { return null; };

            using (File.Open(cfg.Record, FileMode.Open, FileAccess.Read, FileShare.Read))
                Check("rolls back if the record is locked", Throws(delegate { e.Apply(old, "en_US", games); }) && Loc(@"Old Studio\OldGame") == "ru_RU"
                    && Loc(@"Origin Games\100") == "ru_RU" && Loc("Origin Games") == "ru_RU" && File.Exists(cfg.Record) && Directory.GetDirectories(cfg.Backups).Length == 0);

            var steps = new List<int>();
            e.Apply(old, "en_US", games, (i, of, text) => steps.Add(i * 10 + of));
            Check("reports every step in order", steps.SequenceEqual(new[] { 15, 25, 35, 45, 55 }));
            Check("sets all three values", Loc(@"Old Studio\OldGame") == "en_US" && Loc(@"Origin Games\100") == "en_US" && Loc("Origin Games") == "en_US");
            Check("removes the record", !File.Exists(cfg.Record));
            Check("ignores a malicious content ID", Loc("evil") == "ru_RU");
            Check("never adds a Locale value", Loc(@"New Studio\NoLocale") == null);

            // Undo belongs to one game, and lets the EA app rebuild its record.
            Func<string, Game> scan = n => { games = e.FindGames(); return games.First(g => g.Name == n); };
            Func<string, bool> canUndo = n => e.LatestChange(scan(n)) != null;
            File.WriteAllText(cfg.Record, "rebuilt");
            var last = e.LatestChange(scan("OldGame"));
            Check("knows what undo will do", last.From == "ru_RU" && last.To == "en_US" && (DateTime.Now - last.When).TotalMinutes < 1);
            Check("doesn't offer it for another game", !canUndo("NewGame"));
            e.Undo(scan("OldGame"), games);
            Check("undo restores everything", Loc(@"Old Studio\OldGame") == "ru_RU" && Loc(@"Origin Games\100") == "ru_RU" && Loc("Origin Games") == "ru_RU");
            Check("undo makes the EA app rebuild its record", !File.Exists(cfg.Record));
            Check("second undo has nothing to do", !canUndo("OldGame") && Throws(delegate { e.Undo(scan("OldGame"), games); }));

            e.Apply(scan("OldGame"), "en_US", games);
            System.Threading.Thread.Sleep(20);
            e.Apply(scan("NewGame"), "fr_FR", games);
            Check("leaves another game's add-on alone", Loc(@"Origin Games\200") == "fr_FR" && Loc("Origin Games") == "en_US");
            System.Threading.Thread.Sleep(20);
            e.Apply(scan("OldGame"), "ru_RU", games);
            e.Undo(scan("OldGame"), games);
            Check("undo takes back the newest change", Loc(@"Old Studio\OldGame") == "en_US");
            e.Undo(scan("OldGame"), games);
            Check("undo steps back through older changes", Loc(@"Old Studio\OldGame") == "ru_RU");
            Check("undo leaves the other game alone", Loc(@"New Studio\NewGame") == "fr_FR" && Loc(@"Origin Games\200") == "fr_FR" && canUndo("NewGame"));

            SetLocale(@"Origin Games\100", "en_US");
            e.Apply(scan("OldGame"), "ru_RU", games);
            Check("repairs values that don't match each other", Loc(@"Origin Games\100") == "ru_RU" && scan("OldGame").IsSetTo("ru_RU"));

            SetLocale(@"New Studio\NewGame", "en_US");
            Check("nothing to undo after a repair put the language back", !canUndo("NewGame"));
            SetLocale(@"New Studio\NewGame", "fr_FR");
            e.Undo(scan("NewGame"), games);
            Check("the other game can be undone later", Loc(@"New Studio\NewGame") == "en_US" && Loc(@"Origin Games\200") == "en_US");

            MakeGame("Old Studio", "Deleted", "ru_RU", Old.Replace(">100<", ">600<"), "data.viv");
            e.Apply(scan("Deleted"), "en_US", games);
            RemoveGame("Old Studio", "Deleted");
            Check("a deleted game's change is never offered", !canUndo("OldGame") && !canUndo("NewGame"));
            File.WriteAllText(cfg.Record, "original");

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var real = new Engine(new Config()).FindGames();
            Console.WriteLine("\nThis PC (read-only scan, " + sw.ElapsedMilliseconds + " ms):");
            foreach (var g in real)
            {
                Console.WriteLine("  " + g.Name + " | " + string.Join(", ", g.Options.Select(o => o.Code + "=" + o.State)));
                foreach (var v in g.Values) Console.WriteLine("    " + v.View + " " + v.Path + " = " + v.Locale);
            }
            Console.WriteLine("  running check (info only):");
            sw.Restart();
            var open = new Config().FindOpen(real);
            Console.WriteLine("      " + (open == null ? "nothing running" : open.Message) + " (" + sw.ElapsedMilliseconds + " ms)\n");

            TestUpdater();
            TestTexts();
            TestWindow(cfg, args);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(Root, false);
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        }
        Console.WriteLine(failed == 0 ? "\nAll tests passed" : "\n" + failed + " FAILED");
        return failed;
    }
}
