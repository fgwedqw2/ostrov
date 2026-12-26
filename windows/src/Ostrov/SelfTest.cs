// Ostrov.exe --selftest <dir>: shows the island with sample data, saves each page as PNG
// (on a sample wallpaper, so translucency shows) and exits. Used by CI on a real Windows.
// Settings go to <dir>/home, never to the user's own. Nothing is fetched from the network.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ostrov.Core;
using Ostrov.Island;
using Ostrov.Services;

namespace Ostrov;

public static class SelfTest
{
    public static async Task Run(IslandWindow island, string dir)
    {
        var results = new List<string>();
        var ok = true;
        try
        {
            Directory.CreateDirectory(dir);
            Levels.SamplePeak = () => 0.8;
            var cover = SampleCover();
            await Task.Delay(800);
            foreach (var lang in new[] { "ru", "en" })
            {
                Config.Set("language", lang, save: false);
                foreach (var shot in Shots(island, cover))
                {
                    shot.Setup();
                    await Task.Delay(1000);                // springs and fades settle
                    var file = Path.Combine(dir, $"{lang}-{shot.Name}.png");
                    Save(island, file);
                    var line = $"{lang}-{shot.Name}: mode={island.Mode} pill={island.PillSize.Width:0}x{island.PillSize.Height:0}";
                    var good = island.Mode == shot.Mode;
                    ok &= good;
                    results.Add((good ? "ok   " : "FAIL ") + line + (good ? "" : $" (want {shot.Mode})"));
                }
            }
        }
        catch (Exception e)
        {
            ok = false;
            results.Add("FAIL " + e);
            Log.Error("selftest", e);
        }
        File.WriteAllLines(Path.Combine(dir, "results.txt"), results);
        foreach (var line in results) Console.WriteLine(line);
        Application.Current.Shutdown(ok ? 0 : 1);
    }

    sealed record Shot(string Name, string Mode, Action Setup);

    // made-up tracks and lines, nothing real
    static IEnumerable<Shot> Shots(IslandWindow island, BitmapSource cover)
    {
        yield return new Shot("idle", "idle", () => { Media.SampleClear(); Lyrics.Sample(); island.ResetState(); });
        yield return new Shot("compact", "compact", () =>
            Media.Sample("Northern Lights over the Harbour", "Island Echo", true, 62, 214, cover));
        yield return new Shot("peek", "peek", () => island.Call("peek", ""));
        yield return new Shot("player-lyrics", "player", () =>
        {
            Lyrics.Sample((48, "Paper boats along the shore"), (58, "We were drifting past the harbour lights"), (66, "Counting waves until the morning"));
            island.Call("expand", "");
        });
        yield return new Shot("player", "player", () =>
        {
            Lyrics.Sample();
            Media.Sample("Slow Tide", "", false, 95, 181, null);
        });
        yield return new Shot("osd", "osd", () =>
        {
            island.Call("collapse", "");
            Media.Sample("Slow Tide", "Island Echo", true, 95, 181, cover);
            Audio.Sample(0.64, false);
        });
        yield return new Shot("osd-muted", "osd", () => Audio.Sample(0.64, true));
    }

    static BitmapSource SampleCover()
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var sky = new LinearGradientBrush(Color.FromRgb(0x1d, 0x4e, 0x89), Color.FromRgb(0x8a, 0x3f, 0xb8), 90);
            dc.DrawRectangle(sky, null, new Rect(0, 0, 256, 256));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xff, 0x9a, 0x4d)), null, new Point(170, 110), 46, 46);
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0xcc, 0x0b, 0x1a, 0x33)), null, new Rect(0, 170, 256, 86));
        }
        var bmp = new RenderTargetBitmap(256, 256, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        bmp.Freeze();
        return bmp;
    }

    // the window's content on a sample wallpaper, at 2x
    static void Save(IslandWindow island, string file)
    {
        var root = (FrameworkElement)island.Content;
        double wd = island.ActualWidth, ht = island.ActualHeight;
        const double scale = 2;
        var wall = new DrawingVisual();
        using (var dc = wall.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x3a, 0x2f, 0x6e), Color.FromRgb(0xe0, 0x8a, 0x5a), 0), null, new Rect(0, 0, wd, ht));
        }
        var bmp = new RenderTargetBitmap((int)(wd * scale), (int)(ht * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bmp.Render(wall);       // a RenderTargetBitmap adds up what is rendered into it
        bmp.Render(root);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(file);
        enc.Save(fs);
    }
}
