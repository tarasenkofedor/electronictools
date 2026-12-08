// The app's own languages. Every text is in src/text/<code>.txt; English is complete and steps in for anything that is missing.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;

namespace ElectronicTools
{
    public static class Words
    {
        /// <summary>The languages of the app, with the country whose flag stands for them.</summary>
        public static readonly string[] Languages = { "en_US", "ru_RU", "uk_UA", "pl_PL", "de_DE", "fr_FR", "es_ES", "it_IT", "pt_BR", "tr_TR" };

        static readonly Dictionary<string, string> english = Load("en");
        static volatile Dictionary<string, string> now = english;

        /// <summary>The chosen language, for example "pl_PL".</summary>
        public static string Language { get; private set; }

        /// <summary>For dates and capital letters (Turkish has its own i).</summary>
        public static CultureInfo Culture { get; private set; }

        static Words() { Use("en_US"); }

        public static Dictionary<string, string> Load(string code)
        {
            var words = new Dictionary<string, string>();
            using (var file = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("text/" + code + ".txt")))
                for (var line = file.ReadLine(); line != null; line = file.ReadLine())
                {
                    var at = line.StartsWith("#", StringComparison.Ordinal) ? -1 : line.IndexOf(" = ", StringComparison.Ordinal);
                    if (at > 0) words.Add(line.Substring(0, at), line.Substring(at + 3).Replace("\\n", "\n"));
                }
            return words;
        }

        /// <summary>Switches the language. The texts in the XAML files follow by themselves through the resources "t.key".</summary>
        public static void Use(string language)
        {
            Language = Languages.Contains(language) ? language : "en_US";
            Culture = new CultureInfo(Language.Replace('_', '-'));
            now = Language == "en_US" ? english : Load(Language.Substring(0, 2));
            if (Application.Current != null) foreach (var key in english.Keys) Application.Current.Resources["t." + key] = Get(key);
        }

        public static string Get(string key, params object[] values)
        {
            string text;
            if (!now.TryGetValue(key, out text)) text = english[key];
            return values.Length == 0 ? text : string.Format(text, values);
        }

        /// <summary>The translated lines of one version on the What's new page, or null to show the English ones.</summary>
        public static string[] News(string version)
        {
            string text;
            return now != english && now.TryGetValue("news." + version, out text) ? text.Split('\n') : null;
        }

        /// <summary>The app language that fits this PC best.</summary>
        public static string Suggestion
        {
            get { return Languages.FirstOrDefault(l => l.StartsWith(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName + "_", StringComparison.Ordinal)) ?? "en_US"; }
        }
    }
}
