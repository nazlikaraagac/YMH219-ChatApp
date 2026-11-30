using System.Drawing.Drawing2D;

namespace ChatApp.Core.UI;

/// <summary>
/// Retro 70s warm colour palette sampled from the user's reference image.
/// </summary>
public static class RetroPalette
{
    public static readonly Color Cream    = ColorTranslator.FromHtml("#F5EDEE");
    public static readonly Color SoftPink = ColorTranslator.FromHtml("#F19DC4");
    public static readonly Color Orchid   = ColorTranslator.FromHtml("#D68AC2");
    public static readonly Color Berry    = ColorTranslator.FromHtml("#DF4F88");
    public static readonly Color Crimson  = ColorTranslator.FromHtml("#C32C16");
    public static readonly Color Orange   = ColorTranslator.FromHtml("#E9510D");
    public static readonly Color Marigold = ColorTranslator.FromHtml("#F3AE3A");

    public static readonly Color Surface  = Color.FromArgb(255, 252, 252);
    public static readonly Color PlumInk  = Color.FromArgb(46, 20, 34);
    public static readonly Color MutedInk = Color.FromArgb(118, 72, 92);
    public static readonly Color Border   = Color.FromArgb(228, 174, 200);

    public static Color Blend(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return Color.FromArgb(
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = Math.Max(1, radius * 2);
        var path = new GraphicsPath();
        path.AddArc(r.X,         r.Y,          d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y,          d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d,   0, 90);
        path.AddArc(r.X,         r.Bottom - d, d, d,  90, 90);
        path.CloseFigure();
        return path;
    }
}
