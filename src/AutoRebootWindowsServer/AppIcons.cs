using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace AutoRebootWindowsServer;

internal static class AppIcons
{
    public static Icon LoadApplicationIcon()
    {
        try
        {
            var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (icon is not null)
            {
                return icon;
            }
        }
        catch
        {
            // Fall back to a drawn icon when the executable icon cannot be extracted.
        }

        return CreateFallbackIcon();
    }

    private static Icon CreateFallbackIcon()
    {
        using var bitmap = new Bitmap(64, 64);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var background = new LinearGradientBrush(
            new Rectangle(0, 0, 64, 64),
            Color.FromArgb(20, 184, 166),
            Color.FromArgb(37, 99, 235),
            45f);
        graphics.FillEllipse(background, 4, 4, 56, 56);

        using var arcPen = new Pen(Color.White, 6)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        graphics.DrawArc(arcPen, 18, 16, 30, 30, 35, 285);

        using var arrow = new SolidBrush(Color.White);
        var points = new[]
        {
            new PointF(47, 15),
            new PointF(56, 18),
            new PointF(49, 26)
        };
        graphics.FillPolygon(arrow, points);

        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
