using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace ChatApp.Core.UI;

/// <summary>
/// Top banner featuring wavy retro stripes inspired by the reference palette,
/// plus a clear connection/server status pill on the right.
/// </summary>
public sealed class GroovyHeader : Control
{
    private static readonly Font TitleFont  = new("Segoe UI Semibold", 17f);
    private static readonly Font SubFont    = new("Segoe UI", 9.5f);
    private static readonly Font StatusFont = new("Segoe UI Semibold", 9.5f);

    private string _title      = "GROOVY CHAT";
    private string _subtitle   = string.Empty;
    private string _statusText = "Disconnected";
    private Color  _statusColor = RetroPalette.Crimson;

    public GroovyHeader()
    {
        SetStyle(ControlStyles.UserPaint
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.ResizeRedraw, true);

        Dock   = DockStyle.Top;
        Height = 76;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string HeaderTitle { get => _title; set { _title = value; Invalidate(); } }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Subtitle { get => _subtitle; set { _subtitle = value; Invalidate(); } }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StatusText { get => _statusText; set { _statusText = value; Invalidate(); } }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color StatusColor { get => _statusColor; set { _statusColor = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bg = new SolidBrush(RetroPalette.Cream))
            g.FillRectangle(bg, ClientRectangle);

        // Decorative retro wavy stripes along the right/middle
        Color[] stripes =
        {
            RetroPalette.SoftPink,
            RetroPalette.Orchid,
            RetroPalette.Berry,
            RetroPalette.Crimson,
            RetroPalette.Orange,
            RetroPalette.Marigold
        };

        int bandW = 22;
        int startX = Width - 340;
        for (int i = 0; i < stripes.Length; i++)
        {
            int x = startX + i * bandW;
            using var path = new GraphicsPath();
            path.AddBezier(
                new Point(x, 0),
                new Point(x + 28, Height / 3),
                new Point(x - 18, (Height * 2) / 3),
                new Point(x + 12, Height));
            path.AddLine(x + 12 + bandW, Height, x + bandW, 0);
            path.CloseFigure();

            using var sb = new SolidBrush(Color.FromArgb(145, stripes[i]));
            g.FillPath(sb, path);
        }

        // Title & subtitle on the left
        TextRenderer.DrawText(g, _title, TitleFont, new Rectangle(20, 10, 420, 32), RetroPalette.PlumInk,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, _subtitle, SubFont, new Rectangle(22, 42, 460, 22), RetroPalette.MutedInk,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        // Status pill on the right
        var pill = new Rectangle(Width - 188, 20, 168, 34);
        using (var pillPath = RetroPalette.RoundedRect(pill, 17))
        using (var pillBg   = new SolidBrush(RetroPalette.Surface))
        using (var pillPen  = new Pen(_statusColor, 2f))
        {
            g.FillPath(pillBg, pillPath);
            g.DrawPath(pillPen, pillPath);
        }

        using (var dotBrush = new SolidBrush(_statusColor))
            g.FillEllipse(dotBrush, pill.X + 13, pill.Y + 11, 12, 12);

        TextRenderer.DrawText(g, _statusText, StatusFont,
            new Rectangle(pill.X + 30, pill.Y, pill.Width - 36, pill.Height),
            RetroPalette.PlumInk,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        // Bottom accent divider
        using var linePen = new Pen(RetroPalette.Border, 1.5f);
        g.DrawLine(linePen, 0, Height - 1, Width, Height - 1);
    }
}
