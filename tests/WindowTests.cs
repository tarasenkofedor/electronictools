// Clicks through the real window with a sandboxed engine, off-screen and without taking focus.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ElectronicTools;

static partial class Tests
{
    static Window win;
    static string shots;
    static string Own { get { return typeof(MainWindow).Assembly.GetName().Version.ToString(2); } }

    static T Get<T>(string n) where T : class { return (T)win.FindName(n); }
    static bool Seen(string n) { return Get<UIElement>(n).IsVisible; }
    static void Click(string n) { Get<Button>(n).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }
    static void Choose(string n) { Get<RadioButton>(n).IsChecked = true; }
    static string Title { get { return Get<UIElement>("Overlay").Visibility == Visibility.Visible ? Get<TextBlock>("CardTitle").Text : ""; } }

    static void Wait(int ms)
    {
        var f = new DispatcherFrame();
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        t.Tick += delegate { t.Stop(); f.Continue = false; };
        t.Start();
        Dispatcher.PushFrame(f);
    }

    static bool WaitFor(Func<bool> ok) { for (var i = 0; i < 100; i++) { if (ok()) return true; Wait(50); } return false; }

    static bool WaitLong(Func<bool> ok) { return WaitFor(ok) || WaitFor(ok); }

    static void Save(FrameworkElement v, string file)
    {
        var b = new RenderTargetBitmap((int)(v.ActualWidth + v.Margin.Left + v.Margin.Right), (int)(v.ActualHeight + v.Margin.Top + v.Margin.Bottom), 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        var p = new PngBitmapEncoder();
        p.Frames.Add(BitmapFrame.Create(b));
        using (var s = File.Create(file)) p.Save(s);
    }

    static byte[] Pixels(FrameworkElement e)
    {
        e.Measure(new Size(e.Width, e.Height));
        e.Arrange(new Rect(0, 0, e.Width, e.Height));
        e.UpdateLayout();
        var b = new RenderTargetBitmap((int)e.Width, (int)e.Height, 96, 96, PixelFormats.Pbgra32);
        b.Render(e);
        var p = new byte[b.PixelWidth * b.PixelHeight * 4];
        b.CopyPixels(p, b.PixelWidth * 4, 0);
        return p;
    }

    static void Shot(string name, int wait = 700) { if (shots != null) { Wait(wait); Save((FrameworkElement)win.Content, Path.Combine(shots, name + ".png")); } }

    static void TestWindow(Config cfg, string[] args)
    {
        var at = Array.IndexOf(args, "shots");
        if (at >= 0) { shots = args[at + 1]; Directory.CreateDirectory(shots); }
        new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        MakeGame("New Studio", "A Game With a Remarkably Long Name That Never Seems to End - Ultimate Anniversary Edition", "en_US",
            Dip.Replace("200", "400").Replace("</gameTitles>", string.Concat("en_GB es_ES es_MX de_DE it_IT pl_PL pt_BR cs_CZ zh_CN zh_TW ja_JP ko_KR ar_SA el_GR th_TH no_NO hr_HR".Split(' ')
                .Select(c => "<gameTitle locale='" + c + "'>x</gameTitle>")) + "</gameTitles>"));

        // The fake GitHub has nothing newer, until the update tests.
        var old = Compile("return 0;");
        cfg.Updates = UpdateSettings("window", old, Own + ".0.0");
        github.Pages["latest/download/update.txt"] = FakeGitHub.Page(Sign(Own, old));
        var engine = new Engine(cfg);
        var main = Open(engine);

        // First start: the language comes first, and only the first click counts
        Check("the first page asks for the language", Seen("Picker") && !Seen("Intro") && !Get<UIElement>("Body").IsEnabled && Get<ComboBox>("PickerBox").Items.Count == 10 && !Seen("PickerNext"));
        Shot("picker");
        OpenList(Get<ComboBox>("PickerBox"), "picker-list");
        Get<ComboBox>("PickerBox").SelectedIndex = 3;
        Check("the page changes to the chosen language and shows Next", Seen("PickerNext") && !Seen("PickerHint") && Words.Language == "pl_PL" && engine["Language"] == null);
        Shot("picker-chosen");
        Get<ComboBox>("PickerBox").SelectedIndex = 0;
        for (var i = 0; i < 20; i++) Click("PickerNext");
        Check("20 clicks on Next are one", engine["Language"] == "en_US" && Get<TextBlock>("IntroTitle").Text == Words.Get("intro.1") && WaitFor(() => !Seen("Picker")) && Get<UIElement>("Body").IsEnabled);
        Check("first start shows the intro over everything", Seen("Intro") && Seen("IntroSkip") && Grid.GetColumnSpan(Get<Grid>("Intro")) == 2);
        Shot("intro-1", 2800);
        for (var i = 2; i <= 5; i++) { Click("IntroNext"); Shot("intro-" + i, i == 2 ? 2400 : 2600); }
        Check("last slide says Start", System.Windows.Automation.AutomationProperties.GetName(Get<Button>("IntroNext")) == "Start");
        Click("IntroNext");
        var version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>().Version;
        Check("intro closes and is remembered", !Seen("Intro") && engine["SeenVersion"] != null);
        Check("changelog matches the program version", version.StartsWith(engine["SeenVersion"] + ".", StringComparison.Ordinal));
        Check("second start skips the intro", StartsWith(engine, engine["SeenVersion"], false, false));
        Check("an update shows a dot on What's new", StartsWith(engine, "1.1", false, true));

        Check("our font is really used", UsesOnest());
        Check("every flag is there", "us gb fr de es mx it ru pl jp tw cn br pt kr sa tr nl cz dk fi no se hu gr th ua ro bg sk il".Split(' ').All(c => Lang.Flag("xx_" + c.ToUpperInvariant()) != null));
        Check("a country without a flag is fine", Lang.Flag("hr_HR") == null);

        var games = Get<ComboBox>("GameBox");
        var langs = Get<ComboBox>("LangBox");
        Check("lists the games", games.Items.Count == 3);
        Shot("home-long");
        OpenList(langs, "list-long");
        if (shots != null) foreach (var code in "ja_JP ar_SA hr_HR".Split(' ')) { PickLang(langs, code); Shot("lang-" + code); }
        PickGame(games, "OldGame");
        Check("starts on the current language", Get<TextBlock>("Hello").Text == "Привет");
        Shot("home");
        if (shots != null) { Capture("real-window"); FrameRate(); }
        OpenList(langs, "list");
        if (shots != null)
        {
            var tip = (ToolTip)Get<Button>("HelpBtn").ToolTip;
            Click("HelpBtn");
            Wait(500);
            Save(tip, Path.Combine(shots, "tooltip.png"));
            tip.IsOpen = false;
        }
        Check("undo is off until something changed", !Get<Button>("UndoBtn").IsEnabled);
        PickLang(langs, "es_ES");
        Check("can't choose a language without its files", !Get<Button>("ApplyBtn").IsEnabled && Get<TextBlock>("Info").Text.Contains("es.viv"));
        Shot("missing");

        PickLang(langs, "ru_RU");
        Check("can't change a language to itself", !Get<Button>("ApplyBtn").IsEnabled);
        Check("only the current language has the label", langs.Items.Cast<LangItem>().Where(l => l.Current == Visibility.Visible).Select(l => l.Option.Code).SequenceEqual(new[] { "ru_RU" }));
        PickLang(langs, "en_US");
        Check("greets in the chosen language", Get<TextBlock>("Hello").Text == "Hello" && Get<Button>("ApplyBtn").IsEnabled);

        // Game open, then EA app open, then both closed: the pop-up follows along by itself.
        cfg.FindOpen = delegate { return new UserError("x", Problem.GameOpen) { What = "OldGame" }; };
        Click("ApplyBtn");
        Check("asks to close the game", WaitFor(() => Title == "Close your game first"));
        Shot("close-game", 1500);
        cfg.FindOpen = delegate { return new UserError("x", Problem.EaOpen); };
        Check("then asks to exit the EA app", WaitFor(() => Title == "Exit the EA app first"));
        Check("changes nothing while waiting", Loc(@"Old Studio\OldGame") == "ru_RU");
        Shot("exit-ea", 2700);
        Click("NoBtn");
        Check("cancel closes the pop-up", WaitFor(() => Title == ""));
        Click("ApplyBtn");
        WaitFor(() => Title == "Exit the EA app first");
        cfg.FindOpen = delegate { return null; };
        Check("carries on once it is closed", WaitFor(() => Title == "Change OldGame to English?"));
        win.UpdateLayout();
        Check("new question: game on top, no title, equal buttons", Seen("GameHead") && !Seen("CardTitle") && Math.Abs(Get<Button>("YesBtn").ActualWidth - Get<Button>("NoBtn").ActualWidth) < 1.5);
        Shot("question-new");
        main.SwitchQuestionDesign();
        win.UpdateLayout();
        Check("F2 shows the old question", !Seen("GameHead") && Seen("CardTitle"));
        Shot("question-old");
        main.SwitchQuestionDesign();

        cfg.StopLauncher = delegate { throw new UserError("The EA background service didn't stop. Restart your PC and try again.\n\nNothing was changed."); };
        Click("YesBtn");
        Check("shows an error", WaitFor(() => Title == "The language wasn't changed") && Loc(@"Old Studio\OldGame") == "ru_RU");
        Shot("error");

        var go = new ManualResetEvent(false);
        cfg.StopLauncher = delegate { go.WaitOne(); };
        Click("YesBtn");
        Check("shows progress", WaitFor(() => Get<TextBlock>("StepCount").Text == "2 of 5"));
        Shot("progress");
        win.Close();
        Check("can't be closed half-way", win.IsVisible);
        go.Set();
        Check("shows success", WaitFor(() => Title == "OldGame is set to English"));
        Check("and really changed it", Loc(@"Old Studio\OldGame") == "en_US" && !File.Exists(cfg.Record));
        Shot("success");
        Click("YesBtn");
        WaitFor(() => Title == "");

        PickGame(games, "NewGame");
        Check("undo is off for a game that wasn't changed", !Get<Button>("UndoBtn").IsEnabled);
        PickGame(games, "OldGame");
        Click("UndoBtn");
        Check("offers to go back", WaitFor(() => Title == "Set OldGame back to Русский?"));
        Shot("undo");
        Click("YesBtn");
        Check("undo works", WaitFor(() => Title == "OldGame is back to Русский") && Loc(@"Old Studio\OldGame") == "ru_RU" && !File.Exists(cfg.Record));
        Click("YesBtn");
        WaitFor(() => Title == "");

        // The exported videos depend on this: any moment, in any order, always gives the same picture.
        var scene = new Scene("Step2");
        var places = new List<string>();
        foreach (var t in new[] { 0.1, 1.4, 3.0, 1.4, 0.1 }) { scene.Seek(t); places.Add(Math.Round(scene.Pointer.X) + "," + Math.Round(scene.Pointer.Y)); Wait(40); }
        Check("animations can be frozen at any moment", string.Join(" ", places) == "330,260 112,62 212,286 112,62 330,260");

        // The moving logo must end as the real logo, so that the switch at the end is invisible. Only a few edge pixels may differ a little.
        var mark = (ImageSource)win.Resources["Mark"];
        var prism = new Prism((DrawingGroup)((DrawingImage)mark).Drawing) { Width = 256, Height = 256, Time = Prism.Done - 0.01 };
        byte[] real = Pixels(new Image { Source = mark, Width = 256, Height = 256 }), last = Pixels(prism);
        Check("the moving logo ends as the real logo", real.Any(p => p > 200) && real.Zip(last, (p, q) => Math.Abs(p - q)).Count(d => d > 90) < 60);
        if (shots != null)
        {
            var welcome = new Scene("Welcome", mark);
            var card = new Border { Width = 640, Height = 340, Background = (Brush)win.Resources["Side"], Child = welcome.View };
            for (var i = 0; i < 24; i++) { card.Measure(new Size(640, 340)); card.Arrange(new Rect(0, 0, 640, 340)); welcome.Seek(0.4 + i * 0.085); card.UpdateLayout(); Save(card, Path.Combine(shots, "morph-" + i.ToString("00") + ".png")); }
        }

        Choose("TabGuide");
        Check("guide tab opens", Seen("GuideView") && !Seen("PrevBtn") && !Seen("SwitchView"));
        for (var i = 1; i <= 5; i++) { Shot("guide-" + i, 2900); Click("NextBtn"); }
        Check("Done goes back to the tool", Seen("SwitchView") && !Seen("GuideView"));
        Choose("TabFaq");
        Wait(300);
        var first = ((Get<StackPanel>("Faq").Children[0] as Border).Child as StackPanel).Children;
        ((ToggleButton)first[0]).IsChecked = true;
        Wait(400);
        Check("FAQ opens an answer", Seen("FaqView") && ((FrameworkElement)first[1]).ActualHeight > 60 && Get<StackPanel>("Faq").Children.Count == Content.LanguageFaq);
        Shot("faq");
        ((ToggleButton)first[0]).IsChecked = false;
        Wait(400);
        Check("and closes it", ((FrameworkElement)first[1]).ActualHeight < 1);
        Choose("NavNews");
        Wait(300);
        Check("news lists every version", Seen("NewsPage") && !Seen("LanguagePage") && Get<StackPanel>("News").Children.Count >= 4);
        Shot("news");
        Choose("NavWelcome");
        Wait(300);
        Check("Welcome plays the intro next to the menu", Seen("Intro") && !Seen("NewsPage") && Grid.GetColumn(Get<Grid>("Intro")) == 1 && !Seen("IntroSkip"));
        Shot("welcome", 2800);
        Check("the slides turn by themselves", WaitLong(() => Get<TextBlock>("IntroTitle").Text == Words.Get("intro.2")));
        Click("IntroNext");
        Click("IntroSkip");
        Check("Back goes back", Get<TextBlock>("IntroTitle").Text == Words.Get("intro.2"));
        for (var i = 0; i < 4; i++) Click("IntroNext");
        Check("Start opens the language tool", Seen("LanguagePage") && !Seen("Intro") && Get<RadioButton>("NavLanguage").IsChecked == true);
        TestSettingsAndUpdates(cfg, engine, main, old);
        TestLanguages(engine);
        cfg.Software = Root + @"\Nothing";
        Choose("NavLanguage");
        Choose("TabSwitch");
        Click("RescanBtn");
        Check("handles a PC without games", Seen("Empty"));
        Shot("empty");
        win.Close();

        at = Array.IndexOf(args, "art");
        if (at >= 0) Art.Draw(args[at + 1], win);
    }

    /// <summary>Opens the app like a real start, but off-screen. Pop-ups take answers at once.</summary>
    static MainWindow Open(Engine engine)
    {
        SynchronizationContext.SetSynchronizationContext(null);   // like the real program, the constructor runs without one
        var main = new MainWindow(engine) { CardPause = 0, OpenAsUser = opened.Add };
        win = main.Win;
        Wait(300);
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        win.WindowStartupLocation = WindowStartupLocation.Manual;
        win.Left = win.Top = -8000;
        win.ShowActivated = win.ShowInTaskbar = false;
        win.Show();
        Wait(600);
        return main;
    }

    static readonly List<string> opened = new List<string>();   // what the app wanted to open in the browser or Explorer

    static void Toggle(string n) { var b = Get<CheckBox>(n); b.IsChecked = b.IsChecked != true; b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }

    static void TestSettingsAndUpdates(Config cfg, Engine engine, MainWindow main, byte[] old)
    {
        var first = win;
        byte[] exe = Compile("return a.Length == 1 && a[0] == \"--check\" ? 0 : 2; /* new */"), bad = Compile("return 1;");
        Func<string> state = () => Get<TextBlock>("UpdateTitle").Text;
        Action<Action<Stream>> answer = page => github.Pages["latest/download/update.txt"] = page;

        // About, and clicking like mad
        Choose("NavAbout");
        Check("About knows the result of the search at the start", WaitFor(() => Seen("AboutPage")) && state() == "You have the newest version" && Get<TextBlock>("AboutVersion").Text == "Version " + Own && github.Count > 0);
        Shot("about");
        answer(s => { Thread.Sleep(500); FakeGitHub.Page(Sign(Own, old))(s); });
        var before = github.Count;
        WaitLong(() => Get<Button>("CheckBtn").IsEnabled);
        for (var i = 0; i < 60; i++) { Click("CheckBtn"); if (i == 30) Wait(100); }
        Check("the button shows that it is looking, and is off meanwhile", state() == "Looking for a new version" && !Get<Button>("CheckBtn").IsEnabled);
        Shot("about-checking", 200);
        WaitFor(() => state() == "You have the newest version");
        for (var i = 0; i < 60; i++) Click("CheckBtn");
        Wait(300);
        Check("120 clicks are one request", github.Count == before + 1 && !Get<Button>("CheckBtn").IsEnabled);
        for (var i = 0; i < 40; i++) Click("GitHubBtn");
        Check("40 clicks open one page", WaitFor(() => opened.Count > 0) && opened.SequenceEqual(new[] { UpdateConfig.Project }));
        main.OpenAsUser = delegate { throw new System.ComponentModel.Win32Exception(5); };
        Wait(2100);
        Click("GitHubBtn");
        Check("shows the address if the browser can't be opened", WaitFor(() => Title == "The page didn't open") && Seen("LinkRow") && "https://" + Get<TextBox>("LinkText").Text == UpdateConfig.Project);
        var copied = "";   // the tests leave the real clipboard alone
        main.CopyText = t => copied = t;
        Click("CopyBtn");
        Check("the address can be copied, and a small message says so", copied == UpdateConfig.Project && Get<TextBlock>("ToastText").Text == "Copied" && WaitFor(() => Get<Border>("Toast").Opacity > 0.9));
        Shot("no-browser", 300);
        for (var i = 0; i < 30; i++) Click("CopyBtn");
        Check("30 more clicks leave one message, and it goes away", WaitFor(() => Get<Border>("Toast").Opacity > 0.9) && WaitFor(() => Get<Border>("Toast").Opacity == 0));
        main.CopyText = delegate { throw new System.Runtime.InteropServices.ExternalException(); };
        Click("CopyBtn");
        Check("a busy clipboard is explained", Get<TextBlock>("ToastText").Text == "Couldn't copy. Try again.");
        Click("NoBtn");
        WaitFor(() => Title == "");
        main.OpenAsUser = opened.Add;
        Check("after ten seconds it can be clicked again", WaitLong(() => Get<Button>("CheckBtn").IsEnabled));

        // Every message
        main.CheckPause = TimeSpan.FromMilliseconds(50);
        Action<string, Action<Stream>, string> says = (name, page, title) =>
        {
            answer(page);
            WaitLong(() => Get<Button>("CheckBtn").IsEnabled);
            Click("CheckBtn");
            Check("About says it: " + title, WaitFor(() => state() == title));
            Shot("about-" + name);
        };
        says("offline", s => { }, "No connection to GitHub");
        says("trouble", FakeGitHub.Status(503), "GitHub has a problem");
        says("missing", FakeGitHub.Status(404), "The update file isn't there");
        says("insecure", FakeGitHub.Status(407), "No secure connection");
        says("strange", FakeGitHub.Page("<html>Hotel Wi-Fi</html>"), "That wasn't the real update page");
        Check("a strange answer is never offered", !Seen("UpdateBtn") && !Seen("UpdateDot"));
        says("found", FakeGitHub.Page(Sign("99.1", exe)), "Version 99.1 is here");
        Check("a new version gets a dot and a button, but no pop-up after a click", Seen("UpdateBtn") && Seen("UpdateDot") && Title == "");

        // Settings
        // Links: the real way through the desktop, with a tiny program instead of a browser
        var place = Directory.CreateDirectory(Path.Combine(tmp, "öffne mich, bitte & jetzt")).FullName;
        File.WriteAllBytes(Path.Combine(place, "x.exe"), Compile("System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, \"opened.txt\"), \"yes\"); return 0;"));
        Desktop.Open(Path.Combine(place, "x.exe"));
        Check("the desktop opens what we ask for", WaitFor(() => File.Exists(Path.Combine(place, "opened.txt"))));
        Choose("NavSettings");
        Wait(300);
        Check("Settings shows the language and the switch", Seen("SettingsPage") && Get<ComboBox>("AppLangBox").Items.Count == 10 && Get<CheckBox>("AutoCheck").IsChecked == true);
        Shot("settings");
        Toggle("AutoCheck");
        before = github.Count;
        Open(engine);
        Check("with the switch off, the start asks nobody", github.Count == before && engine["AutoCheck"] == "no" && Get<CheckBox>("AutoCheck").IsChecked == false);
        Toggle("AutoCheck");
        win.Close();

        // The offer at the start
        main = Open(engine);
        Check("the start offers the new version", WaitFor(() => Title == "Version 99.1 is here"));
        Shot("offer");
        main.CardPause = 100000;
        Click("YesBtn");
        Click("NoBtn");
        Wait(100);
        Check("a pop-up ignores clicks that came too early", Title == "Version 99.1 is here");
        main.CardPause = 0;
        Click("NoBtn");
        Check("Later is remembered", WaitFor(() => Title == "") && engine["LaterVersion"] == "99.1" && Seen("UpdateDot"));
        win.Close();
        main = Open(engine);
        Wait(500);
        Check("and the next start doesn't ask again", Title == "" && Seen("UpdateDot"));

        // Installing it
        Func<bool> untouched = () => File.ReadAllBytes(cfg.Updates.Program).SequenceEqual(old) && Directory.GetFileSystemEntries(Path.GetDirectoryName(cfg.Updates.Program)).Length == 1;
        Action<Action<Stream>> file = page => github.Pages["download/v99.1/ElectronicTools.exe"] = page;
        Choose("NavAbout");
        file(s => Thread.Sleep(3000));
        before = github.Count;
        for (var i = 0; i < 30; i++) Click("UpdateBtn");
        Check("30 clicks are one download", WaitFor(() => Title == "Updating to version 99.1" && github.Count > before) && github.Count == before + 1);
        Shot("update-progress", 300);
        Click("NoBtn");
        Check("it can be cancelled", WaitFor(() => Title == "") && untouched());
        file(FakeGitHub.Page(exe, 500));
        Click("UpdateBtn");
        Check("a lost connection is explained, and nothing was changed", WaitFor(() => Title == "The update didn't work") && Get<TextBlock>("CardText").Text == Words.Get("install.offline") && untouched() && System.Windows.Automation.AutomationProperties.GetName(Get<Button>("YesBtn")) == "Try again");
        Shot("update-error");
        file(FakeGitHub.Status(500));
        Click("YesBtn");
        Check("trying again can fail again", WaitFor(() => github.Count == before + 3) && WaitFor(() => Title == "The update didn't work" && Get<TextBlock>("CardText").Text == Words.Get("update.trouble.text")) && untouched());
        Click("NoBtn");
        WaitFor(() => Title == "");
        answer(FakeGitHub.Page(Sign("99.1", bad)));
        main.CheckPause = TimeSpan.FromMilliseconds(50);
        WaitLong(() => Get<Button>("CheckBtn").IsEnabled);
        Click("CheckBtn");
        WaitFor(() => state() == "Version 99.1 is here" && Seen("UpdateBtn"));
        file(FakeGitHub.Page(bad));
        opened.Clear();
        Click("UpdateBtn");
        Check("a version that doesn't run here isn't installed", WaitFor(() => Title == "The update didn't work") && untouched() && Get<TextBlock>("CardText").Text == Words.Get("install.start"));
        Click("YesBtn");
        Check("and the page is offered instead", WaitFor(() => Title == "" && opened.Count > 0) && opened.SequenceEqual(new[] { UpdateConfig.Project + "/releases/latest" }));
        main.OpenAsUser = delegate { throw new InvalidOperationException(); };
        Click("UpdateBtn");
        WaitFor(() => Title == "The update didn't work");
        Click("YesBtn");
        WaitFor(() => Title == "The page didn't open");
        Wait(400);
        Check("a pop-up right after another one is really visible", Title == "The page didn't open" && Get<UIElement>("Overlay").Opacity > 0.95 && !Get<UIElement>("Body").IsHitTestVisible);
        Click("NoBtn");
        Wait(1);
        Click("CopyBtn");
        Check("a click on a closing pop-up does nothing", WaitFor(() => Title == ""));
        main.OpenAsUser = opened.Add;
        answer(FakeGitHub.Page(Sign("99.1", exe)));
        WaitLong(() => Get<Button>("CheckBtn").IsEnabled);
        Click("CheckBtn");
        Wait(1000);
        WaitFor(() => Seen("UpdateBtn"));
        file(FakeGitHub.Page(exe));
        opened.Clear();
        Click("UpdateBtn");
        Check("the update works", WaitFor(() => Title == "Version 99.1 is installed") && File.ReadAllBytes(cfg.Updates.Program).SequenceEqual(exe));
        Shot("update-done");
        Check("About knows it too", state() == "Version 99.1 is installed" && !Get<Button>("CheckBtn").IsEnabled && !Seen("UpdateBtn"));
        Check("then the app closes and opens again by itself", WaitFor(() => !win.IsVisible) && opened.SequenceEqual(new[] { cfg.Updates.Program }) && engine["UpdatedTo"] == "99.1");

        // The first start of the new version
        answer(FakeGitHub.Page(Sign(Own, old)));
        engine["UpdatedTo"] = Own;
        Open(engine);
        Check("the new version says hello, and cleans up", WaitFor(() => Title == "You now have version " + Own) && WaitFor(() => Directory.GetFileSystemEntries(Path.GetDirectoryName(cfg.Updates.Program)).Length == 1));
        Shot("updated");
        Click("YesBtn");
        Check("and shows what's new", WaitFor(() => Seen("NewsPage")) && engine["UpdatedTo"] == "");
        win.Close();
        win = first;
    }

    // ---------- the app's own languages ----------

    static void TestTexts()
    {
        var english = Words.Load("en");
        var releases = Content.ReadChangelog(new StreamReader(Path.Combine(root, "CHANGELOG.md")));
        var versions = releases.Select(r => r.Version).ToArray();
        Func<string, string> values = t => string.Join(" ", System.Text.RegularExpressions.Regex.Matches(t, @"\{[^}]*\}").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).Distinct().OrderBy(v => v, StringComparer.Ordinal));
        GlyphTypeface onest = new GlyphTypeface(new Uri(Path.GetFullPath(Path.Combine(root, @"src\fonts\Onest-Regular.ttf"))));
        foreach (var l in Words.Languages)
        {
            var words = Words.Load(l.Substring(0, 2));
            var wrong = english.Keys.Where(k => !words.ContainsKey(k) || words[k].Trim() == "" || values(words[k]) != values(english[k])).Concat(words.Keys.Where(k => !english.ContainsKey(k) && !versions.Contains(k.Replace("news.", "")))).ToList();
            if (l != "en_US") wrong.AddRange(releases.Where(r => !words.ContainsKey("news." + r.Version) || words["news." + r.Version].Split('\n').Length != r.Changes.Count).Select(r => "news." + r.Version));
            var letters = new string(string.Concat(words.Values.Select(t => t + t.ToUpper(new System.Globalization.CultureInfo(l.Replace('_', '-'))))).Distinct().Where(c => c >= ' ' && !onest.CharacterToGlyphMap.ContainsKey(c)).ToArray());
            Check("texts are complete: " + l + (wrong.Count + letters.Length == 0 ? "" : "  " + string.Join(", ", wrong) + " " + letters), wrong.Count + letters.Length == 0);
        }
    }

    /// <summary>Texts on the screen that don't fit: cut off, outside the window, or a button label that had to shrink a lot.</summary>
    static List<string> TooLong()
    {
        var found = new List<string>();
        var page = (FrameworkElement)win.Content;
        Action<DependencyObject, bool> walk = null;
        walk = (o, scrolls) =>
        {
            var e = o as UIElement;
            if (e != null && !e.IsVisible) return;
            var t = o as TextBlock;
            if (t != null && t.Text != "" && t.ActualWidth > 0)
            {
                var free = new TextBlock { Text = t.Text, FontFamily = t.FontFamily, FontSize = t.FontSize, FontWeight = t.FontWeight, TextWrapping = t.TextWrapping, LineHeight = t.LineHeight, LineStackingStrategy = t.LineStackingStrategy };
                free.Measure(new Size(t.TextWrapping == TextWrapping.NoWrap ? double.PositiveInfinity : t.ActualWidth + 0.5, double.PositiveInfinity));
                var box = t.TransformToAncestor(page).TransformBounds(new Rect(t.RenderSize));
                if (t.Name != "Hello" && (free.DesiredSize.Width > t.ActualWidth + 1.5 || free.DesiredSize.Height > t.ActualHeight + 1.5)) found.Add("cut off: " + t.Text);
                else if (!scrolls && (box.Left < 0 || box.Top < 0 || box.Right > page.ActualWidth + 1 || box.Bottom > page.ActualHeight - 8)) found.Add("outside: " + t.Text);
                else if (box.Height / t.ActualHeight < 0.75 && VisualTreeHelper.GetParent(t) is ContainerVisual) found.Add("tiny: " + t.Text);
            }
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) walk(VisualTreeHelper.GetChild(o, i), scrolls || o is ScrollViewer || o is Canvas);
        };
        win.UpdateLayout();
        walk(page, false);
        return found;
    }

    static void TestLanguages(Engine engine)
    {
        var box = Get<ComboBox>("AppLangBox");
        Choose("NavLanguage");
        Choose("TabSwitch");
        PickGame(Get<ComboBox>("GameBox"), "OldGame");
        PickLang(Get<ComboBox>("LangBox"), "en_US");
        foreach (var l in Words.Languages.Skip(1).Concat(Words.Languages.Take(1)))
        {
            var bad = new List<string>();
            Action<string, int> look = (name, wait) =>
            {
                Wait(shots == null ? 350 : wait);
                bad.AddRange(TooLong().Select(t => name + " " + t));
                if (shots != null) Save((FrameworkElement)win.Content, Path.Combine(shots, "lang-" + l.Substring(0, 2) + "-" + name + ".png"));
            };
            Choose("NavSettings");
            box.SelectedIndex = Array.IndexOf(Words.Languages, l);
            Check("switches to " + l + " at once, and keeps the choices", engine["Language"] == l && Get<RadioButton>("NavAbout").Content != null && ((GameItem)Get<ComboBox>("GameBox").SelectedItem).Name == "OldGame"
                && ((LangItem)Get<ComboBox>("LangBox").SelectedItem).Option.Code == "en_US" && Seen("SettingsPage") && (string)win.FindResource("t.nav.news") == Words.Load(l.Substring(0, 2))["nav.news"]);
            look("settings", 400);
            Choose("NavAbout");
            look("about", 400);
            Choose("NavNews");
            look("news", 400);
            Choose("NavWelcome");
            for (var i = 1; i <= 5; i++) { look("welcome" + i, 2600); if (Get<TextBlock>("IntroText").ActualHeight > 50) bad.Add("welcome" + i + " more than two lines"); if (i < 5) Click("IntroNext"); }
            Choose("NavLanguage");
            look("switch", 400);
            Click("ApplyBtn");
            WaitFor(() => Title != "");
            look("question", 500);
            Click("NoBtn");
            WaitFor(() => Title == "");
            Choose("TabFaq");
            look("faq", 400);
            Choose("TabGuide");
            Check("the guide starts with step 1: " + l, !Seen("PrevBtn"));
            for (var i = 1; i <= 5; i++) { look("guide" + i, 2900); Click("NextBtn"); }
            Check("everything fits: " + l + (bad.Count == 0 ? "" : "\n      " + string.Join("\n      ", bad.Distinct())), bad.Count == 0);
        }
    }

    static bool StartsWith(Engine engine, string seen, bool intro, bool dot)
    {
        var before = engine["SeenVersion"];
        engine["SeenVersion"] = seen;
        var w = new MainWindow(engine).Win;
        var ok = (((UIElement)w.FindName("Intro")).Visibility == Visibility.Visible) == intro && (((UIElement)w.FindName("NewsDot")).Visibility == Visibility.Visible) == dot;
        w.Close();
        engine["SeenVersion"] = before;
        return ok;
    }

    static void PickLang(ComboBox box, string code) { box.SelectedIndex = box.Items.Cast<LangItem>().ToList().FindIndex(l => l.Option.Code == code); }
    static void PickGame(ComboBox box, string name) { box.SelectedIndex = box.Items.Cast<GameItem>().ToList().FindIndex(g => g.Name == name); }

    static void OpenList(ComboBox box, string name)
    {
        if (shots == null) return;
        box.IsDropDownOpen = true;
        Wait(500);
        Save((FrameworkElement)((Popup)box.Template.FindName("PART_Popup", box)).Child, Path.Combine(shots, name + ".png"));
        box.IsDropDownOpen = false;
        Wait(100);
    }

    // What Windows itself draws for the window, frame and all.
    static void Capture(string name)
    {
        Wait(300);
        using (var b = new System.Drawing.Bitmap(960, 640))
        {
            using (var g = System.Drawing.Graphics.FromImage(b))
            {
                var dc = g.GetHdc();
                PrintWindow(new WindowInteropHelper(win).Handle, dc, 2);
                g.ReleaseHdc(dc);
            }
            b.Save(Path.Combine(shots, name + ".png"));
        }
    }

    static void FrameRate()
    {
        var times = new HashSet<TimeSpan>();
        EventHandler tick = (s, e) => times.Add(((RenderingEventArgs)e).RenderingTime);
        win.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0.99, 1, TimeSpan.FromSeconds(2)));
        CompositionTarget.Rendering += tick;
        Wait(2000);
        CompositionTarget.Rendering -= tick;
        Console.WriteLine("      about " + times.Count / 2 + " animation frames a second");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr w, IntPtr dc, int flags);

    // WPF silently falls back to another font, so check the file that the text really comes from.
    static bool UsesOnest()
    {
        GlyphTypeface g;
        return new Typeface(win.FontFamily, FontStyles.Normal, FontWeights.ExtraBold, FontStretches.Normal).TryGetGlyphTypeface(out g)
            && g.FontUri.ToString().EndsWith("onest-extrabold.ttf", StringComparison.OrdinalIgnoreCase);
    }
}
