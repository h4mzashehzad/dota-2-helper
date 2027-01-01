using System.Text.Json;

namespace Helper;

readonly record struct Box(int X, int Y, int W, int H)
{
    public bool Fits(Pixels image) => X >= 0 && Y >= 0 && X + W <= image.Width && Y + H <= image.Height;
}

record Strip(double MinAspect, int Width, int Pitch, int CenterGap);
record Bar(int Slots, int Size, int Pitch, int CenterOffset, int Bottom);

// Panorama geometry in 1080-high units. Team strips grow away from the timer.
// The action bar is bottom-centered; scaling the entire frame horizontally shifts slots on ultrawide.
record Layout(Strip[] Draft, Bar[] Bars, double[] HudScales)
{
    public static Layout Load(string file)
    {
        var l = JsonSerializer.Deserialize<Layout>(File.ReadAllText(file));
        if (l is not { Draft.Length: >= 1 and <= 8, Bars.Length: >= 1 and <= 8, HudScales.Length: >= 1 and <= 16 }
            || l.Draft.Min(s => s.MinAspect) > 1.2
            || l.Draft.Any(s => s.Width is < 80 or > 150 || s.Pitch < s.Width || s.Pitch > 160 || s.CenterGap is < 180 or > 420)
            || l.Bars.Any(b => b.Slots is < 3 or > 8 || b.Size is < 32 or > 72 || b.Pitch < b.Size
                || b.Pitch > 84 || Math.Abs((long)b.CenterOffset) > 70 || b.Bottom is < 65 or > 145)
            || l.HudScales.Any(s => s is < .65 or > 1.25))
            throw new InvalidDataException("Invalid HUD geometry in layout.json.");
        return l;
    }

    public Box[] Portraits(int width, int height)
    {
        double scale = height / 1080d;
        var strip = Draft.Where(s => s.MinAspect <= (double)width / height).MaxBy(s => s.MinAspect)!;
        var boxes = new Box[10];
        for (int i = 0; i < 5; i++)
        {
            var inner = strip.CenterGap / 2d + i * strip.Pitch;
            var w = (int)Math.Round(strip.Width * scale);
            var h = (int)Math.Round(strip.Width * 9 / 16d * scale);
            boxes[4 - i] = new((int)Math.Round(width / 2d - (inner + strip.Pitch) * scale), (int)Math.Round(6 * scale), w, h);
            boxes[5 + i] = new((int)Math.Round(width / 2d + inner * scale), (int)Math.Round(6 * scale), w, h);
        }
        return boxes;
    }

    public static Box[] Buttons(int width, int height, Bar bar, double hudScale)
    {
        var boxes = new Box[bar.Slots];
        double scale = height / 1080d * hudScale;
        int size = (int)Math.Round(bar.Size * scale);
        for (int i = 0; i < boxes.Length; i++)
        {
            double offset = bar.CenterOffset + (i - (bar.Slots - 1) / 2d) * bar.Pitch - bar.Size / 2d;
            boxes[i] = new((int)Math.Round(width / 2d + offset * scale),
                height - (int)Math.Round((bar.Bottom + bar.Size / 2d) * scale), size, size);
        }
        return boxes;
    }
}
