// ElectronicTools - window logic. The look is in Window.xaml, the animated pictures in Scenes.*, the texts in Content.cs.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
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
[assembly: AssemblyVersion("2.5.0.0")]
[assembly: AssemblyFileVersion("2.5.0.0")]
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

    public sealed class LangItem
    {
        public LocaleOption Option;
        public Tile Tile { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public Brush Dot { get; set; }
        public Visibility Current { get; set; }
        public double Dim { get { return Option.State == LangState.Missing ? 0.5 : 1; } }
        public string Spoken { get { return Name + (Current == Visibility.Visible ? ", current, " : ", ") + Status; } }
    }

    public sealed class MainWindow
    {
        enum Look { Question, Waiting, Working, Success, Error }

        /// <summary>Everything a pop-up needs. From, To and Game are only for questions.</summary>
        sealed class Card
        {
            public Look Look;
            public string Title, Text, Yes, No, From, To, Scene;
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
        readonly FrameworkElement languagePage, newsPage, switchView, guideView, faqView;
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
        int slide, introSlide;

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
            languagePage = Get<FrameworkElement>("LanguagePage"); newsPage = Get<FrameworkElement>("NewsPage");
            switchView = Get<FrameworkElement>("SwitchView"); guideView = Get<FrameworkElement>("GuideView"); faqView = Get<FrameworkElement>("FaqView");

            Label(apply, "Change language");
            Label(undo, "Undo last change");
            Label(Get<Button>("RescanBtn"), "Look again");
            apply.Click += delegate { ChangeLanguage(); };
            undo.Click += delegate { UndoChange(); };
            yes.Click += delegate { Answer(true); };
            no.Click += delegate { Answer(false); };
            Get<Button>("RescanBtn").Click += delegate { Reload(null); };
            Get<Button>("MinBtn").Click += delegate { Win.WindowState = WindowState.Minimized; };
            Get<Button>("CloseBtn").Click += delegate { Win.Close(); };
            Get<RadioButton>("NavWelcome").Checked += delegate { ShowPage(intro); OpenIntro(false); };
            Get<RadioButton>("NavLanguage").Checked += delegate { ShowPage(languagePage); };
            Get<RadioButton>("NavNews").Checked += delegate { ShowPage(newsPage); MarkNewsSeen(); };
            Get<RadioButton>("TabSwitch").Checked += delegate { ShowTab(switchView); };
            Get<RadioButton>("TabGuide").Checked += delegate { ShowTab(guideView); };
            Get<RadioButton>("TabFaq").Checked += delegate { ShowTab(faqView); };
            introNext.Click += delegate { autoplay.Stop(); if (introSlide + 1 < Content.Intro.Length) ShowIntro(introSlide + 1); else CloseIntro(); };
            introSkip.Click += delegate { autoplay.Stop(); if (firstStart) CloseIntro(); else ShowIntro(introSlide - 1); };
            autoplay.Tick += delegate { if (Win.WindowState != WindowState.Minimized) ShowIntro(introSlide + 1); if (introSlide + 1 == Content.Intro.Length) autoplay.Stop(); };
            gameBox.SelectionChanged += delegate { ShowLanguages(); };
            langBox.SelectionChanged += delegate { ShowLanguage(); };
            prev.Click += delegate { GoTo(slide - 1); };
            next.Click += delegate { if (slide + 1 < Content.Steps.Length) GoTo(slide + 1); else Get<RadioButton>("TabSwitch").IsChecked = true; };
            Win.Closing += (s, a) => a.Cancel = busy;
            Win.Closed += delegate { watch.Stop(); autoplay.Stop(); };
            Win.PreviewKeyDown += OnKey;
            Win.StateChanged += delegate { PlayGuide(); };
            Win.SourceInitialized += delegate
            {
                var round = 2;   // rounded corners on Windows 11; Windows 10 ignores this
                try { DwmSetWindowAttribute(new WindowInteropHelper(Win).Handle, 33, ref round, 4); } catch (DllNotFoundException) { }
            };
            watch.Tick += delegate { UpdateStatus(); };

            using (var log = new StreamReader(Resource("CHANGELOG.md"))) releases = Content.ReadChangelog(log);
            BuildGuide();
            BuildFaq(Get<StackPanel>("Faq"), Content.LanguageFaq);
            BuildNews();
            BuildHelp();
            Reload(null);
            var seen = engine.SeenVersion;
            Get<UIElement>("NewsDot").Visibility = Visible(seen != null && seen != releases[0].Version);
            if (seen == null) OpenIntro(true);
            Win.Loaded += delegate { UpdateStatus(); watch.Start(); };   // not earlier: "await" needs the running message loop to come back to this thread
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
                Option = o, Tile = new Tile(o.Code), Status = StatusText(o.State), Dot = StatusBrush(o.State), Current = Visible(o.Code == item.Game.RegistryLocale),
                Name = Lang.Name(o.Code, options.Count(x => x.Code.StartsWith(o.Code.Substring(0, 2), StringComparison.Ordinal)) > 1)
            }).ToList();
            counts.Children.Clear();
            foreach (var g in options.GroupBy(o => o.State).OrderBy(g => g.Key == LangState.Missing))
            {
                counts.Children.Add(Dot(StatusBrush(g.Key), new Thickness(18, 1, 8, 0)));
                counts.Children.Add(new TextBlock { Text = g.Count() + " " + StatusText(g.Key).ToLowerInvariant().Replace("pc", "PC"), FontSize = 14, Foreground = Res("Muted") });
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
            sub.Text = g.Name + " is set to " + g.Now;
            apply.IsEnabled = l.Option.State != LangState.Missing && !g.Game.IsSetTo(l.Option.Code);
            info.Text = l.Option.State == LangState.Missing
                    ? "This language needs files that aren't on your PC (" + string.Join(", ", l.Option.MissingFiles.Take(3).Select(f => f.TrimStart('/'))) + "). This tool can't download them."
                : g.Game.IsSetTo(l.Option.Code) ? "This is the current language. Pick another one to change it."
                : l.Option.State == LangState.Unknown ? "Your copy of the game has to include this language, and this tool can't check that. If the game refuses to start, click Undo last change."
                : "The files for this language are on your PC. Some games also check that your copy includes it.";
        }

        static string StatusText(LangState s) { return Content.Statuses[s == LangState.Ready ? 0 : s == LangState.Unknown ? 1 : 2][0]; }
        Brush StatusBrush(LangState s) { return Res(s == LangState.Ready ? "Green" : s == LangState.Unknown ? "Amber" : "Edge"); }
        Brush Res(string key) { return (Brush)Win.Resources[key]; }
        static Ellipse Dot(Brush fill, Thickness margin) { return new Ellipse { Width = 8, Height = 8, Fill = fill, Margin = margin, VerticalAlignment = VerticalAlignment.Center }; }

        bool checking;
        async void UpdateStatus()
        {
            if (checking || busy || Win.WindowState == WindowState.Minimized) return;
            checking = true;
            var list = games;
            var open = await Task.Run(() => engine.FindOpen(list));
            checking = false;
            var game = open != null && open.Kind == Problem.GameOpen;
            Get<UIElement>("StatusTick").Visibility = Visible(open == null);
            Get<UIElement>("StatusWarn").Visibility = Visible(open != null);
            Get<TextBlock>("StatusTitle").Text = game ? "Game is running" : open != null ? "EA app is open" : "EA app is closed";
            Get<TextBlock>("StatusText").Text = game ? "Close it to continue" : open != null ? "Exit it to continue" : "Ready to change";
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
                    Look = Look.Question, Game = item, From = g.RegistryLocale, To = l.Option.Code, Yes = "Change language", No = "Cancel",
                    Title = "Change " + g.Name + " to " + l.Name + "?",
                    Text = "Let any downloads in the EA app finish first. Your saves and game files stay as they are. Your other EA games may also go back to the language saved in Windows."
                })
                && await Work("Changing to " + l.Name, "The language wasn't changed", report => engine.Apply(g, l.Option.Code, games, report)))
            {
                Reload(g.InstallDir);
                await Ask(new Card
                {
                    Look = Look.Success, Title = g.Name + " is set to " + l.Name, Yes = "Done",
                    Text = "Open the EA app and press Play.\n\nIf it says Download, don't click it. If the game says you aren't entitled to this language, your copy doesn't include it, and this tool can't change that. Either way, exit the EA app and click Undo last change here."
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
                    Look = Look.Question, Game = item, From = c.To, To = c.From, Yes = "Undo last change", No = "Cancel", Title = "Set " + g.Name + " back to " + name + "?",
                    Text = "This undoes the change from " + c.When.ToString("d MMMM, HH:mm", CultureInfo.InvariantCulture) + ". Let any downloads in the EA app finish first."
                })
                && await Work("Going back to " + name, "The change wasn't undone", report => engine.Undo(g, games, report)))
            {
                Reload(g.InstallDir);
                await Ask(new Card { Look = Look.Success, Title = g.Name + " is back to " + name, Text = "You can open the EA app again.", Yes = "Done" });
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
                        ? new Card { Look = Look.Waiting, Scene = "Step1", Title = "Close your game first", Text = open.Message + " This continues by itself once it's closed.", No = "Cancel" }
                        : new Card { Look = Look.Waiting, Scene = "Step2", Title = "Exit the EA app first", Text = "Open its menu in the top-left corner and choose Exit at the bottom. Closing the window isn't enough. This continues by itself once it's closed.", No = "Cancel" });
                }
                await Task.WhenAny(cancelled, Task.Delay(700));
            }
        }

        /// <summary>Runs the engine in the background. The bar follows its real steps, each shown long enough to read.</summary>
        async Task<bool> Work(string title, string failed, Action<StepReport> job)
        {
            while (true)
            {
                Show(new Card { Look = Look.Working, Title = title, Text = "Keep this window open. It only takes a moment." });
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
                    stepCount.Text = i + " of " + of;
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
                else if (!await Ask(new Card { Look = Look.Error, Title = failed, Text = error.Message, Yes = "Try again", No = "Close" })) return false;
            }
        }

        // ---------- pop-up card ----------

        Task<bool> Ask(Card c)
        {
            answer = new TaskCompletionSource<bool>();
            Show(c);
            return answer.Task;
        }

        void Answer(bool value) { if (answer != null) answer.TrySetResult(value); }

        void Show(Card c)
        {
            active = true;
            card = c;
            var question = c.Look == Look.Question;
            var fresh = question && !classicQuestion;   // new design: game on top, everything centred, no title

            cardTitle.Text = c.Title;
            cardTitle.Visibility = Visible(!fresh);
            cardText.Text = c.Text;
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
            badge.Visibility = Visible(good || c.Look == Look.Error);
            if (badge.Visibility == Visibility.Visible)
            {
                var ring = Get<Ellipse>("BadgeRing");
                var glyph = Get<System.Windows.Shapes.Path>("BadgeGlyph");
                ring.Stroke = glyph.Stroke = Res(good ? "Green" : "Red");
                glyph.Data = Geometry.Parse(good ? "M19,33 L28,42 L45,23" : "M32,17 V35 M32,46 V46.1");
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
            else Animate(Get<UIElement>("CardContent"), UIElement.OpacityProperty, 0, 1, 200);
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
            langBox.Focus();
            UpdateStatus();
        }

        void FocusLater(Control b) { if (b != null) Win.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { b.Focus(); })); }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (intro.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape && firstStart) { CloseIntro(); e.Handled = true; }
                else if ((e.Key == Key.Left || e.Key == Key.Right) && !(Keyboard.FocusedElement is RadioButton)) { autoplay.Stop(); ShowIntro(introSlide + (e.Key == Key.Left ? -1 : 1)); e.Handled = true; }
            }
            else if (!active)
            {
                if (GuideOpen && (e.Key == Key.Left || e.Key == Key.Right) && !(Keyboard.FocusedElement is RadioButton)) { GoTo(slide + (e.Key == Key.Left ? -1 : 1)); e.Handled = true; }
            }
            else if (busy) e.Handled = e.Key != Key.System;
            else if (e.Key == Key.Escape) { Answer(false); e.Handled = true; }
            else if (e.Key == Key.F2 && card.Look == Look.Question) { SwitchQuestionDesign(); e.Handled = true; }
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
            ShowOnly(page, new[] { intro, languagePage, newsPage }.Where(p => p != page).ToArray());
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
            for (var i = 0; i < Content.Steps.Length; i++)
            {
                var scene = new Scene("Step" + (i + 1));
                guideScenes.Add(scene);
                var s = new StackPanel { Width = SlideWidth };
                s.Children.Add(new Border { Height = 316, Background = Res("Side"), CornerRadius = new CornerRadius(12), Child = scene.View });
                s.Children.Add(new TextBlock { Text = (i + 1) + ". " + Content.Steps[i][0], FontSize = 22, FontWeight = FontWeights.ExtraBold, Margin = new Thickness(0, 14, 0, 0) });
                s.Children.Add(new TextBlock { Text = Content.Steps[i][1], TextWrapping = TextWrapping.Wrap, LineHeight = 21, Foreground = Res("Muted"), Margin = new Thickness(0, 4, 0, 0) });
                slides.Children.Add(s);
            }
            AddDots(dots, Content.Steps.Length);
            GoTo(0);
        }

        public void GoTo(int i)
        {
            slide = Math.Max(0, Math.Min(Content.Steps.Length - 1, i));
            Animate(slides.RenderTransform, TranslateTransform.XProperty, null, -slide * SlideWidth, 360);
            Label(prev, "Back");
            Label(next, slide + 1 < Content.Steps.Length ? "Next" : "Done");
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

        void BuildFaq(Panel list, string[][] faq)
        {
            foreach (var entry in faq)
            {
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
            foreach (var release in releases)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 28) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(176) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                var left = new StackPanel();
                left.Children.Add(new TextBlock { Text = release.Version, FontSize = 26, FontWeight = FontWeights.ExtraBold });
                left.Children.Add(new TextBlock { Text = release.Date, FontSize = 14, Foreground = Res("Muted"), Margin = new Thickness(0, 2, 0, 0) });
                if (release == releases[0])
                    left.Children.Add(new Border
                    {
                        Background = Res("Blue"), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2, 8, 3), Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left,
                        Child = new TextBlock { Text = "You have this one", FontSize = 13, FontWeight = FontWeights.SemiBold }
                    });
                var right = new StackPanel { Margin = new Thickness(0, 5, 24, 0) };
                foreach (var change in release.Changes)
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
            engine.SeenVersion = releases[0].Version;
            Get<UIElement>("NewsDot").Visibility = Visibility.Collapsed;
        }

        // Opens on hover, on a click and with the keyboard.
        void BuildHelp()
        {
            var list = new StackPanel();
            for (var i = 0; i < Content.Statuses.Length; i++)
            {
                var head = new StackPanel { Orientation = Orientation.Horizontal };
                head.Children.Add(Dot(StatusBrush(new[] { LangState.Ready, LangState.Unknown, LangState.Missing }[i]), new Thickness(0, 1, 10, 0)));
                head.Children.Add(new TextBlock { Text = Content.Statuses[i][0], FontSize = 15, FontWeight = FontWeights.ExtraBold });
                list.Children.Add(head);
                list.Children.Add(new TextBlock { Text = Content.Statuses[i][1], TextWrapping = TextWrapping.Wrap, LineHeight = 20, Foreground = Res("Muted"), Margin = new Thickness(18, 4, 0, 16) });
            }
            var tip = new ToolTip { Content = list, PlacementTarget = help, Placement = PlacementMode.Right, VerticalOffset = -120, FontFamily = Win.FontFamily, Style = (Style)Win.Resources[typeof(ToolTip)] };
            help.ToolTip = tip;
            ToolTipService.SetInitialShowDelay(help, 120);
            ToolTipService.SetShowDuration(help, 120000);
            AutomationProperties.SetHelpText(help, string.Join(" ", Content.Statuses.Select(s => s[0] + ": " + s[1])));
            help.Click += delegate { tip.IsOpen = true; };
            help.LostKeyboardFocus += delegate { tip.IsOpen = false; };
            help.MouseLeave += delegate { tip.IsOpen = false; };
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
            introScene = new Scene(Content.Intro[i][0], (ImageSource)Win.Resources["Mark"]);
            Get<Border>("IntroPicture").Child = introScene.View;
            introScene.Play();
            Get<TextBlock>("IntroTitle").Text = Content.Intro[i][1];
            Get<TextBlock>("IntroText").Text = Content.Intro[i][2];
            Label(introNext, last ? "Start" : "Next");
            Label(introSkip, firstStart ? "Skip" : "Back");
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
        }

        // ---------- helpers ----------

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

        /// <summary>Spaced capitals, like the buttons in the EA app. Screen readers get the normal text.</summary>
        static void Label(Button b, string text)
        {
            b.Visibility = Visible(text != null);
            if (text == null) return;
            b.Content = new TextBlock { Text = string.Join(" ", text.ToUpperInvariant().ToCharArray()) };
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
        static void Main()
        {
            try
            {
                var engine = new Engine(new Config());
                new Application().Run(new MainWindow(engine).Win);
            }
            catch (Exception e) { MessageBox.Show("Something went wrong: " + e.Message, "ElectronicTools", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
#endif
}
