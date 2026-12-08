// All the longer texts in the app, and everything about language names and flags.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElectronicTools
{
    public static class Content
    {
        /// <summary>Title and text of each step. The pictures are the scenes Step1 to Step5.</summary>
        public static readonly string[][] Steps =
        {
            new[] { "Close your game", "Save first, then quit the game. If the EA app is downloading something, let it finish." },
            new[] { "Exit the EA app", "Open the menu in the top-left corner and choose Exit at the bottom. Closing the window isn't enough." },
            new[] { "Check next to the clock", "Click the small arrow. If the EA icon is still there, right-click it and choose Exit." },
            new[] { "Change the language", "Open ElectronicTools. Windows asks for permission: if it isn't your PC, ask the owner first. Then pick your game and language and click Change language." },
            new[] { "Press Play in the EA app", "If it says Download, or the game says you aren't entitled to this language, stop. Exit the EA app again and click Undo last change." }
        };

        /// <summary>Scene, title and text of each first-start slide.</summary>
        public static readonly string[][] Intro =
        {
            new[] { "Welcome", "Welcome to ElectronicTools", "Small, free tools for your EA games. A fan project, not made by EA." },
            new[] { "Step4", "Change your game's language", "Pick a game and a language, and the tool does the rest. It's made for games that the EA app gives you in one language only." },
            new[] { "Limits", "What it can't do", "It can't download a language or add one to your copy of the game. Each language shows whether it's ready, and some games still refuse." },
            new[] { "Undo", "You can undo it", "Undo last change brings the old language back. Your saves and game files stay as they are." }
        };

        /// <summary>What each status means, and what to do about it.</summary>
        public static readonly string[][] Statuses =
        {
            new[] { "Ready", "The files are on your PC, so you can switch. Some games still check that your copy includes the language." },
            new[] { "Might work", "This is a newer game, and the tool can't check your copy. Try it. If the game refuses, click Undo last change. It stays on \"Might work\" even when it works." },
            new[] { "Not on this PC", "The language's files are missing. To get them, reinstall the game in the EA app and pick that language. If it isn't offered, your copy doesn't include it: ask EA support or the shop." }
        };

        /// <summary>Questions and answers for the language tool. Each tool gets its own list.</summary>
        public static readonly string[][] LanguageFaq =
        {
            new[] { "The game says I'm \"not entitled\" to this language", "Your copy of the game doesn't include that language, and this tool can't change that. Exit the EA app, pick the game here and click Undo last change. Then ask EA support, or the shop you bought it from, whether they can add it." },
            new[] { "The EA app says Download instead of Play", "Don't click Download. Exit the EA app, pick the game here and click Undo last change." },
            new[] { "My language says \"Not on this PC\"", "Its files aren't installed, and this tool can't download them. Reinstall the game in the EA app and pick that language. If it isn't offered, your copy doesn't include it." },
            new[] { "The game still starts in the old language", "Make sure you exited the EA app, not just closed its window. If the right language is already marked Current, change to another one and then straight back. Repairing, updating or reinstalling a game can also change it back." },
            new[] { "My game isn't in the list", "The tool only finds games that were installed with the EA app and that save their language in Windows. Let the installation finish, then close this app and open it again." },
            new[] { "\"The EA background service didn't stop\"", "Restart your PC and try again before you open the EA app." },
            new[] { "Windows warns me about this app", "It isn't signed, so Windows can't tell who made it. Only use a copy from the original page, and leave your antivirus on. If it isn't your PC, ask the owner first." }
        };

        /// <summary>One version in CHANGELOG.md.</summary>
        public sealed class Release
        {
            public string Version, Date;
            public readonly List<string> Changes = new List<string>();
        }

        public static List<Release> ReadChangelog(TextReader file)
        {
            var list = new List<Release>();
            string line;
            while ((line = file.ReadLine()) != null)
            {
                var head = Regex.Match(line, @"^## (\S+) - (.+?)\s*$");
                if (head.Success) list.Add(new Release { Version = head.Groups[1].Value, Date = head.Groups[2].Value });
                else if (line.StartsWith("- ", StringComparison.Ordinal) && list.Count > 0) list[list.Count - 1].Changes.Add(line.Substring(2).Trim());
            }
            return list;
        }
    }

    public static class Lang
    {
        static readonly Dictionary<string, string> Hellos = new Dictionary<string, string>
        {
            { "en", "Hello" }, { "ru", "Привет" }, { "es", "¡Hola!" }, { "de", "Hallo" }, { "fr", "Bonjour" }, { "it", "Ciao" }, { "pl", "Cześć" },
            { "pt", "Olá" }, { "nl", "Hallo" }, { "cs", "Ahoj" }, { "sk", "Ahoj" }, { "hu", "Szia" }, { "uk", "Привіт" }, { "tr", "Merhaba" },
            { "sv", "Hej" }, { "da", "Hej" }, { "no", "Hei" }, { "nb", "Hei" }, { "fi", "Hei" }, { "el", "Γεια σου" }, { "ro", "Salut" },
            { "bg", "Здравей" }, { "ja", "こんにちは" }, { "ko", "안녕하세요" }, { "zh", "你好" }, { "th", "สวัสดี" }, { "ar", "مرحبا" }, { "he", "שלום" }
        };

        public static string Hello(string code)
        {
            string s;
            return Hellos.TryGetValue(code.Substring(0, 2), out s) ? s : Name(code, false);
        }

        /// <summary>The language's own name for itself, with the country only if asked for.</summary>
        public static string Name(string code, bool country)
        {
            try
            {
                var c = new CultureInfo(code.Replace('_', '-'));
                var n = (country || c.Parent.Name.Length == 0 ? c : c.Parent).NativeName;
                n = Regex.Replace(n, @",[^)]*\)", ")");   // "español (España, alfabetización internacional)"
                return c.TextInfo.ToUpper(n.Substring(0, 1)) + n.Substring(1);
            }
            catch (CultureNotFoundException) { return code; }
        }

        static readonly Dictionary<string, ImageSource> flags = new Dictionary<string, ImageSource>();

        /// <summary>The flag of the country in a code like en_US, or null if we don't have it. Windows has no flag emojis, so these are pictures.</summary>
        public static ImageSource Flag(string code)
        {
            ImageSource flag;
            var country = code.Substring(3).ToLowerInvariant();
            if (flags.TryGetValue(country, out flag)) return flag;
            try { flag = new BitmapImage(new Uri("pack://application:,,,/flags/" + country + ".png")); }
            catch (IOException) { }
            return flags[country] = flag;
        }
    }

    /// <summary>The square language block: code plus flag.</summary>
    public sealed class Tile
    {
        public Tile(string code, bool active = false) { Short = code.Substring(0, 2).ToUpperInvariant(); Flag = Lang.Flag(code); Active = active; }
        public string Short { get; private set; }
        public ImageSource Flag { get; private set; }
        public bool Active { get; private set; }
    }
}
