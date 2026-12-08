// What the pages are made of, and everything about the names and flags of languages. The texts themselves are in src/text.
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
        /// <summary>The scene of each Welcome slide. Their texts are intro.1 and so on.</summary>
        public static readonly string[] Intro = { "Welcome", "Step4", "Limits", "Undo", "Open" };

        /// <summary>The number of steps (guide.1 ...) and of questions about the language tool (faq.1 ...). Each tool gets its own questions.</summary>
        public const int Steps = 5, LanguageFaq = 7;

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
