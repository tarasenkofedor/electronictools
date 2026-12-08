// The animated pictures. Scenes.xaml draws them, this file moves them.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ElectronicTools
{
    public sealed class Scene
    {
        static ResourceDictionary drawings;

        /// <summary>Put this in the window. It scales to fit.</summary>
        public readonly Viewbox View;
        /// <summary>Length of one loop, and the moment that works best as a still picture, in seconds.</summary>
        public double Length, Still;

        readonly Canvas root;
        readonly Path cursor;
        readonly Ellipse ring;
        readonly Grid done;
        readonly Storyboard story = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
        readonly Dictionary<string, DoubleAnimationUsingKeyFrames> tracks = new Dictionary<string, DoubleAnimationUsingKeyFrames>();
        readonly Dictionary<string, double> last = new Dictionary<string, double>();
        double x, y;
        bool frozen;

        public Scene(string name, ImageSource mark = null)
        {
            if (drawings == null) drawings = (ResourceDictionary)MainWindow.LoadXaml("Scenes.xaml");
            root = (Canvas)((DataTemplate)drawings[name]).LoadContent();
            var green = new SolidColorBrush(Color.FromRgb(0, 0xFF, 0x84));
            ring = new Ellipse { Width = 56, Height = 56, Stroke = Brushes.White, StrokeThickness = 4 };
            cursor = new Path { Data = Geometry.Parse("M0,0 L0,34 L8,26.6 L13.4,38.6 L19,36 L13.6,24.4 L24.6,24.4 Z"), Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
            done = new Grid { Width = 104, Height = 104, Opacity = 0 };
            done.Children.Add(new Ellipse { Fill = new SolidColorBrush(Color.FromRgb(0x17, 0x1B, 0x2A)), Stroke = green, StrokeThickness = 6 });
            done.Children.Add(new Path { Data = Geometry.Parse("M31,54 L46,69 L74,37"), Stroke = green, StrokeThickness = 8, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
            Canvas.SetLeft(done, 268);
            Canvas.SetTop(done, 128);
            ring.Opacity = 0;
            foreach (var e in new UIElement[] { done, ring, cursor }) root.Children.Add(e);
            View = new Viewbox { Child = root, IsHitTestVisible = false };

            switch (name)
            {
                case "Step1": CloseGame(); break;
                case "Step2": ExitApp(); break;
                case "Step3": Tray(); break;
                case "Step4": ChangeLanguage(); break;
                case "Step5": PressPlay(); break;
                case "Welcome": Welcome(mark); break;
                case "Limits": Limits(); break;
                case "Undo": UndoChange(); break;
                case "Open": OpenSource(); break;
            }
            story.Duration = TimeSpan.FromSeconds(Length);
            if (name != "Welcome") Timeline.SetDesiredFrameRate(story, 60);   // the logo moves as smoothly as the screen can
        }

        public void Play()
        {
            frozen = false;
            if (SystemParameters.ClientAreaAnimation) story.Begin(root, true);
            else Seek(Still);   // Windows is set to show fewer animations
        }

        public void Stop() { frozen = false; story.Stop(root); }

        /// <summary>Freezes the scene at one moment.</summary>
        public void Seek(double seconds)
        {
            if (!frozen)
            {
                frozen = true;
                story.Begin(root, true);
                story.Pause(root);
                root.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.Loaded);   // the pause counts from the next tick
            }
            story.SeekAlignedToLastTick(root, TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
        }

        /// <summary>Where the pointer is now. For the tests.</summary>
        public Point Pointer { get { return new Point(Canvas.GetLeft(cursor), Canvas.GetTop(cursor)); } }

        // ---------- the scenes (times in seconds, positions on a 640x360 canvas) ----------

        void CloseGame()
        {
            Start(400, 300, 4.4, 1.65);
            Move(0.5, 1.4, 534, 62);
            Show("hot", 1.25);
            Click(1.75);
            Vanish("win", 2.0);
            Done(2.3);
        }

        void ExitApp()
        {
            Start(330, 260, 5.6, 2.95);
            Move(0.5, 1.3, 112, 62);
            Show("burger", 1.15);
            Click(1.5);
            Drop("menu", 1.6);
            Move(1.9, 2.75, 212, 286);
            Show("exit", 2.55);
            Click(3.1);
            Vanish("win", 3.35);
            Done(3.65);
        }

        void Tray()
        {
            Start(520, 190, 7, 4.15);
            Move(0.5, 1.2, 366, 298);
            Show("arrow", 1.05);
            Click(1.45);
            Drop("icons", 1.55);
            Move(1.9, 2.5, 336, 224);
            Show("pick", 2.4);
            Show("mouse", 2.4);
            Click(2.95);
            Drop("menu", 3.05);
            Hide("mouse", 3.5);
            Move(3.5, 4, 204, 204);
            Show("exit", 3.85);
            Click(4.3);
            Hide("menu", 4.5);
            Hide("ea", 4.7);
            Hide("pick", 4.7);
            Done(5.1);
        }

        void ChangeLanguage()
        {
            Start(560, 300, 7.4, 4.3);
            Move(0.5, 1.2, 420, 160);
            Click(1.45);
            Drop("list", 1.55);
            Move(1.8, 2.45, 250, 216);
            Show("hot", 2.3);
            Click(2.75);
            Hide("list", 2.9);
            Hide("ru", 2.95);
            Hide("hello1", 2.95);
            Show("en", 3.05);
            Show("hello2", 3.05);
            Move(3.3, 4.05, 292, 280);
            Show("glow", 3.95, 0.18);
            Click(4.45);
            Hide("button", 4.65);
            Show("bar", 4.75);
            Tween("fill", ScaleX, 4.9, 5.6, 1, 0);
            Done(5.75);
        }

        void PressPlay()
        {
            Start(590, 330, 5.8, 1.6);
            Move(0.5, 1.4, 452, 266);
            Show("glow", 1.2, 0.18);
            Click(1.75);
            Show("game", 2.05);
            Tween("game", ScaleX, 2.05, 2.5, 1, 0.5);
            Tween("game", ScaleY, 2.05, 2.5, 1, 0.5);
            Tween(cursor, "cursor", Opacity, 2.05, 2.25, 0, 1);
        }

        void Welcome(ImageSource mark)
        {
            NoCursor(7.4, 4);
            var prism = new Prism((DrawingGroup)((DrawingImage)mark).Drawing) { Width = 192, Height = 192 };
            Canvas.SetLeft(prism, 224);
            Canvas.SetTop(prism, 84);
            root.Children.Add(prism);
            var time = new DoubleAnimation(0, Prism.Done, TimeSpan.FromSeconds(Prism.Done));   // then it is finished and rests
            Storyboard.SetTarget(time, prism);
            Storyboard.SetTargetProperty(time, new PropertyPath(Prism.TimeProperty));
            story.Children.Add(time);
        }

        void Limits()
        {
            NoCursor(7.4, 3.5);
            for (var i = 1; i <= 3; i++) Pop("row" + i, 0.2 + i * 0.5);
        }

        void UndoChange()
        {
            NoCursor(5.6, 1.6);
            Tween("from", Opacity, 0.6, 0.9, 0.3, 1);
            Tween("to", Opacity, 0.6, 0.9, 1, 0.3);
            Tween("spin", Angle, 2.4, 3.3, -360, 0);
            Tween("from", Opacity, 2.9, 3.2, 1);
            Tween("to", Opacity, 2.9, 3.2, 0.3);
        }

        void OpenSource()
        {
            Start(560, 250, 5.6, 4);
            for (var i = 1; i <= 4; i++) Tween("line" + i, ScaleX, 0.2 + i * 0.22, 0.7 + i * 0.22, 1, 0);
            Move(1.5, 2.4, 498, 62);
            Click(2.6);
            Show("gold", 2.7);
            Zoom(Find("gold"), "gold", 2.7, 0.4, 1, 0.3);
        }

        // ---------- moves ----------

        static readonly DependencyProperty Opacity = UIElement.OpacityProperty, ScaleX = ScaleTransform.ScaleXProperty, ScaleY = ScaleTransform.ScaleYProperty,
            Angle = RotateTransform.AngleProperty, ShiftY = TranslateTransform.YProperty;

        void Start(double cx, double cy, double length, double still)
        {
            x = cx; y = cy; Length = length; Still = still;
            Tween(cursor, "cursor", Canvas.LeftProperty, 0, 0, x, x);
            Tween(cursor, "cursor", Canvas.TopProperty, 0, 0, y, y);
            Tween(root, "root", Opacity, 0, 0.3, 1, 0);
            Tween(root, "root", Opacity, length - 0.35, length - 0.05, 0);
        }

        void NoCursor(double length, double still) { Start(0, 0, length, still); cursor.Visibility = Visibility.Collapsed; }

        void Move(double from, double to, double toX, double toY)
        {
            x = toX; y = toY;
            Tween(cursor, "cursor", Canvas.LeftProperty, from, to, x);
            Tween(cursor, "cursor", Canvas.TopProperty, from, to, y);
        }

        void Click(double t)
        {
            Tween(ring, "ring", Canvas.LeftProperty, t, t, x - 28, x - 28);
            Tween(ring, "ring", Canvas.TopProperty, t, t, y - 28, y - 28);
            foreach (var p in new[] { ScaleX, ScaleY }) { Tween(ring, "ring", p, t, t, 0.25, 0.25); Tween(ring, "ring", p, t, t + 0.4, 1); }
            Tween(ring, "ring", Opacity, t, t, 0.95, 0);
            Tween(ring, "ring", Opacity, t + 0.1, t + 0.45, 0);
        }

        void Show(string n, double t, double to = 1) { Tween(n, Opacity, t, t + 0.15, to, 0); }
        void Hide(string n, double t) { Tween(n, Opacity, t, t + 0.15, 0, 1); }
        void Drop(string n, double t) { Show(n, t); Tween(n, ShiftY, t, t + 0.25, 0, -12); }
        void Zoom(UIElement e, string n, double t, double length, double to, double begin) { foreach (var p in new[] { ScaleX, ScaleY }) Tween(e, n, p, t, t + length, to, begin); }
        void Pop(string n, double t) { Show(n, t); Zoom(Find(n), n, t, 0.4, 1, 0.7); }

        void Vanish(string n, double t)
        {
            Hide(n, t);
            Zoom(Find(n), n, t, 0.2, 0.9, 1);
            Tween(cursor, "cursor", Opacity, t, t + 0.2, 0, 1);
        }

        void Done(double t)
        {
            Tween(done, "done", Opacity, t, t + 0.15, 1, 0);
            Zoom(done, "done", t, 0.35, 1, 0.6);
            if (!last.ContainsKey("cursorOpacity")) Tween(cursor, "cursor", Opacity, t, t + 0.15, 0, 1);
        }

        UIElement Find(string name)
        {
            var e = LogicalTreeHelper.FindLogicalNode(root, name) as UIElement;
            if (e == null) throw new InvalidOperationException("No element called " + name);
            return e;
        }

        void Tween(string name, DependencyProperty p, double from, double to, double value, double? begin = null) { Tween(Find(name), name, p, from, to, value, begin); }

        // Holds the previous value until "from", then eases to the new one. "begin" is the value before the first move.
        void Tween(UIElement e, string name, DependencyProperty p, double from, double to, double value, double? begin = null)
        {
            var id = name + p.Name;
            DoubleAnimationUsingKeyFrames track;
            if (!tracks.TryGetValue(id, out track))
            {
                var kind = p.OwnerType;
                var transform = typeof(Transform).IsAssignableFrom(kind);
                if (transform && !kind.IsInstanceOfType(e.RenderTransform))
                {
                    e.RenderTransform = (Transform)Activator.CreateInstance(kind);
                    e.RenderTransformOrigin = new Point(0.5, 0.5);
                }
                tracks[id] = track = new DoubleAnimationUsingKeyFrames();
                Storyboard.SetTarget(track, e);
                Storyboard.SetTargetProperty(track, transform ? new PropertyPath("(0).(1)", UIElement.RenderTransformProperty, p) : new PropertyPath(p));
                story.Children.Add(track);
                track.KeyFrames.Add(new DiscreteDoubleKeyFrame(begin ?? 0, TimeSpan.Zero));
                last[id] = begin ?? 0;
            }
            if (from > 0) track.KeyFrames.Add(new DiscreteDoubleKeyFrame(last[id], TimeSpan.FromSeconds(from)));
            if (to > from) track.KeyFrames.Add(new EasingDoubleKeyFrame(value, TimeSpan.FromSeconds(to), new CubicEase { EasingMode = EasingMode.EaseInOut }));
            else track.KeyFrames.Add(new DiscreteDoubleKeyFrame(value, TimeSpan.FromSeconds(to)));
            last[id] = value;
        }
    }
}
