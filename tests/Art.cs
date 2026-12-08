// Draws src\app.ico and everything in "guide", from the same scenes the app uses.
// step-N.png and all-steps.png are stills, step-N.mp4 (1920x1080) and step-N.gif are animated and need ffmpeg.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ElectronicTools;

static class Art
{
    const int Fps = 30;
    static readonly Brush Soft = new SolidColorBrush(Color.FromRgb(0xD6, 0xD5, 0xDB));
    static Window win;

    public static void Draw(string root, Window w)
    {
        win = w;
        var dir = Path.Combine(root, "guide");
        Directory.CreateDirectory(dir);
        for (var i = 1; i <= 5; i++)
        {
            var scene = new Scene("Step" + i);
            var page = Host(Step(i, scene), 1920, 1080);
            File.WriteAllBytes(Path.Combine(dir, "step-" + i + ".png"), Png(page, scene, scene.Still, 1920, 1080));
            Video(page, scene, Path.Combine(dir, "step-" + i));
        }
        File.WriteAllBytes(Path.Combine(dir, "all-steps.png"), Png(Host(All(), 1920, 1330), null, 0, 1920, 1330));
        File.WriteAllBytes(Path.Combine(dir, "logo.png"), Png(Host(new Image { Source = (ImageSource)win.Resources["Mark"] }, 512, 512), null, 0, 512, 512));
        Icon(Path.Combine(root, "src", "app.ico"));
    }

    static Brush Res(string k) { return (Brush)win.Resources[k]; }

    static TextBlock Text(string s, double size, FontWeight weight, Brush brush, double top)
    {
        return new TextBlock { Text = s, FontSize = size, FontWeight = weight, Foreground = brush, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0), LineHeight = size * 1.35, LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
    }

    static UIElement Brand(double size)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(new Image { Source = (ImageSource)win.Resources["Mark"], Width = size * 2, Height = size * 2 });
        var t = new StackPanel { Margin = new Thickness(size * 0.7, 0, 0, 0) };
        t.Children.Add(new TextBlock { Text = "ElectronicTools", FontSize = size, FontWeight = FontWeights.ExtraBold });
        t.Children.Add(new TextBlock { Text = "Unofficial tool, not made by EA", FontSize = size * 0.85, Foreground = Res("Muted"), Margin = new Thickness(0, 2, 0, 0) });
        p.Children.Add(t);
        return p;
    }

    static FrameworkElement Step(int i, Scene scene)
    {
        var g = new Grid { Background = Res("Side") };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(700) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        var left = new DockPanel { Margin = new Thickness(96, 88, 40, 80) };
        var brand = Brand(26);
        DockPanel.SetDock(brand, Dock.Bottom);
        left.Children.Add(brand);
        var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(new Border
        {
            Width = 112, Height = 112, CornerRadius = new CornerRadius(24), Background = Res("Blue"), HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = i.ToString(), FontSize = 64, FontWeight = FontWeights.ExtraBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        });
        t.Children.Add(Text(Words.Get("guide." + i), 68, FontWeights.ExtraBold, Brushes.White, 40));
        t.Children.Add(Text(Words.Get("guide." + i + ".text"), 32, FontWeights.Normal, Soft, 24));
        left.Children.Add(t);
        g.Children.Add(left);
        scene.View.Margin = new Thickness(-70, 0, -40, 0);
        var right = new Border { Background = Res("Line"), Child = scene.View };
        Grid.SetColumn(right, 1);
        g.Children.Add(right);
        return g;
    }

    static FrameworkElement All()
    {
        var page = new DockPanel { Background = Res("Side") };
        var head = new StackPanel { Margin = new Thickness(72, 60, 72, 24) };
        head.Children.Add(Text("Change your game's language in 5 steps", 60, FontWeights.ExtraBold, Brushes.White, 0));
        DockPanel.SetDock(head, Dock.Top);
        page.Children.Add(head);
        var brand = new Border { Child = Brand(26), Margin = new Thickness(72, 0, 72, 56) };
        DockPanel.SetDock(brand, Dock.Bottom);
        page.Children.Add(brand);
        var rows = new StackPanel { Margin = new Thickness(60, 0, 60, 0) };
        foreach (var row in new[] { new[] { 1, 2, 3 }, new[] { 4, 5 } })
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var i in row)
            {
                var s = new StackPanel { Width = 576, Margin = new Thickness(12, 12, 12, 28) };
                var scene = new Scene("Step" + i);
                scene.Seek(scene.Still);
                s.Children.Add(new Border { Height = 324, CornerRadius = new CornerRadius(18), Background = Res("Line"), Child = scene.View });
                s.Children.Add(Text(i + ". " + Words.Get("guide." + i), 32, FontWeights.ExtraBold, Brushes.White, 18));
                s.Children.Add(Text(Words.Get("guide." + i + ".text"), 22, FontWeights.Normal, Soft, 6));
                line.Children.Add(s);
            }
            if (row.Length < 3)
            {
                var note = new StackPanel { Width = 480, VerticalAlignment = VerticalAlignment.Center };
                note.Children.Add(Text("It can't add languages", 32, FontWeights.ExtraBold, Brushes.White, 0));
                note.Children.Add(Text("The language has to be on your PC and included in your copy of the game. Some games check this and won't start in any other language.", 22, FontWeights.Normal, Soft, 8));
                line.Children.Add(new Border { Width = 576, Height = 324, Margin = new Thickness(12), VerticalAlignment = VerticalAlignment.Top, CornerRadius = new CornerRadius(18), BorderBrush = Res("Line"), BorderThickness = new Thickness(3), Child = note });
            }
            rows.Children.Add(line);
        }
        page.Children.Add(rows);
        return page;
    }

    static FrameworkElement Host(FrameworkElement v, int w, int h)
    {
        var host = new ContentControl { Content = v, FontFamily = win.FontFamily, Foreground = Brushes.White, Width = w, Height = h, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        host.Measure(new Size(w, h));
        host.Arrange(new Rect(0, 0, w, h));
        host.UpdateLayout();
        return host;
    }

    static RenderTargetBitmap Render(FrameworkElement host, Scene scene, double time, int w, int h)
    {
        if (scene != null) scene.Seek(time);
        host.UpdateLayout();
        var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        b.Render(host);
        return b;
    }

    static byte[] Png(FrameworkElement host, Scene scene, double time, int w, int h)
    {
        var p = new PngBitmapEncoder();
        p.Frames.Add(BitmapFrame.Create(Render(host, scene, time, w, h)));
        using (var s = new MemoryStream()) { p.Save(s); return s.ToArray(); }
    }

    // Sends raw frames to ffmpeg, then makes a smaller GIF from the video.
    static void Video(FrameworkElement page, Scene scene, string file)
    {
        Process ff;
        try { ff = Run("-f rawvideo -pix_fmt bgra -s 1920x1080 -r " + Fps + " -i - -c:v libx264 -crf 16 -preset slow -pix_fmt yuv420p -movflags +faststart \"" + file + ".mp4\""); }
        catch (System.ComponentModel.Win32Exception) { Console.WriteLine("      no ffmpeg, so no videos"); return; }
        var pixels = new byte[1920 * 1080 * 4];
        for (var f = 0; f < scene.Length * Fps; f++)
        {
            Render(page, scene, (double)f / Fps, 1920, 1080).CopyPixels(pixels, 1920 * 4, 0);
            ff.StandardInput.BaseStream.Write(pixels, 0, pixels.Length);
        }
        ff.StandardInput.Close();
        ff.WaitForExit();
        var gif = Run("-i \"" + file + ".mp4\" -vf \"fps=15,scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle\" \"" + file + ".gif\"");
        gif.StandardInput.Close();
        gif.WaitForExit();
        if (ff.ExitCode != 0 || gif.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed");
    }

    static Process Run(string args) { return Process.Start(new ProcessStartInfo("ffmpeg", "-v error -y " + args) { UseShellExecute = false, RedirectStandardInput = true }); }

    static void Icon(string file)
    {
        var sizes = new[] { 16, 20, 24, 32, 48, 64, 256 };
        var images = sizes.Select(s => Png(Host(new Image { Source = (ImageSource)win.Resources["Mark"] }, s, s), null, 0, s, s)).ToList();
        using (var w = new BinaryWriter(File.Create(file)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            var at = 6 + 16 * sizes.Length;
            for (var i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((short)0); w.Write((short)1); w.Write((short)32);   // (byte)256 is 0, which means 256
                w.Write(images[i].Length); w.Write(at);
                at += images[i].Length;
            }
            foreach (var i in images) w.Write(i);
        }
    }
}
