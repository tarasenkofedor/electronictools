// ElectronicTools - window logic. The look is in Window.xaml, the animated pictures in Scenes.*, the texts in src/text.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

[assembly: AssemblyTitle("ElectronicTools (unofficial)")]
[assembly: AssemblyProduct("ElectronicTools")]
[assembly: AssemblyDescription("Unofficial tools for games installed with the EA app. Not made by EA.")]
[assembly: AssemblyVersion("2.7.0.0")]
[assembly: AssemblyFileVersion("2.7.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.6.2")]   // turns on the modern WPF behaviour (screen scaling etc.)

namespace ElectronicTools
{
    public sealed class GameItem
    {
        public Game Game;
        public string Name { get; set; }
        public string Initial { get; set; }
        public string Now { get; set; }
        public ImageSource Icon { get; set; }
        public string Spoken { get { return Name + ", " + Now; } }
    }

    /// <summary>One language of the app itself.</summary>
    public sealed class AppLanguage
    {
        public AppLanguage(string code) { Code = code; Tile = new Tile(code); Name = Lang.Name(code, code == "pt_BR"); }
        public string Code { get; private set; }
        public Tile Tile { get; private set; }
        public string Name { get; private set; }
        public string Spoken { get { return Name; } }
    }

    public sealed class LangItem
    {
        public LocaleOption Option;
        public Tile Tile { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public Brush Dot { get; set; }
        public Visibility Current { get; set; }
        public double Dim { get { return Option.State == LangState.Missing ? 0.5 : 1; } }
        public string Spoken { get { return Name + (Current == Visibility.Visible ? ", " + Words.Get("current") + ", " : ", ") + Status; } }
    }

    public sealed class MainWindow
    {
        enum Look { Question, Offer, Waiting, Working, Success, Error }

        /// <summary>Everything a pop-up needs. From, To and Game are only for questions.</summary>
        sealed class Card
        {
            public Look Look;
            public string Title, Text, Link, Yes, No, From, To, Scene;
            public GameItem Game;
        }

        const double SlideWidth = 664;

        public readonly Window Win;
        readonly Engine engine;
        readonly Grid overlay, body, badge, intro;
        readonly StackPanel slides, dots, introDots, counts;
        readonly ComboBox gameBox, langBox;
        readonly TextBlock hello, sub, info, cardTitle, cardText, stepText, stepCount;
        readonly Button apply, undo, yes, no, prev, next, introNext, introSkip, help;
        readonly ProgressBar bar;
        readonly FrameworkElement languagePage, newsPage, settingsPage, aboutPage, picker, switchView, guideView, faqView;
        readonly ComboBox appLangBox;
        readonly DispatcherTimer watch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
        readonly DispatcherTimer autoplay = new DispatcherTimer();   // turns the slides on the Welcome page until someone clicks
        readonly List<Scene> guideScenes = new List<Scene>();
        readonly List<Content.Release> releases;
        List<Game> games = new List<Game>();
        TaskCompletionSource<bool> answer;
        Scene playing, cardScene, introScene;
        Card card;
        bool active, busy;          // active: a pop-up is open. busy: the engine is working, so the window must stay open.
        bool firstStart;            // the intro covers the whole window and has a Skip button
        bool classicQuestion;       // F2 in a question switches between the old and the new design
        bool picked;                // a language was chosen on the first page
        int slide, introSlide;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        long cardShown;             // when the current pop-up appeared
        public int CardPause = 300; // milliseconds in which a new pop-up ignores answers

        T Get<T>(string name) where T : class { return (T)Win.FindName(name); }

        static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

        public static object LoadXaml(string name)
        {
            using (var s = Resource(name))
                return XamlReader.Load(s, new ParserContext { BaseUri = new Uri("pack://application:,,,/") });
        }

        static bool Motion { get { return SystemParameters.ClientAreaAnimation; } }

        public MainWindow(Engine e)
        {
            engine = e;
            updater = new Updater(e.Updates);
            Words.Use(engine["Language"] ?? Words.Suggestion);
            var r = Application.Current.Resources;
            r["Fast"] = new Duration(TimeSpan.FromMilliseconds(Motion ? 130 : 0));
            r["Slow"] = new Duration(TimeSpan.FromMilliseconds(Motion ? 240 : 0));
            r["Loop"] = new Duration(Motion ? TimeSpan.FromSeconds(1.1) : TimeSpan.FromHours(9));
            Win = (Window)LoadXaml("Window.xaml");
            overlay = Get<Grid>("Overlay"); body = Get<Grid>("Body"); badge = Get<Grid>("Badge"); intro = Get<Grid>("Intro");
            slides = Get<StackPanel>("Slides"); dots = Get<StackPanel>("Dots"); introDots = Get<StackPanel>("IntroDots"); counts = Get<StackPanel>("Counts");
            gameBox = Get<ComboBox>("GameBox"); langBox = Get<ComboBox>("LangBox");
            hello = Get<TextBlock>("Hello"); sub = Get<TextBlock>("Sub"); info = Get<TextBlock>("Info");
            cardTitle = Get<TextBlock>("CardTitle"); cardText = Get<TextBlock>("CardText");
            stepText = Get<TextBlock>("StepText"); stepCount = Get<TextBlock>("StepCount");
            apply = Get<Button>("ApplyBtn"); undo = Get<Button>("UndoBtn"); yes = Get<Button>("YesBtn"); no = Get<Button>("NoBtn");
            prev = Get<Button>("PrevBtn"); next = Get<Button>("NextBtn"); bar = Get<ProgressBar>("Bar"); help = Get<Button>("HelpBtn");
            introNext = Get<Button>("IntroNext"); introSkip = Get<Button>("IntroSkip");
            languagePage = Get<FrameworkElement>("LanguagePage"); newsPage = Get<FrameworkElement>("NewsPage"); settingsPage = Get<FrameworkElement>("SettingsPage"); aboutPage = Get<FrameworkElement>("AboutPage");
            picker = Get<FrameworkElement>("Picker"); appLangBox = Get<ComboBox>("AppLangBox"); updateBtn = Get<Button>("UpdateBtn"); checkBtn = Get<Button>("CheckBtn");
            switchView = Get<FrameworkElement>("SwitchView"); guideView = Get<FrameworkElement>("GuideView"); faqView = Get<FrameworkElement>("FaqView");

            On(apply, 0, ChangeLanguage);
            On(undo, 0, UndoChange);
            On(yes, 0, delegate { Answer(true); });
            On(no, 0, delegate { Answer(false); });
            On(Get<Button>("RescanBtn"), 1000, delegate { Reload(null); });
            On(Get<Button>("MinBtn"), 0, delegate { Win.WindowState = WindowState.Minimized; });
            On(Get<Button>("CloseBtn"), 0, delegate { Win.Close(); });
            On(introNext, 0, delegate { autoplay.Stop(); if (introSlide + 1 < Content.Intro.Length) ShowIntro(introSlide + 1); else CloseIntro(); });
            On(introSkip, 0, delegate { autoplay.Stop(); if (firstStart) CloseIntro(); else ShowIntro(introSlide - 1); });
            On(prev, 0, delegate { GoTo(slide - 1); });
            On(next, 0, delegate { if (slide + 1 < Content.Steps) { GoTo(slide + 1); return; } Get<RadioButton>("TabSwitch").IsChecked = true; GoTo(0); });
            On(Get<Button>("IntroLink"), LinkPause, delegate { autoplay.Stop(); OpenPage(UpdateConfig.Project); });
            On(Get<Button>("GitHubBtn"), LinkPause, delegate { OpenPage(UpdateConfig.Project); });
            On(checkBtn, 0, delegate { CheckForUpdates(false); });
            On(updateBtn, 0, delegate { if (!active) InstallUpdate(); });
            On(Get<Button>("CopyBtn"), 0, CopyLink);
            Get<RadioButton>("NavWelcome").Checked += delegate { ShowPage(intro); OpenIntro(false); };
            Get<RadioButton>("NavLanguage").Checked += delegate { ShowPage(languagePage); };
            Get<RadioButton>("NavNews").Checked += delegate { ShowPage(newsPage); MarkNewsSeen(); };
            Get<RadioButton>("NavSettings").Checked += delegate { ShowPage(settingsPage); };
            Get<RadioButton>("NavAbout").Checked += delegate { ShowPage(aboutPage); };
            Get<RadioButton>("TabSwitch").Checked += delegate { ShowTab(switchView); };
            Get<RadioButton>("TabGuide").Checked += delegate { ShowTab(guideView); };
            Get<RadioButton>("TabFaq").Checked += delegate { ShowTab(faqView); };
            autoplay.Tick += delegate { if (Win.WindowState != WindowState.Minimized) ShowIntro(introSlide + 1); if (introSlide + 1 == Content.Intro.Length) autoplay.Stop(); };
            gameBox.SelectionChanged += delegate { ShowLanguages(); };
            langBox.SelectionChanged += delegate { ShowLanguage(); };
            Win.Closing += (s, a) => a.Cancel = busy;
            Win.Closed += delegate { watch.Stop(); autoplay.Stop(); checkPause.Stop(); closing.Cancel(); };
            Win.PreviewKeyDown += OnKey;
            Win.StateChanged += delegate { PlayGuide(); };
            Win.SourceInitialized += delegate
            {
                var round = 2;   // rounded corners on Windows 11; Windows 10 ignores this
                try { DwmSetWindowAttribute(new WindowInteropHelper(Win).Handle, 33, ref round, 4); } catch (DllNotFoundException) { }
            };
            watch.Tick += delegate { UpdateStatus(); };
            checkPause.Tick += delegate { checkPause.Stop(); ShowUpdateState(); };

            using (var log = new StreamReader(Resource("CHANGELOG.md"))) releases = Content.ReadChangelog(log);
            var appLanguages = Words.Languages.Select(l => new AppLanguage(l)).ToList();
            appLangBox.ItemsSource = appLanguages;
            appLangBox.SelectedIndex = Array.IndexOf(Words.Languages, Words.Language);
            appLangBox.SelectionChanged += delegate { var l = (AppLanguage)appLangBox.SelectedItem; if (l.Code != Words.Language) SetLanguage(l.Code); };
            var auto = Get<CheckBox>("AutoCheck");
            auto.IsChecked = engine["AutoCheck"] != "no";
            auto.Click += delegate { engine["AutoCheck"] = auto.IsChecked == true ? "yes" : "no"; };
            Get<TextBox>("AboutLink").Text = UpdateConfig.Project.Replace("https://", "");
            BuildHelp();
            Translate();
            var seen = engine["SeenVersion"];
            Get<UIElement>("NewsDot").Visibility = Visible(seen != null && seen != releases[0].Version);
            if (engine["Language"] == null) BuildPicker(appLanguages);
            else if (seen == null) OpenIntro(true);
            Win.Loaded += delegate { if (!Trial) Started(); };   // not earlier: "await" needs the running message loop to come back to this thread
        }

        void Started()
        {
            UpdateStatus();
            watch.Start();
            Task.Run(() => updater.CleanUp());
            if (engine["UpdatedTo"] == releases[0].Version) ShowUpdated();
            if (engine["AutoCheck"] != "no") CheckForUpdates(true);
        }

        // ---------- the app's own language ----------

        /// <summary>Fills in every text that isn't a resource in the XAML files.</summary>
        void Translate()
        {
            Label(apply, "change");
            Label(undo, "undo");
            Label(Get<Button>("RescanBtn"), "rescan");
            Label(Get<Button>("IntroLink"), "github");
            Label(Get<Button>("GitHubBtn"), "github");
            Label(updateBtn, "update.now");
            Label(checkBtn, "check");
            Get<TextBlock>("AboutVersion").Text = Words.Get("version", releases[0].Version);
            BuildGuide();
            BuildFaq(Get<StackPanel>("Faq"), "faq.", Content.LanguageFaq);
            BuildNews();
            FillHelp();
            ShowStatus();
            ShowUpdateState();
            var game = (GameItem)gameBox.SelectedItem;
            var lang = (LangItem)langBox.SelectedItem;
            Reload(game == null ? null : game.Game.InstallDir, lang == null ? null : lang.Option.Code);
        }

        void SetLanguage(string code)
        {
            engine["Language"] = code;
            ShowLanguage(code);
        }

        void ShowLanguage(string code)
        {
            Words.Use(code);
            appLangBox.SelectedIndex = Array.IndexOf(Words.Languages, code);
            Translate();
            Animate(body, UIElement.OpacityProperty, 0.2, 1, 260);
        }

        /// <summary>The first page of all. The page itself changes to the chosen language at once, and then shows Next.</summary>
        void BuildPicker(List<AppLanguage> languages)
        {
            var box = Get<ComboBox>("PickerBox");
            var go = Get<Button>("PickerNext");
            box.ItemsSource = languages;
            box.SelectionChanged += delegate
            {
                if (picked) return;
                ShowLanguage(((AppLanguage)box.SelectedItem).Code);
                Get<UIElement>("PickerHint").Visibility = Visibility.Collapsed;
                Label(go, "next");
                if (go.Visibility == Visibility.Visible) return;
                go.Visibility = Visibility.Visible;
                Animate(go, UIElement.OpacityProperty, 0, 1, 260);
            };
            On(go, 0, Pick);
            picker.Visibility = Visibility.Visible;
            body.IsEnabled = false;
            FocusLater(box);
        }

        void Pick()
        {
            if (picked) return;
            picked = true;
            body.IsEnabled = true;
            engine["Language"] = Words.Language;
            if (engine["SeenVersion"] == null) OpenIntro(true); else FocusLater(langBox);
            // It stays in front of the next page until it is gone, so the second click of a double-click can't hit anything there.
            var fade = new DoubleAnimation(1, 0, Ms(300));
            fade.Completed += delegate { picker.Visibility = Visibility.Collapsed; OfferUpdate(); };
            picker.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        // ---------- switching languages ----------

        void Reload(string dir, string keepLanguage = null)
        {
            games = engine.FindGames();
            gameBox.ItemsSource = games.Select(g => new GameItem
            {
                Game = g, Name = g.Name, Initial = g.Name.Substring(0, 1).ToUpper(), Now = Lang.Name(g.RegistryLocale, false), Icon = GameIcon(g.InstallDir)
            }).ToList();
            Get<UIElement>("HomeContent").Visibility = Visible(games.Count > 0);
            Get<UIElement>("Empty").Visibility = Visible(games.Count == 0);
            if (games.Count > 0) gameBox.SelectedIndex = Math.Max(0, games.FindIndex(g => g.InstallDir == dir));
            var keep = keepLanguage == null ? -1 : langBox.Items.Cast<LangItem>().ToList().FindIndex(l => l.Option.Code == keepLanguage);
            if (keep >= 0) langBox.SelectedIndex = keep;
        }

        void ShowLanguages()
        {
            var item = (GameItem)gameBox.SelectedItem;
            if (item == null) return;
            var options = item.Game.Options;
            undo.IsEnabled = engine.LatestChange(item.Game) != null;
            langBox.ItemsSource = options.Select(o => new LangItem
            {
                Option = o, Tile = new Tile(o.Code), Status = Words.Get(StatusKey(o.State)), Dot = StatusBrush(o.State), Current = Visible(o.Code == item.Game.RegistryLocale),
                Name = Lang.Name(o.Code, options.Count(x => x.Code.StartsWith(o.Code.Substring(0, 2), StringComparison.Ordinal)) > 1)
            }).ToList();
            counts.Children.Clear();
            foreach (var g in options.GroupBy(o => o.State).OrderBy(g => g.Key == LangState.Missing))
            {
                counts.Children.Add(Dot(StatusBrush(g.Key), new Thickness(18, 1, 8, 0)));
                counts.Children.Add(new TextBlock { Text = Words.Get(StatusKey(g.Key) + ".count", g.Count()), FontSize = 14, Foreground = Res("Muted") });
            }
            langBox.SelectedIndex = Math.Max(0, options.FindIndex(o => o.Code == item.Game.RegistryLocale));
        }

        void ShowLanguage()
        {
            var g = (GameItem)gameBox.SelectedItem;
            var l = (LangItem)langBox.SelectedItem;
            if (g == null || l == null) return;
            var text = Lang.Hello(l.Option.Code);
            if (hello.Text != text)
            {
                hello.Text = text;
                Animate(hello, UIElement.OpacityProperty, 0, 1, 260);
                Animate(hello.RenderTransform, TranslateTransform.YProperty, 18, 0, 320);
            }
            sub.Text = Words.Get("is.set", g.Name, g.Now);
            apply.IsEnabled = l.Option.State != LangState.Missing && !g.Game.IsSetTo(l.Option.Code);
            info.Text = l.Option.State == LangState.Missing
                    ? Words.Get("info.missing", string.Join(", ", l.Option.MissingFiles.Take(3).Select(f => f.TrimStart('/'))))
                : g.Game.IsSetTo(l.Option.Code) ? Words.Get("info.current")
                : l.Option.State == LangState.Unknown ? Words.Get("info.maybe")
                : Words.Get("info.ready");
        }

        static string StatusKey(LangState s) { return s == LangState.Ready ? "ready" : s == LangState.Unknown ? "maybe" : "missing"; }
        Brush StatusBrush(LangState s) { return Res(s == LangState.Ready ? "Green" : s == LangState.Unknown ? "Amber" : "Edge"); }
        Brush Res(string key) { return (Brush)Win.Resources[key]; }
        static Ellipse Dot(Brush fill, Thickness margin) { return new Ellipse { Width = 8, Height = 8, Fill = fill, Margin = margin, VerticalAlignment = VerticalAlignment.Center }; }

        bool looking;
        UserError open;   // what has to be closed first, or null
        async void UpdateStatus()
        {
            if (looking || busy || Win.WindowState == WindowState.Minimized) return;
            looking = true;
            var list = games;
            open = await Task.Run(() => engine.FindOpen(list));
            looking = false;
            ShowStatus();
        }

        void ShowStatus()
        {
            var game = open != null && open.Kind == Problem.GameOpen;
            Get<UIElement>("StatusTick").Visibility = Visible(open == null);
            Get<UIElement>("StatusWarn").Visibility = Visible(open != null);
            Get<TextBlock>("StatusTitle").Text = Words.Get(game ? "status.game" : open != null ? "status.open" : "status.closed");
            Get<TextBlock>("StatusText").Text = Words.Get(game ? "status.game.text" : open != null ? "status.open.text" : "status.closed.text");
        }

        async void ChangeLanguage()
        {
            if (active) return;
            var item = (GameItem)gameBox.SelectedItem;
            var g = item.Game;
            var l = (LangItem)langBox.SelectedItem;
            if (await WaitUntilClosed()
                && await Ask(new Card
                {
                    Look = Look.Question, Game = item, From = g.RegistryLocale, To = l.Option.Code, Yes = "change", No = "cancel",
                    Title = Words.Get("ask.change", g.Name, l.Name), Text = Words.Get("ask.change.text")
                })
                && await Work(Words.Get("work.change", l.Name), "fail.change", report => engine.Apply(g, l.Option.Code, games, report)))
            {
                Reload(g.InstallDir);
                await Ask(new Card
                {
                    Look = Look.Success, Title = Words.Get("good.change", g.Name, l.Name), Text = Words.Get("good.change.text"), Yes = "done"
                });
            }
            else Reload(g.InstallDir, l.Option.Code);
            HideCard();
        }

        async void UndoChange()
        {
            if (active) return;
            var item = (GameItem)gameBox.SelectedItem;
            var g = item.Game;
            var c = engine.LatestChange(g);
            if (c == null) { Reload(g.InstallDir); return; }
            var lang = ((LangItem)langBox.SelectedItem).Option.Code;
            var name = Lang.Name(c.From, false);
            if (await WaitUntilClosed()
                && await Ask(new Card
                {
                    Look = Look.Question, Game = item, From = c.To, To = c.From, Yes = "undo.short", No = "cancel", Title = Words.Get("ask.undo", g.Name, name),
                    Text = Words.Get("ask.undo.text", c.When.ToString(Words.Get("date.time"), Words.Culture))
                })
                && await Work(Words.Get("work.undo", name), "fail.undo", report => engine.Undo(g, games, report)))
            {
                Reload(g.InstallDir);
                await Ask(new Card { Look = Look.Success, Title = Words.Get("good.undo", g.Name, name), Text = Words.Get("good.undo.text"), Yes = "done" });
            }
            else Reload(g.InstallDir, lang);
            HideCard();
        }

        /// <summary>Shows how to close the game or the EA app, and carries on by itself once they are closed.</summary>
        async Task<bool> WaitUntilClosed()
        {
            active = true;
            Problem? shown = null;
            Task<bool> cancelled = null;
            while (true)
            {
                var open = await Task.Run(() => engine.FindOpen(games));
                if (cancelled != null && cancelled.IsCompleted) return false;
                if (open == null) return true;
                if (shown != open.Kind)
                {
                    shown = open.Kind;
                    cancelled = Ask(open.Kind == Problem.GameOpen
                        ? new Card { Look = Look.Waiting, Scene = "Step1", Title = Words.Get("wait.game"), Text = Words.Get("wait.game.text", open.What), No = "cancel" }
                        : new Card { Look = Look.Waiting, Scene = "Step2", Title = Words.Get("wait.ea"), Text = Words.Get("wait.ea.text"), No = "cancel" });
                }
                await Task.WhenAny(cancelled, Task.Delay(700));
            }
        }

        /// <summary>Runs the engine in the background. The bar follows its real steps, each shown long enough to read.</summary>
        async Task<bool> Work(string title, string failed, Action<StepReport> job)
        {
            while (true)
            {
                Show(new Card { Look = Look.Working, Title = title, Text = Words.Get("work.text") });
                bar.BeginAnimation(ProgressBar.ValueProperty, null);
                bar.Value = 0;
                stepText.Text = stepCount.Text = "";
                busy = true;
                Get<Button>("CloseBtn").IsEnabled = false;
                Exception error = null;
                var steps = new ConcurrentQueue<Action>();
                var task = Task.Run(() => job((i, of, text) => steps.Enqueue(delegate
                {
                    stepText.Text = text;
                    stepCount.Text = Words.Get("step.count", i, of);
                    Animate(bar, ProgressBar.ValueProperty, null, (double)i / of, 320);
                })));
                try
                {
                    while (!task.IsFaulted)
                    {
                        var finished = task.IsCompleted;
                        Action step;
                        if (steps.TryDequeue(out step)) { step(); await Task.Delay(380); }
                        else if (finished) break;
                        else await Task.Delay(30);
                    }
                    await task;
                }
                catch (Exception e) { error = e; }
                busy = false;
                Get<Button>("CloseBtn").IsEnabled = true;
                if (error == null) return true;

                var known = error as UserError;
                if (known != null && known.Kind != Problem.Other) { if (!await WaitUntilClosed()) return false; }
                else if (!await Ask(new Card { Look = Look.Error, Title = Words.Get(failed), Text = error.Message, Yes = "again", No = "close" })) return false;
            }
        }

        // ---------- updates ----------

        /// <summary>Set for a trial start ("--check"): the window opens once, changes nothing and looks for nothing.</summary>
        public static bool Trial;

        /// <summary>How long "Check for updates" stays off after a search.</summary>
        public TimeSpan CheckPause { set { checkPause.Interval = value; } }

        readonly Updater updater;
        readonly Button updateBtn, checkBtn;
        readonly DispatcherTimer checkPause = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        readonly CancellationTokenSource closing = new CancellationTokenSource();
        public Action<string> OpenAsUser = Desktop.Open, CopyText = Clipboard.SetText;
        const int ReadPause = 2500;   // milliseconds to read that the app closes and opens again
        Update update;              // a newer version, once we know one
        UpdateProblem? problem;     // why the last search failed
        DateTime? checkedAt;        // the last search that worked
        string installed;           // the version that is in place already, so this old one only has to close
        bool searching;

        async void CheckForUpdates(bool quiet)
        {
            if (searching || checkPause.IsEnabled || installed != null) return;
            searching = true;
            ShowUpdateState();
            var shown = Task.Delay(quiet ? 0 : 700);   // long enough to see that something happened
            try
            {
                installed = await Task.Run(() => updater.Installed());
                update = installed != null ? null : await Task.Run(() => updater.Check(closing.Token));
                problem = null;
                checkedAt = DateTime.Now;
            }
            catch (OperationCanceledException) { return; }   // the window is closing
            catch (Exception e) { problem = Kind(e, UpdateProblem.Trouble); }
            await shown;
            if (closing.IsCancellationRequested) return;
            searching = false;
            checkPause.Start();
            ShowUpdateState();
            if (quiet) OfferUpdate();
        }

        // Whatever goes wrong while updating, the app itself must keep working: a version that can't open can't be updated either.
        static UpdateProblem Kind(Exception e, UpdateProblem other)
        {
            var known = e as UpdateError;
            return known != null ? known.Kind : other;
        }

        void ShowUpdateState()
        {
            var state = installed != null ? "installed" : searching ? "checking" : problem != null ? problem.ToString().ToLowerInvariant() : update != null ? "found" : checkedAt != null ? "newest" : "never";
            Get<TextBlock>("UpdateTitle").Text = Words.Get("update." + state, installed ?? (update == null ? "" : update.Version));
            Get<TextBlock>("UpdateText").Text = Words.Get("update." + state + ".text", state == "found" ? releases[0].Version : checkedAt == null ? "" : checkedAt.Value.ToString("t", Words.Culture));
            checkBtn.IsEnabled = !searching && !checkPause.IsEnabled && installed == null;
            updateBtn.Visibility = Visible(update != null && !searching && installed == null);
            Get<UIElement>("UpdateDot").Visibility = Visible(update != null || installed != null);
            var good = state == "newest" || state == "installed";
            var glyph = Get<System.Windows.Shapes.Path>("UpdateGlyph");
            glyph.Visibility = Visible(!searching);
            var warn = !searching && installed == null && problem != null;
            glyph.StrokeThickness = warn ? 3.4 : 2.6;
            Get<UIElement>("UpdateRing").Visibility = Visible(warn);
            glyph.Stroke = Res(good ? "Green" : state == "found" ? "Blue" : state == "never" ? "Muted" : "Amber");
            glyph.Data = Geometry.Parse(good ? "M4,15.5 L12,23.5 L26,7.5" : state == "found" ? "M15,4 V24 M6,15.5 L15,24.5 L24,15.5" : state == "never" ? "M6,15 H24" : "M15,8.4 V15.6 M15,21.2 V21.3");
            var spin = Get<UIElement>("UpdateSpin");
            spin.Visibility = Visible(searching);
            spin.RenderTransform.BeginAnimation(RotateTransform.AngleProperty, searching && Motion ? new DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9)) { RepeatBehavior = RepeatBehavior.Forever } : null);
        }

        /// <summary>Asks once per new version, and only when nothing else is going on. About keeps showing it.</summary>
        async void OfferUpdate()
        {
            if (update == null || installed != null || active || picker.IsVisible || (firstStart && intro.IsVisible) || engine["LaterVersion"] == update.Version) return;
            if (await Ask(new Card { Look = Look.Offer, Title = Words.Get("update.found", update.Version), Text = Words.Get("offer.text", releases[0].Version), Yes = "update.now", No = "later" })) InstallUpdate();
            else
            {
                engine["LaterVersion"] = update.Version;
                HideCard();
            }
        }

        async void InstallUpdate()
        {
            var u = update;
            while (installed == null)
            {
                UpdateProblem failed;
                using (var stop = CancellationTokenSource.CreateLinkedTokenSource(closing.Token))
                {
                    try
                    {
                        var cancel = Ask(new Card { Look = Look.Working, Title = Words.Get("install", u.Version), Text = Words.Get("install.text"), No = "cancel" });
                        SetProgress("install.download", 0);
                        var token = stop.Token;
                        var download = Task.Run(delegate
                        {
                            if (updater.Installed() != null) return null;   // another open copy was faster
                            updater.CheckPlace();
                            return updater.Download(u, done => Win.Dispatcher.BeginInvoke(new Action(delegate { if (!busy && !token.IsCancellationRequested) SetProgress("install.download", 0.7 * done); })), token);
                        });
                        if (await Task.WhenAny(download, cancel) == cancel)
                        {
                            stop.Cancel();
                            try { await download; } catch (Exception) { }   // cancelled, so the result doesn't matter
                            break;
                        }
                        var data = await download;
                        busy = true;   // from here on nothing may interrupt it
                        no.IsEnabled = Get<Button>("CloseBtn").IsEnabled = false;
                        if (data != null)
                        {
                            SetProgress("install.try", 0.8);
                            await Task.Run(() => updater.Try(data));
                            SetProgress("install.replace", 0.95);
                            await Task.Run(() => updater.Replace(u, data));
                        }
                        installed = updater.Installed() ?? u.Version;
                        engine["UpdatedTo"] = installed;
                        continue;
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception e) { failed = Kind(e, UpdateProblem.Blocked); }
                    finally
                    {
                        busy = false;
                        no.IsEnabled = Get<Button>("CloseBtn").IsEnabled = true;
                    }
                }
                if ((installed = updater.Installed()) != null) break;   // another open copy did it in the meantime
                // Only problems on this PC lead to the download page. After a strange answer, nobody should be sent anywhere.
                var byHand = failed == UpdateProblem.Blocked || failed == UpdateProblem.Start;
                if (byHand) engine["LaterVersion"] = u.Version;   // don't ask again at every start
                var text = failed == UpdateProblem.Trouble || failed == UpdateProblem.Missing || failed == UpdateProblem.Insecure ? "update." + failed.ToString().ToLowerInvariant() + ".text"
                    : "install." + (failed == UpdateProblem.Strange ? UpdateProblem.Broken : failed).ToString().ToLowerInvariant();
                if (!await Ask(new Card { Look = Look.Error, Title = Words.Get("install.fail"), Text = Words.Get(text), Yes = byHand ? "page" : "again", No = "close" })) break;
                if (!byHand) continue;
                HideCard();
                OpenPage(UpdateConfig.Project + "/releases/latest");
                return;
            }
            ShowUpdateState();
            if (installed == null) { HideCard(); return; }
            Show(new Card { Look = Look.Success, Title = Words.Get("update.installed", installed), Text = Words.Get("install.done") });
            await Task.Delay(ReadPause);
            if (closing.IsCancellationRequested) return;
            // Not as administrator, so Windows asks for permission as always.
            if (!await Opened(engine.Updates.Program, true)) await Ask(new Card { Look = Look.Success, Title = Words.Get("update.installed", installed), Text = Words.Get("update.installed.text"), No = "close" });
            Win.Close();
        }

        void SetProgress(string key, double value)
        {
            stepText.Text = Words.Get(key);
            stepCount.Text = "";
            if (value > 0) Animate(bar, ProgressBar.ValueProperty, null, value, 250);
            else
            {
                bar.BeginAnimation(ProgressBar.ValueProperty, null);
                bar.Value = 0;
            }
        }

        /// <summary>The first start after an update.</summary>
        async void ShowUpdated()
        {
            engine["UpdatedTo"] = "";
            if (active || picker.IsVisible || intro.IsVisible) return;
            var news = await Ask(new Card { Look = Look.Success, Title = Words.Get("install.good", releases[0].Version), Text = Words.Get("install.good.text"), Yes = "see.news", No = "close" });
            HideCard();
            if (news) Get<RadioButton>("NavNews").IsChecked = true;
        }

        async void OpenPage(string address)
        {
            if (await Opened(address, false) || active) return;
            await Ask(new Card { Look = Look.Error, Title = Words.Get("link.fail"), Text = Words.Get("link.fail.text"), Link = address, No = "close" });
            HideCard();
        }

        /// <param name="slow">What to assume if Windows hasn't answered after five seconds. The window never waits longer, even if Explorer hangs.</param>
        async Task<bool> Opened(string target, bool slow)
        {
            var open = Task.Run(() => OpenAsUser(target));
            if (await Task.WhenAny(open, Task.Delay(5000)) != open) return slow;
            return open.Status == TaskStatus.RanToCompletion;   // whatever Windows had against it, the caller shows another way
        }

        void CopyLink()
        {
            if (card == null) return;   // the pop-up is just fading out
            try
            {
                CopyText(card.Link);
                ShowToast("copied", "#1F8F5F");
            }
            catch (System.Runtime.InteropServices.ExternalException) { ShowToast("copy.fail", "#B93A45"); }   // another program is using the clipboard
        }

        /// <summary>A small message at the bottom that goes away by itself. A new one takes the place of the old one.</summary>
        void ShowToast(string key, string colour)
        {
            var toast = Get<Border>("Toast");
            Get<TextBlock>("ToastText").Text = Words.Get(key);
            toast.Background = (Brush)new BrushConverter().ConvertFromInvariantString(colour);
            var fade = new DoubleAnimationUsingKeyFrames();
            foreach (var at in new[] { new[] { 0, 0.0 }, new[] { 150, 1.0 }, new[] { 1900, 1.0 }, new[] { 2200, 0.0 } }) fade.KeyFrames.Add(new LinearDoubleKeyFrame(at[1], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(at[0]))));
            toast.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        // ---------- pop-up card ----------

        Task<bool> Ask(Card c)
        {
            answer = new TaskCompletionSource<bool>();
            Show(c);
            return answer.Task;
        }

        // A new pop-up ignores the first moment, so a double-click on one can't answer the next.
        void Answer(bool value) { if (answer != null && clock.ElapsedMilliseconds - cardShown >= CardPause) answer.TrySetResult(value); }

        void Show(Card c)
        {
            active = true;
            if (card != c) cardShown = clock.ElapsedMilliseconds;
            card = c;
            var question = c.Look == Look.Question;
            var fresh = question && !classicQuestion;   // new design: game on top, everything centred, no title

            cardTitle.Text = c.Title;
            cardTitle.Visibility = Visible(!fresh);
            cardText.Text = c.Text;
            Get<UIElement>("LinkRow").Visibility = Visible(c.Link != null);
            Get<TextBox>("LinkText").Text = (c.Link ?? "").Replace("https://", "");
            cardText.TextAlignment = fresh ? TextAlignment.Center : TextAlignment.Left;

            Get<UIElement>("GameHead").Visibility = Visible(fresh);
            Get<UIElement>("Swap").Visibility = Visible(question);
            if (question)
            {
                var same = c.From == c.To;   // only some of the game's saved values were different, so don't show "EN to EN"
                var from = Get<ContentControl>("SwapFrom");
                var to = Get<ContentControl>("SwapTo");
                from.Content = new Tile(c.From);
                to.Content = new Tile(c.To, true);
                from.Width = from.Height = to.Width = to.Height = fresh ? 72 : 56;
                from.Visibility = Get<UIElement>("SwapArrow").Visibility = Visible(!same);
                Get<StackPanel>("Swap").HorizontalAlignment = fresh ? HorizontalAlignment.Center : HorizontalAlignment.Left;
                Get<ContentControl>("GameIcon").Content = c.Game;
                Get<TextBlock>("GameName").Text = c.Game.Name;
            }

            Label(yes, c.Yes);
            Label(no, c.No);
            yes.Visibility = Visible(c.Yes != null);
            no.Visibility = Visible(c.No != null);
            var columns = Get<Grid>("CardButtons").ColumnDefinitions;
            columns[0].Width = fresh ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
            columns[1].Width = fresh ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
            yes.Margin = new Thickness(0, 0, fresh ? 6 : 12, 0);
            no.Margin = new Thickness(fresh ? 6 : 0, 0, 0, 0);
            yes.Padding = no.Padding = new Thickness(fresh ? 4 : 24, 0, fresh ? 4 : 24, 0);
            Get<UIElement>("CardButtons").Visibility = Visible(c.Yes != null || c.No != null);

            Get<UIElement>("Progress").Visibility = Visible(c.Look == Look.Working);
            if (cardScene != null) cardScene.Stop();
            cardScene = c.Scene == null ? null : new Scene(c.Scene);
            var frame = Get<Border>("Picture");
            frame.Visibility = Visible(cardScene != null);
            frame.Child = cardScene == null ? null : cardScene.View;
            if (cardScene != null) cardScene.Play();

            var good = c.Look == Look.Success;
            var offer = c.Look == Look.Offer;
            badge.Visibility = Visible(good || offer || c.Look == Look.Error);
            if (badge.Visibility == Visibility.Visible)
            {
                var ring = Get<Ellipse>("BadgeRing");
                var glyph = Get<System.Windows.Shapes.Path>("BadgeGlyph");
                ring.Stroke = glyph.Stroke = Res(good ? "Green" : offer ? "Blue" : "Red");
                glyph.Data = Geometry.Parse(good ? "M19,33 L28,42 L45,23" : offer ? "M32,18 V44 M21,34 L32,45 L43,34" : "M32,17 V35 M32,46 V46.1");
                glyph.StrokeDashArray = good ? new DoubleCollection { 10, 10 } : null;
                if (good) Animate(glyph, Shape.StrokeDashOffsetProperty, 10, 0, 420, 120);
            }

            if (overlay.Visibility != Visibility.Visible)
            {
                body.IsHitTestVisible = false;
                overlay.Visibility = Visibility.Visible;
                Animate(overlay, UIElement.OpacityProperty, 0, 1, 160);
                Animate(Get<Border>("CardBox").RenderTransform, ScaleTransform.ScaleXProperty, 0.94, 1, 240);
                Animate(Get<Border>("CardBox").RenderTransform, ScaleTransform.ScaleYProperty, 0.94, 1, 240);
            }
            else
            {
                body.IsHitTestVisible = false;
                Animate(overlay, UIElement.OpacityProperty, null, 1, 160);   // the last pop-up may still be fading out
                Animate(Get<UIElement>("CardContent"), UIElement.OpacityProperty, 0, 1, 200);
            }
            FocusLater(c.Yes != null ? yes : c.No != null ? no : null);
        }

        void HideCard()
        {
            active = false;
            answer = null;
            card = null;
            if (cardScene != null) cardScene.Stop();
            body.IsHitTestVisible = true;
            var fade = new DoubleAnimation(1, 0, Ms(130));
            fade.Completed += delegate { if (!active) overlay.Visibility = Visibility.Collapsed; };
            overlay.BeginAnimation(UIElement.OpacityProperty, fade);
            if (languagePage.IsVisible) langBox.Focus(); else if (aboutPage.IsVisible) checkBtn.Focus();
            UpdateStatus();
        }

        void FocusLater(Control b) { if (b != null) Win.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { b.Focus(); })); }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat && (e.Key == Key.Enter || e.Key == Key.Space)) { e.Handled = true; return; }   // holding a key down is one click
            if (picker.IsVisible) return;
            if (active)
            {
                if (busy) e.Handled = e.Key != Key.System;
                else if (e.Key == Key.Escape) { Answer(false); e.Handled = true; }
                else if (e.Key == Key.F2 && card != null && card.Look == Look.Question) { SwitchQuestionDesign(); e.Handled = true; }
            }
            else if (intro.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape && firstStart) { CloseIntro(); e.Handled = true; }
                else if ((e.Key == Key.Left || e.Key == Key.Right) && !(Keyboard.FocusedElement is RadioButton)) { autoplay.Stop(); ShowIntro(introSlide + (e.Key == Key.Left ? -1 : 1)); e.Handled = true; }
            }
            else if (GuideOpen && (e.Key == Key.Left || e.Key == Key.Right) && !(Keyboard.FocusedElement is RadioButton)) { GoTo(slide + (e.Key == Key.Left ? -1 : 1)); e.Handled = true; }
        }

        public void SwitchQuestionDesign() { classicQuestion = !classicQuestion; Show(card); }

        // ---------- pages and tabs ----------

        void ShowOnly(FrameworkElement show, params FrameworkElement[] hide)
        {
            foreach (var h in hide) h.Visibility = Visibility.Collapsed;
            show.Visibility = Visibility.Visible;
            Animate(show, UIElement.OpacityProperty, 0, 1, 200);
            Animate(show.RenderTransform, TranslateTransform.YProperty, 12, 0, 260);
        }

        void ShowPage(FrameworkElement page)
        {
            autoplay.Stop();
            if (introScene != null) introScene.Stop();
            ShowOnly(page, new[] { intro, languagePage, newsPage, settingsPage, aboutPage }.Where(p => p != page).ToArray());
            PlayGuide();
        }

        void ShowTab(FrameworkElement tab)
        {
            ShowOnly(tab, new[] { switchView, guideView, faqView }.Where(t => t != tab).ToArray());
            PlayGuide();
        }

        bool GuideOpen { get { return guideView.Visibility == Visibility.Visible && languagePage.Visibility == Visibility.Visible; } }

        void BuildGuide()
        {
            if (playing != null) playing.Stop();
            playing = null;
            guideScenes.Clear();
            slides.Children.Clear();
            for (var i = 0; i < Content.Steps; i++)
            {
                var scene = new Scene("Step" + (i + 1));
                guideScenes.Add(scene);
                var s = new StackPanel { Width = SlideWidth };
                s.Children.Add(new Border { Height = 316, Background = Res("Side"), CornerRadius = new CornerRadius(12), Child = scene.View });
                s.Children.Add(new TextBlock { Text = (i + 1) + ". " + Words.Get("guide." + (i + 1)), FontSize = 22, FontWeight = FontWeights.ExtraBold, Margin = new Thickness(0, 14, 0, 0) });
                s.Children.Add(new TextBlock { Text = Words.Get("guide." + (i + 1) + ".text"), TextWrapping = TextWrapping.Wrap, LineHeight = 21, Foreground = Res("Muted"), Margin = new Thickness(0, 4, 0, 0) });
                slides.Children.Add(s);
            }
            if (dots.Children.Count == 0) AddDots(dots, Content.Steps);
            GoTo(slide);
        }

        public void GoTo(int i)
        {
            slide = Math.Max(0, Math.Min(Content.Steps - 1, i));
            Animate(slides.RenderTransform, TranslateTransform.XProperty, null, -slide * SlideWidth, 360);
            Label(prev, "back");
            Label(next, slide + 1 < Content.Steps ? "next" : "done");
            prev.Visibility = slide > 0 ? Visibility.Visible : Visibility.Hidden;
            MoveDot(dots, slide);
            PlayGuide();
        }

        // Only the visible picture moves, so the app stays idle the rest of the time.
        void PlayGuide()
        {
            var want = GuideOpen && Win.WindowState != WindowState.Minimized ? guideScenes[slide] : null;
            if (want == playing) return;
            if (playing != null) playing.Stop();
            playing = want;
            if (want != null) want.Play();
        }

        void BuildFaq(Panel list, string key, int count)
        {
            list.Children.Clear();
            for (var i = 1; i <= count; i++)
            {
                var entry = new[] { Words.Get(key + i), Words.Get(key + i + ".text") };
                var text = new TextBlock { Text = entry[1], TextWrapping = TextWrapping.Wrap, LineHeight = 22, Foreground = Res("Muted"), Margin = new Thickness(18, 14, 52, 20) };
                var fold = new Grid { Height = 0, ClipToBounds = true, Visibility = Visibility.Collapsed };
                text.VerticalAlignment = VerticalAlignment.Top;
                fold.Children.Add(text);
                var ask = new ToggleButton { Style = (Style)Win.Resources["Question"], Content = new TextBlock { Text = entry[0], TextWrapping = TextWrapping.Wrap } };
                AutomationProperties.SetName(ask, entry[0]);
                AutomationProperties.SetHelpText(ask, entry[1]);
                ask.Checked += delegate
                {
                    fold.Visibility = Visibility.Visible;
                    text.Measure(new Size(list.ActualWidth, double.PositiveInfinity));
                    Animate(fold, FrameworkElement.HeightProperty, null, text.DesiredSize.Height, 220);
                };
                ask.Unchecked += delegate { Animate(fold, FrameworkElement.HeightProperty, null, 0, 180); };
                var box = new StackPanel();
                box.Children.Add(ask);
                box.Children.Add(fold);
                list.Children.Add(new Border { Background = Res("Card"), CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 0, 8), Child = box });
            }
        }

        void BuildNews()
        {
            Get<StackPanel>("News").Children.Clear();
            foreach (var release in releases)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 28) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(176) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                var left = new StackPanel();
                left.Children.Add(new TextBlock { Text = release.Version, FontSize = 26, FontWeight = FontWeights.ExtraBold });
                left.Children.Add(new TextBlock { Text = DateTime.Parse(release.Date, CultureInfo.InvariantCulture).ToString(Words.Get("date"), Words.Culture), FontSize = 14, Foreground = Res("Muted"), Margin = new Thickness(0, 2, 0, 0) });
                if (release == releases[0])
                    left.Children.Add(new Border
                    {
                        Background = Res("Blue"), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2, 8, 3), Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left,
                        Child = new TextBlock { Text = Words.Get("news.mine"), FontSize = 13, FontWeight = FontWeights.SemiBold }
                    });
                var right = new StackPanel { Margin = new Thickness(0, 5, 24, 0) };
                foreach (var change in Words.News(release.Version) ?? release.Changes.ToArray())
                {
                    var line = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                    line.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = Res("Edge"), Margin = new Thickness(0, 8, 14, 0), VerticalAlignment = VerticalAlignment.Top });
                    line.Children.Add(new TextBlock { Text = change, TextWrapping = TextWrapping.Wrap, LineHeight = 22 });
                    right.Children.Add(line);
                }
                Grid.SetColumn(right, 1);
                row.Children.Add(left);
                row.Children.Add(right);
                Get<StackPanel>("News").Children.Add(row);
            }
        }

        void MarkNewsSeen()
        {
            engine["SeenVersion"] = releases[0].Version;
            Get<UIElement>("NewsDot").Visibility = Visibility.Collapsed;
        }

        // Opens on hover, on a click and with the keyboard.
        void BuildHelp()
        {
            var tip = new ToolTip { PlacementTarget = help, Placement = PlacementMode.Right, VerticalOffset = -120, FontFamily = Win.FontFamily, Style = (Style)Win.Resources[typeof(ToolTip)] };
            help.ToolTip = tip;
            ToolTipService.SetInitialShowDelay(help, 120);
            ToolTipService.SetShowDuration(help, 120000);
            help.Click += delegate { tip.IsOpen = true; };
            help.LostKeyboardFocus += delegate { tip.IsOpen = false; };
            help.MouseLeave += delegate { tip.IsOpen = false; };
        }

        void FillHelp()
        {
            var list = new StackPanel();
            foreach (var state in new[] { LangState.Ready, LangState.Unknown, LangState.Missing })
            {
                var head = new StackPanel { Orientation = Orientation.Horizontal };
                head.Children.Add(Dot(StatusBrush(state), new Thickness(0, 1, 10, 0)));
                head.Children.Add(new TextBlock { Text = Words.Get(StatusKey(state)), FontSize = 15, FontWeight = FontWeights.ExtraBold });
                list.Children.Add(head);
                list.Children.Add(new TextBlock { Text = Words.Get(StatusKey(state) + ".text"), TextWrapping = TextWrapping.Wrap, LineHeight = 20, Foreground = Res("Muted"), Margin = new Thickness(18, 4, 0, 16) });
            }
            ((ToolTip)help.ToolTip).Content = list;
            AutomationProperties.SetHelpText(help, string.Join(" ", new[] { "ready", "maybe", "missing" }.Select(k => Words.Get(k) + ": " + Words.Get(k + ".text"))));
        }

        // ---------- welcome ----------

        void OpenIntro(bool first)
        {
            firstStart = first;
            if (introDots.Children.Count == 0) AddDots(introDots, Content.Intro.Length);
            Grid.SetColumn(intro, first ? 0 : 1);
            Grid.SetColumnSpan(intro, first ? 2 : 1);
            intro.Visibility = Visibility.Visible;
            introSlide = 0;
            ShowIntro(0);
            if (first || !Motion) return;
            autoplay.Interval = TimeSpan.FromSeconds(8);   // longer than any scene, and enough to read the text
            autoplay.Start();
        }

        void ShowIntro(int i)
        {
            if (i < 0 || i >= Content.Intro.Length) return;
            var forward = i >= introSlide;
            var last = i + 1 == Content.Intro.Length;
            introSlide = i;
            if (introScene != null) introScene.Stop();
            introScene = new Scene(Content.Intro[i], (ImageSource)Win.Resources["Mark"]);
            Get<Border>("IntroPicture").Child = introScene.View;
            introScene.Play();
            Get<TextBlock>("IntroTitle").Text = Words.Get("intro." + (i + 1));
            Get<TextBlock>("IntroText").Text = Words.Get("intro." + (i + 1) + ".text");
            Get<Button>("IntroLink").Visibility = Visible(Content.Intro[i] == "Open");
            Label(introNext, last ? "start" : "next");
            Label(introSkip, firstStart ? "skip" : "back");
            introSkip.Visibility = (firstStart ? last : i == 0) ? Visibility.Hidden : Visibility.Visible;
            MoveDot(introDots, i);
            Animate(Get<UIElement>("IntroContent"), UIElement.OpacityProperty, 0, 1, 220);
            Animate(Get<FrameworkElement>("IntroContent").RenderTransform, TranslateTransform.XProperty, forward ? 40 : -40, 0, 320);
            if (firstStart) FocusLater(introNext);
        }

        void CloseIntro()
        {
            if (firstStart) MarkNewsSeen();
            firstStart = false;
            var tool = Get<RadioButton>("NavLanguage");
            if (tool.IsChecked == true) ShowPage(languagePage); else tool.IsChecked = true;
            FocusLater(langBox);
            OfferUpdate();
        }

        // ---------- helpers ----------

        const int LinkPause = 2000;   // milliseconds

        /// <summary>Every button goes through here. After a click it ignores more clicks for a while.</summary>
        void On(Button b, int pause, Action go)
        {
            long free = 0;
            b.Click += delegate
            {
                if (clock.ElapsedMilliseconds < free) return;
                free = clock.ElapsedMilliseconds + pause;
                go();
            };
        }

        static void AddDots(Panel p, int count)
        {
            for (var i = 0; i < count; i++) p.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(4, 0, 4, 0) });
        }

        void MoveDot(Panel p, int to)
        {
            for (var i = 0; i < p.Children.Count; i++)
            {
                var dot = (Border)p.Children[i];
                dot.Background = i == to ? Brushes.White : Res("Edge");
                Animate(dot, FrameworkElement.WidthProperty, null, i == to ? 24 : 8, 240);
            }
        }

        static Visibility Visible(bool b) { return b ? Visibility.Visible : Visibility.Collapsed; }
        static Duration Ms(int ms) { return new Duration(TimeSpan.FromMilliseconds(Motion ? ms : 0)); }

        static void Animate(IAnimatable target, DependencyProperty p, double? from, double to, int ms, int delay = 0)
        {
            target.BeginAnimation(p, new DoubleAnimation
            {
                From = from, To = to, Duration = Ms(ms), BeginTime = TimeSpan.FromMilliseconds(Motion ? delay : 0), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }

        /// <summary>Spaced capitals, like the buttons in the EA app. A long text gets smaller instead of being cut off. Screen readers get the normal text.</summary>
        void Label(Button b, string key)
        {
            if (key == null) return;
            var text = Words.Get(key);
            // .NET would write GİTHUB in Turkish, and leaves the German ß small.
            var label = new StackPanel { Orientation = Orientation.Horizontal };
            if (key == "github") label.Children.Add(new System.Windows.Shapes.Path { Data = (Geometry)Win.Resources["GitHubMark"], Fill = Brushes.White, Width = 18, Height = 18, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, 10, 0) });
            label.Children.Add(new TextBlock { Text = string.Join(" ", text.Replace("GitHub", "GITHUB").Replace("ß", "ss").ToUpper(Words.Culture).ToCharArray()), VerticalAlignment = VerticalAlignment.Center });
            b.Content = new Viewbox { StretchDirection = StretchDirection.DownOnly, Child = label };
            AutomationProperties.SetName(b, text);
        }

        static ImageSource GameIcon(string dir)
        {
            try
            {
                var exe = new DirectoryInfo(dir).GetFiles("*.exe").OrderByDescending(f => f.Length).FirstOrDefault();
                var icon = new IntPtr[1];
                if (exe == null || PrivateExtractIcons(exe.FullName, 0, 128, 128, icon, null, 1, 0) != 1 || icon[0] == IntPtr.Zero) return null;
                try { return Imaging.CreateBitmapSourceFromHIcon(icon[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); }
                finally { DestroyIcon(icon[0]); }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (COMException) { return null; }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int PrivateExtractIcons(string file, int index, int w, int h, IntPtr[] icons, int[] ids, int count, int flags);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    }

#if !TEST
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            MainWindow.Trial = args.Length == 1 && args[0] == Updater.TrialArgument;
            try
            {
                var app = new Application();
                var win = new MainWindow(new Engine(new Config())).Win;
                if (MainWindow.Trial)
                {
                    win.WindowStartupLocation = WindowStartupLocation.Manual;
                    win.Left = win.Top = -10000;
                    win.ShowActivated = win.ShowInTaskbar = false;
                    win.ContentRendered += delegate { win.Close(); };
                }
                app.Run(win);
                return 0;
            }
            catch (Exception e)
            {
                if (!MainWindow.Trial) MessageBox.Show(Words.Get("error.crash", e.Message) + "\n\n" + UpdateConfig.Project, "ElectronicTools", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }
#endif
}
