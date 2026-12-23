using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlessedLine.Desktop.Island;

/// <summary>
/// Runs the island next to the normal BlessedLine. Nothing is saved, no permission is asked for and
/// neither the startup entry nor application rules are touched.
/// </summary>
internal static class IslandTrial
{
    internal const string Argument = "--ada";
    internal const string MeasureArgument = "--ada-olc";
    internal const string FramesArgument = "--ada-kareler";

    internal static void Run()
    {
        using var only = new Mutex(true, @"Local\BlessedLine.Island", out var first);
        if (!first) return;
        var source = new IslandSource();
        source.Read();
        TextCatalog.Select(source.Settings.Language);
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        app.Run(new IslandWindow(source));
    }

    /// <summary>Opens and closes by itself and notes how smoothly and at what cost.</summary>
    internal static void Measure(string report)
    {
        var source = new IslandSource();
        source.Read();
        TextCatalog.Select(source.Settings.Language);
        var window = new IslandWindow(source) { Adjust = reading => reading with { Down = 4_200_000, Up = 350_000 } };
        var lines = new List<string>();
        var frames = new List<(double Gap, double Work)>();
        window.FrameDrawn += (gap, work) => frames.Add((gap, work));
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        async void Script(object sender, RoutedEventArgs e)
        {
            async Task Phase(string name, double seconds, Action? start = null)
            {
                process.Refresh();
                frames.Clear();
                var (cpu, kernel, clock) = (process.TotalProcessorTime, process.PrivilegedProcessorTime, System.Diagnostics.Stopwatch.StartNew());
                start?.Invoke();
                await Task.Delay(TimeSpan.FromSeconds(seconds));
                process.Refresh();
                var load = (process.TotalProcessorTime - cpu).TotalSeconds / clock.Elapsed.TotalSeconds * 100;
                var late = frames.Skip(1).Select(frame => frame.Gap * 1000).Order().ToArray();
                lines.Add($"{name}: cpu {load:0.0}% of one core (Windows itself {(process.PrivilegedProcessorTime - kernel).TotalSeconds / clock.Elapsed.TotalSeconds * 100:0.0}%), working set {process.WorkingSet64 / 1048576d:0} MiB, private {process.PrivateMemorySize64 / 1048576d:0} MiB, frames {frames.Count}" +
                    (late.Length == 0 ? "" : $", gap median {late[late.Length / 2]:0.0} ms, 95% {late[(int)(late.Length * 0.95)]:0.0} ms, worst {late[^1]:0.0} ms, prepare {frames.Average(frame => frame.Work) * 1000:0.0} ms"));
            }
            await Task.Delay(1500);
            await Phase("rest", 2);
            await Phase("open", 1.2, window.Unfold);
            await Phase("open, settling", 0.8);
            await Phase("open, still", 2);
            await Phase("close", 0.9, window.Fold);
            await Phase("open again", 1.2, window.Unfold);
            await Phase("close again", 0.9, window.Fold);
            await Phase("rest again", 3);
            File.WriteAllLines(report, lines);
            window.Close();
        }
        window.Loaded += Script;
        new Application { ShutdownMode = ShutdownMode.OnMainWindowClose }.Run(window);
    }

    /// <summary>Draws the opening and closing with made-up numbers, one picture per moment, to look at the motion closely.</summary>
    internal static void SaveFrames(string folder)
    {
        Directory.CreateDirectory(folder);
        TextCatalog.Select("tr");
        foreach (var (name, reading) in new (string, IslandReading)[]
        {
            ("normal", new(3_400_000, 210_000, 642_470_000, 1_000_000_000, IslandMood.Calm, "Ev Wi-Fi")),
            ("uyari", new(620_000, 1_900_000, 931_000_000, 1_000_000_000, IslandMood.Warning, "Ev Wi-Fi")),
            ("dolu", new(0, 0, 2_486_000_000, 2_000_000_000, IslandMood.Full, "Telefon"))
        })
        {
            var view = new IslandView();
            view.Show(reading);
            view.ShowPing(12);
            using (var icon = ApplicationIcon.Stock(2))
                view.ShowApps([new("Chrome", "418,20 MB", ApplicationIcon.Image(icon)), new("Steam", "96,75 MB", ApplicationIcon.Image(icon)), new("Discord", "12,08 MB", ApplicationIcon.Image(icon))]);
            var wall = new DrawingVisual();
            using (var draw = wall.RenderOpen())
            {
                draw.DrawRectangle(name == "uyari" ? Brushes.White : name == "dolu" ? new SolidColorBrush(Color.FromRgb(28, 28, 30)) : new LinearGradientBrush(Color.FromRgb(238, 190, 170), Color.FromRgb(96, 130, 214), 60), null, new(0, 0, 460, 560));
                if (name == "normal") for (var i = 0; i < 9; i++) draw.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb((byte)(60 + i * 20), (byte)(200 - i * 14), (byte)(120 + i * 13))), null, new(40 + i % 3 * 140, 60 + i / 3 * 160, 96, 96), 20, 20);
                for (var i = 0; i < 28; i++) draw.DrawText(new FormattedText("Arkadaki pencerenin yazıları camın altından böyle görünür, kenarda bükülür", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 13, name == "dolu" ? Brushes.White : Brushes.Black, 1.5), new(12, 6 + i * 20));
            }
            view.Fit(1.5);
            var picture = new RenderTargetBitmap(690, 840, 144, 144, PixelFormats.Pbgra32);
            picture.Render(wall);
            var behind = new int[690 * 840];
            picture.CopyPixels(behind, 690 * 4, 0);
            view.Backdrop = new(690, 840);
            view.Backdrop.Fill(behind);
            view.Measure(new(460, 560));
            view.Arrange(new(0, 0, 460, 560));
            view.UpdateLayout();
            view.Rest();
            if (name == "normal")
                foreach (var choice in Enum.GetValues<CompactView>())
                {
                    view.Compactness = choice;
                    view.Rest();
                    view.UpdateLayout();
                    var small = new RenderTargetBitmap(690, 90, 144, 144, PixelFormats.Pbgra32);
                    small.Render(wall);
                    small.Render(view);
                    using var file = File.Create(Path.Combine(folder, $"kucuk-{(int)choice}.png"));
                    Encode(small, file);
                }
            view.Compactness = CompactView.Quota;
            view.Rest();
            if (name == "normal")
            {
                // The pointer comes and goes.
                for (var moment = 0; moment <= 130; moment++)
                {
                    if (moment == 5) view.Hovering = true;
                    if (moment == 75) view.Hovering = false;
                    view.Advance(1 / 120d);
                    if (moment % 5 != 0) continue;
                    view.UpdateLayout();
                    var small = new RenderTargetBitmap(690, 90, 144, 144, PixelFormats.Pbgra32);
                    small.Render(wall);
                    small.Render(view);
                    using var file = File.Create(Path.Combine(folder, $"fare-{moment * 1000 / 120:0000}.png"));
                    Encode(small, file);
                }
                view.Rest();
                view.Details = false;
                view.Hovering = true;
                view.Rest();
                view.UpdateLayout();
                var plain = new RenderTargetBitmap(690, 90, 144, 144, PixelFormats.Pbgra32);
                plain.Render(wall);
                plain.Render(view);
                using (var file = File.Create(Path.Combine(folder, "fare-kapali.png"))) Encode(plain, file);
                view.Hovering = false;
                view.Details = true;
                view.Rest();
            }
            const double step = 1 / 120d;
            for (var frame = 0; frame <= 264; frame++)
            {
                if (frame == 6) view.Shape.Open();
                if (frame == 198) view.Shape.Close();
                view.Advance(step);
                if (!view.Shape.Moving) view.Rest();
                if (frame % 6 != 0 || name != "normal" && frame != 192) continue;
                view.UpdateLayout();
                var shot = new RenderTargetBitmap(690, 840, 144, 144, PixelFormats.Pbgra32);
                shot.Render(wall);
                shot.Render(view);
                using var file = File.Create(Path.Combine(folder, $"{name}-{frame * 1000 / 120:0000}.png"));
                Encode(shot, file);
            }
        }
    }

    private static void Encode(BitmapSource picture, Stream output)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        encoder.Save(output);
    }
}
