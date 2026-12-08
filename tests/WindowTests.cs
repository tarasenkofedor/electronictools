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

        var engine = new Engine(cfg);
        var main = new MainWindow(engine);
        win = main.Win;
        Wait(300);   // like the real program, the constructor runs without a synchronization context
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        win.WindowStartupLocation = WindowStartupLocation.Manual;
        win.Left = win.Top = -8000;
        win.ShowActivated = win.ShowInTaskbar = false;
        win.Show();
        Wait(600);

        // First start
        Check("first start shows the intro over everything", Seen("Intro") && Seen("IntroSkip") && Grid.GetColumnSpan(Get<Grid>("Intro")) == 2);
        Shot("intro-1", 2800);
        for (var i = 2; i <= 4; i++) { Click("IntroNext"); Shot("intro-" + i, i == 2 ? 2400 : 2600); }
        Check("last slide says Start", System.Windows.Automation.AutomationProperties.GetName(Get<Button>("IntroNext")) == "Start");
        Click("IntroNext");
        var version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>().Version;
        Check("intro closes and is remembered", !Seen("Intro") && engine.SeenVersion != null);
        Check("changelog matches the program version", version.StartsWith(engine.SeenVersion + ".", StringComparison.Ordinal));
        Check("second start skips the intro", StartsWith(engine, engine.SeenVersion, false, false));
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
        cfg.FindOpen = delegate { return new UserError("OldGame is still running. Save and quit the game first.", Problem.GameOpen); };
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
        Check("FAQ opens an answer", Seen("FaqView") && ((FrameworkElement)first[1]).ActualHeight > 60 && Get<StackPanel>("Faq").Children.Count == Content.LanguageFaq.Length);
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
        Check("the slides turn by themselves", WaitLong(() => Get<TextBlock>("IntroTitle").Text == Content.Intro[1][1]));
        Click("IntroNext");
        Click("IntroSkip");
        Check("Back goes back", Get<TextBlock>("IntroTitle").Text == Content.Intro[1][1]);
        Click("IntroNext");
        Click("IntroNext");
        Click("IntroNext");
        Check("Start opens the language tool", Seen("LanguagePage") && !Seen("Intro") && Get<RadioButton>("NavLanguage").IsChecked == true);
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

    static bool StartsWith(Engine engine, string seen, bool intro, bool dot)
    {
        var before = engine.SeenVersion;
        engine.SeenVersion = seen;
        var w = new MainWindow(engine).Win;
        var ok = (((UIElement)w.FindName("Intro")).Visibility == Visibility.Visible) == intro && (((UIElement)w.FindName("NewsDot")).Visibility == Visibility.Visible) == dot;
        w.Close();
        engine.SeenVersion = before;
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
