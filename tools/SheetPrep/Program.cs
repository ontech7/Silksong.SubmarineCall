using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

const int Columns = 6;
const int Rows = 5;

if (args.Length < 4)
{
    Console.WriteLine("Usage: SheetPrep <generated image> <template_guide.png> <output.png> <preview.png>");
    return 1;
}

using var guide = new Bitmap(args[1]);
int width = guide.Width, height = guide.Height;
int cellWidth = width / Columns, cellHeight = height / Rows;

using var source = new Bitmap(args[0]);
bool hasAlpha = Pixels.HasTransparency(Pixels.Read(source));
Console.WriteLine($"Input {source.Width}x{source.Height}, alpha: {hasAlpha}. Template {width}x{height}.");

var pixels = Pixels.Read(Pixels.Resize(source, width, height));

if (!hasAlpha)
{
    var key = Pixels.CornerColor(pixels, width, height);
    if (key.R < 24 && key.G < 24 && key.B < 24)
    {
        Console.WriteLine("Black background: flood fill from the cell borders.");
        Background.RemoveBlack(pixels, width, height, cellWidth, cellHeight);
    }
    else
    {
        Console.WriteLine($"Background {key}: chroma key.");
        Background.RemoveChroma(pixels, width, height, key);
    }
}

var boxes = Pixels.FindBoxes(Pixels.Read(guide), width, cellWidth, cellHeight, Columns, Rows);
int clipped = 0;
foreach (var (cell, box) in boxes)
{
    double outside = Pixels.ClipToBox(pixels, width, cell, box);
    if (outside <= 0.03) continue;
    clipped++;
    Console.WriteLine($"  cell {cell.Y / cellHeight * Columns + cell.X / cellWidth:00}: {outside:P1} of the drawing is outside its box and gets cut");
}
Console.WriteLine(clipped == 0 ? "Every drawing fits its box." : $"{clipped} cells get cut.");

using (var output = Pixels.ToBitmap(pixels, width, height)) output.Save(args[2], ImageFormat.Png);
Pixels.SavePreview(pixels, width, height, cellWidth, cellHeight, args[3]);
Console.WriteLine($"Saved {args[2]} and {args[3]}");
return 0;

static class Pixels
{
    public static byte[] Read(Bitmap bitmap)
    {
        using var copy = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(copy))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height);
        }
        var data = copy.LockBits(new Rectangle(0, 0, copy.Width, copy.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var buffer = new byte[data.Stride * data.Height];
        Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);
        copy.UnlockBits(data);
        return buffer;
    }

    public static Bitmap ToBitmap(byte[] pixels, int width, int height)
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        bitmap.UnlockBits(data);
        return bitmap;
    }

    public static Bitmap Resize(Bitmap source, int width, int height)
    {
        var resized = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(resized);
        using var attributes = new ImageAttributes();
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingMode = CompositingMode.SourceCopy;
        attributes.SetWrapMode(WrapMode.TileFlipXY);
        g.DrawImage(source, new Rectangle(0, 0, width, height), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
        return resized;
    }

    public static bool HasTransparency(byte[] pixels)
    {
        for (int i = 3; i < pixels.Length; i += 4)
            if (pixels[i] < 250) return true;
        return false;
    }

    public static Color CornerColor(byte[] pixels, int width, int height)
    {
        var corners = new[] { (2, 2), (width - 3, 2), (2, height - 3), (width - 3, height - 3) }
            .Select(p => At(pixels, width, p.Item1, p.Item2))
            .ToList();
        int Median(Func<Color, int> channel) => corners.Select(channel).OrderBy(v => v).ElementAt(1);
        return Color.FromArgb(Median(c => c.R), Median(c => c.G), Median(c => c.B));
    }

    public static Color At(byte[] pixels, int width, int x, int y)
    {
        int o = (y * width + x) * 4;
        return Color.FromArgb(pixels[o + 3], pixels[o + 2], pixels[o + 1], pixels[o]);
    }

    public static List<(Rectangle Cell, Rectangle Box)> FindBoxes(byte[] guide, int width, int cellWidth, int cellHeight, int columns, int rows)
    {
        var result = new List<(Rectangle, Rectangle)>();
        for (int row = 0; row < rows; row++)
        for (int column = 0; column < columns; column++)
        {
            var cell = new Rectangle(column * cellWidth, row * cellHeight, cellWidth, cellHeight);
            int left = int.MaxValue, top = int.MaxValue, right = -1, bottom = -1;
            for (int y = cell.Top + 1; y < cell.Bottom - 1; y++)
            for (int x = cell.Left + 1; x < cell.Right - 1; x++)
            {
                var c = At(guide, width, x, y);
                if (c.R > 40 || c.G < 220 || c.B < 220) continue;
                left = Math.Min(left, x); top = Math.Min(top, y);
                right = Math.Max(right, x); bottom = Math.Max(bottom, y);
            }
            if (right >= 0) result.Add((cell, Rectangle.FromLTRB(left, top, right + 1, bottom + 1)));
        }
        return result;
    }

    public static double ClipToBox(byte[] pixels, int width, Rectangle cell, Rectangle box)
    {
        int inside = 0, outside = 0;
        for (int y = cell.Top; y < cell.Bottom; y++)
        for (int x = cell.Left; x < cell.Right; x++)
        {
            int alpha = (y * width + x) * 4 + 3;
            if (pixels[alpha] < 40) continue;
            if (box.Contains(x, y)) { inside++; continue; }
            outside++;
            pixels[alpha] = 0;
        }
        return inside + outside == 0 ? 0 : outside / (double)(inside + outside);
    }

    public static void SavePreview(byte[] pixels, int width, int height, int cellWidth, int cellHeight, string path)
    {
        using var preview = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var sheet = ToBitmap(pixels, width, height);
        using var g = Graphics.FromImage(preview);
        using var pen = new Pen(Color.FromArgb(90, 255, 255, 255));
        g.Clear(Color.FromArgb(74, 92, 108));
        g.DrawImage(sheet, 0, 0, width, height);
        for (int x = cellWidth; x < width; x += cellWidth) g.DrawLine(pen, x, 0, x, height);
        for (int y = cellHeight; y < height; y += cellHeight) g.DrawLine(pen, 0, y, width, y);
        preview.Save(path, ImageFormat.Png);
    }
}

static class Background
{
    public static void RemoveBlack(byte[] pixels, int width, int height, int cellWidth, int cellHeight)
    {
        const int Threshold = 3;
        const int SoftEdge = 14;

        int Brightness(int i) => Math.Max(pixels[i * 4], Math.Max(pixels[i * 4 + 1], pixels[i * 4 + 2]));

        var background = new bool[width * height];
        var queue = new Queue<int>();
        void Visit(int x, int y)
        {
            int i = y * width + x;
            if (background[i] || Brightness(i) > Threshold) return;
            background[i] = true;
            queue.Enqueue(i);
        }

        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y += cellHeight)
        {
            Visit(x, y);
            Visit(x, Math.Min(height - 1, y + cellHeight - 1));
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x += cellWidth)
        {
            Visit(x, y);
            Visit(Math.Min(width - 1, x + cellWidth - 1), y);
        }

        while (queue.Count > 0)
        {
            int i = queue.Dequeue();
            int x = i % width, y = i / width;
            if (x > 0) Visit(x - 1, y);
            if (x < width - 1) Visit(x + 1, y);
            if (y > 0) Visit(x, y - 1);
            if (y < height - 1) Visit(x, y + 1);
        }

        for (int i = 0; i < width * height; i++)
        {
            if (background[i]) { pixels[i * 4 + 3] = 0; continue; }

            int x = i % width, y = i / width;
            bool touchesBackground = (x > 0 && background[i - 1]) || (x < width - 1 && background[i + 1])
                                  || (y > 0 && background[i - width]) || (y < height - 1 && background[i + width]);
            int brightness = Brightness(i);
            pixels[i * 4 + 3] = touchesBackground && brightness <= SoftEdge
                ? (byte)(120 + 135 * (brightness - Threshold) / (SoftEdge - Threshold))
                : (byte)255;
        }
    }

    public static void RemoveChroma(byte[] pixels, int width, int height, Color key)
    {
        const double Transparent = 40;
        const double Opaque = 110;
        int[] keyChannels = { key.B, key.G, key.R };

        for (int i = 0; i < width * height; i++)
        {
            int o = i * 4;
            double distance = Math.Sqrt(
                Math.Pow(pixels[o + 2] - key.R, 2) + Math.Pow(pixels[o + 1] - key.G, 2) + Math.Pow(pixels[o] - key.B, 2));
            double alpha = Math.Clamp((distance - Transparent) / (Opaque - Transparent), 0, 1);

            if (alpha > 0 && alpha < 1)
                for (int c = 0; c < 3; c++)
                    pixels[o + c] = (byte)Math.Clamp((pixels[o + c] - keyChannels[c] * (1 - alpha)) / alpha, 0, 255);

            pixels[o + 3] = (byte)(alpha * 255);
        }
    }
}
