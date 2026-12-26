// Ostrov.exe --selftest <dir>: shows the island with sample data, saves each page as PNG
// (on a sample wallpaper, so translucency shows) and exits. Used by CI on a real Windows.
// Settings go to <dir>/home, never to the user's own.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ostrov.Core;
using Ostrov.Island;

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
            await Task.Delay(800);
            foreach (var lang in new[] { "ru", "en" })
            {
                Config.Set("language", lang, save: false);
                foreach (var shot in Shots())
                {
                    shot.Setup(island);
                    island.Update();
                    await Task.Delay(900);                 // springs settle
                    var file = Path.Combine(dir, $"{lang}-{shot.Name}.png");
                    Save(island, file);
                    results.Add($"ok {lang}-{shot.Name} mode={island.Mode} pill={island.PillSize.Width:0}x{island.PillSize.Height:0}");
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

    sealed record Shot(string Name, Action<IslandWindow> Setup);

    static IEnumerable<Shot> Shots()
    {
        yield return new Shot("idle", _ => { });
    }

    // the window's content on a sample wallpaper, at 2x
    static void Save(IslandWindow island, string file)
    {
        var root = (FrameworkElement)island.Content;
        double wd = island.ActualWidth, ht = island.ActualHeight;
        const double scale = 2;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var wall = new LinearGradientBrush(Color.FromRgb(0x3a, 0x2f, 0x6e), Color.FromRgb(0xe0, 0x8a, 0x5a), 0);
            dc.DrawRectangle(wall, null, new Rect(0, 0, wd, ht));
            dc.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top },
                             null, new Rect(0, 0, wd, ht));
        }
        var bmp = new RenderTargetBitmap((int)(wd * scale), (int)(ht * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(file);
        enc.Save(fs);
    }
}
