using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace PocketArchive.Tray;

internal static class BrandIcon
{
    private static readonly Color Navy = Color.FromArgb(8, 40, 95);
    private static readonly Color Gold = Color.FromArgb(246, 181, 31);

    public static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(64, 64);
        using var graphics = Graphics.FromImage(bitmap);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var background = RoundedRect(new RectangleF(2, 2, 60, 60), 12);
        using var navyBrush = new SolidBrush(Navy);
        graphics.FillPath(navyBrush, background);

        using var paFont = new Font("Segoe UI", 30, FontStyle.Bold, GraphicsUnit.Pixel);
        using var whiteBrush = new SolidBrush(Color.White);

        graphics.DrawString("P", paFont, whiteBrush, new PointF(10, 8));
        graphics.DrawString("A", paFont, whiteBrush, new PointF(26, 22));

        using var goldBrush = new SolidBrush(Gold);
        graphics.FillRoundedRectangle(goldBrush, new RectangleF(31, 43, 24, 10), 3);
        graphics.FillRoundedRectangle(goldBrush, new RectangleF(35, 39, 16, 2.5f), 1.25f);
        graphics.FillRoundedRectangle(goldBrush, new RectangleF(37, 35.5f, 12, 2.5f), 1.25f);

        var hIcon = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(hIcon);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();

        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }

    private static void FillRoundedRectangle(
        this Graphics graphics,
        Brush brush,
        RectangleF bounds,
        float radius)
    {
        using var path = RoundedRect(bounds, radius);
        graphics.FillPath(brush, path);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
