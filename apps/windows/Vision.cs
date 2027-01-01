using System.Numerics;
using System.Text.Json.Serialization;

namespace Helper;

sealed record Pixels(int Width, int Height)
{
    public byte[] Data { get; init; } = new byte[checked(Width * Height * 4)];
}

[JsonConverter(typeof(JsonStringEnumConverter<Appearance>))]
enum Appearance { Unknown, Tentative, FullColor, Ability }
record Hit(string Region, int Slot, string Icon, double Score, Appearance Appearance = Appearance.Unknown);
record Reading(int Width, int Height, Hit[] Hits, string Geometry = "draft");

sealed class Icon
{
    public string Name { get; }
    public float[] Pattern { get; } = new float[Vision.Length];
    public Tone Tone { get; }
    public double Aspect { get; }

    public Icon(string name, Pixels image)
    {
        Name = name;
        Aspect = (double)image.Width / image.Height;
        Tone = Vision.Sample(image, new(0, 0, image.Width, image.Height), Pattern);
    }
}

// Grayscale shape identifies a hero even when dimmed. Spatial variation in RGB ratios
// separates full color from a uniformly tinted grayscale preview, even for blue heroes.
readonly record struct Tone(float Mean, float Contrast, float Chroma)
{
    public Appearance Compare(Tone reference, bool raised)
    {
        // A tentatively selected portrait is raised to the top edge. Its blue
        // wash can raise mean luminance, so brightness alone cannot classify it.
        if (raised && Chroma < .035f && (Contrast < reference.Contrast * .6f || Contrast < 18))
            return Appearance.Tentative;
        if (!raised && Mean >= reference.Mean * .66f && Contrast >= reference.Contrast * .56f
            && Chroma >= Math.Max(.028f, reference.Chroma * .48f)) return Appearance.FullColor;
        return Appearance.Unknown;
    }
}

static class Vision
{
    const int Grid = 10;
    public const int Length = Grid * Grid;

    public static Tone Sample(Pixels pixels, Box b, Span<float> values, bool color = true)
    {
        float total = 0, red = 0, blue = 0, squares = 0;
        int n = 0;
        var d = pixels.Data;
        // Box-filter each cell in normalized coordinates. A fixed one-pixel offset
        // over-blurs 720p icons while missing detail on the large reference images.
        Span<int> xs = stackalloc int[Grid * 3];
        Span<int> ys = stackalloc int[Grid * 3];
        for (int j = 0; j < xs.Length; j++)
        {
            double fraction = .10 + .80 * (j + .5) / xs.Length;
            xs[j] = (b.X + (int)(fraction * b.W)) * 4;
            ys[j] = (b.Y + (int)(fraction * b.H)) * pixels.Width * 4;
        }
        for (int y = 0; y < Grid; y++)
            for (int x = 0; x < Grid; x++)
            {
                int r = 0, g = 0, bl = 0;
                for (int v = y * 3; v < y * 3 + 3; v++)
                    for (int u = x * 3; u < x * 3 + 3; u++)
                    {
                        int i = ys[v] + xs[u];
                        r += d[i + 2]; g += d[i + 1]; bl += d[i];
                    }
                float sum = r + g + bl;
                if (color)
                {
                    float a = (r - g) / (sum + 108), c = (bl - g) / (sum + 108);
                    red += a;
                    blue += c;
                    squares += a * a + c * c;
                }
                values[n++] = sum / 27;
                total += sum / 27;
            }
        float mean = total / n, norm = 0;
        for (int i = 0; i < n; i++)
        {
            values[i] -= mean;
            norm += values[i] * values[i];
        }
        if (norm < n * 4) return default;
        float inv = 1 / MathF.Sqrt(norm);
        for (int i = 0; i < n; i++) values[i] *= inv;
        return new(mean, MathF.Sqrt(norm / n), MathF.Sqrt(Math.Max(0, (squares - (red * red + blue * blue) / n) / n)));
    }

    static float Similarity(ReadOnlySpan<float> a, float[] b)
    {
        int i = 0;
        float score = 0;
        for (; i <= Length - Vector<float>.Count; i += Vector<float>.Count)
            score += Vector.Dot(new Vector<float>(a[i..]), new Vector<float>(b, i));
        for (; i < Length; i++) score += a[i] * b[i];
        return score;
    }

    public static bool Supported(int width, int height) =>
        height is >= 600 and <= 4320 && width is >= 800 and <= 8192 && width >= height * 1.2 && width <= height * 3.6;

    public static Reading Analyze(Pixels frame, Layout layout, bool draft, List<Icon> icons)
    {
        if (!Supported(frame.Width, frame.Height)) throw new InvalidDataException("Unsupported aspect ratio.");
        if (draft)
        {
            var boxes = layout.Portraits(frame.Width, frame.Height);
            return new(frame.Width, frame.Height, Scan(frame, boxes, true, icons));
        }

        // Score an entire row before assigning ordinals. A single icon shared by
        // shifted layouts cannot establish which physical slot it occupies.
        var rows = new List<(string Geometry, Hit[] Hits, double Score)>();
        int known = icons.Select(i => i.Name).Distinct().Count();
        foreach (var bar in layout.Bars)
            foreach (var scale in layout.HudScales)
            {
                var boxes = Layout.Buttons(frame.Width, frame.Height, bar, scale);
                var hits = Scan(frame, boxes, false, icons);
                if (hits.Length == 0) continue;
                // In a four-slot row the middle icons can line up with a six-slot row.
                // Use GSI's template count only to break a near-tie with multiple matches.
                var support = known == bar.Slots && hits.Length >= 2 ? .12 : 0;
                rows.Add((FormattableString.Invariant($"{bar.Slots}@{scale}"), hits, hits.Sum(h => h.Score) + support));
            }
        if (rows.Count == 0) return new(frame.Width, frame.Height, [], "unresolved");
        var best = rows.MaxBy(r => r.Score);
        var plausible = rows.Where(r => r.Score >= best.Score - .07).ToArray();
        var agreed = best.Hits.Where(h => plausible.All(row => row.Hits.Any(o => o.Icon == h.Icon && o.Slot == h.Slot))).ToArray();
        return new(frame.Width, frame.Height, agreed, agreed.Length > 0 ? best.Geometry : "unresolved");
    }

    static Hit[] Scan(Pixels frame, Box[] boxes, bool draft, List<Icon> icons)
    {
        var hits = new List<Hit>();
        Span<float> sample = stackalloc float[Length];
        var scores = new (float Score, Tone Tone, int Y)[icons.Count];
        var raisedScores = draft ? new float[icons.Count] : [];
        for (int slot = 0; slot < boxes.Length; slot++)
        {
            var b = boxes[slot];
            Array.Clear(scores);
            Array.Clear(raisedScores);
            int step = Math.Max(1, (int)Math.Round(frame.Height / 540d));
            for (int x = -2; x <= 2; x++)
                for (int y = draft ? -3 : -2; y <= 2; y++)
                {
                    var box = b with { X = b.X + x * step, Y = draft && y == -3 ? 0 : b.Y + y * step };
                    if (!box.Fits(frame)) continue;
                    var tone = Sample(frame, box, sample, draft);
                    if (tone.Contrast < (draft ? 2 : 6)) continue;
                    for (int j = 0; j < icons.Count; j++)
                    {
                        var icon = icons[j];
                        if (draft && icon.Aspect < 1.3) continue;
                        var score = Similarity(sample, icon.Pattern);
                        if (draft && box.Y < b.Y * .5)
                            raisedScores[j] = Math.Max(raisedScores[j], score);
                        if (score > scores[j].Score) scores[j] = (score, tone, box.Y);
                    }
                }
            int first = -1;
            for (int j = 0; j < scores.Length; j++)
                if (scores[j].Score >= .82f && (first < 0 || scores[j].Score > scores[first].Score)) first = j;
            if (first < 0) continue;
            var winner = icons[first];
            float runnerUp = 0;
            for (int j = 0; j < scores.Length; j++)
                if (icons[j].Name != winner.Name) runnerUp = Math.Max(runnerUp, scores[j].Score);
            if (scores[first].Score - runnerUp < .08f) continue;
            var appearance = draft ? scores[first].Tone.Compare(winner.Tone, scores[first].Y < b.Y * .5) : Appearance.Ability;
            // Repeating patterns can make the shifted and unshifted crops nearly
            // interchangeable. Do not infer a lock from color alone mid-animation.
            if (appearance == Appearance.FullColor && scores[first].Score - raisedScores[first] < .02f)
                appearance = Appearance.Unknown;
            hits.Add(new(draft ? slot < 5 ? "left" : "right" : "bar", (draft ? slot % 5 : slot) + 1,
                winner.Name, Math.Round(scores[first].Score, 3), appearance));
        }
        return hits.Where(h => hits.Count(o => o.Icon == h.Icon) == 1).ToArray();
    }
}
