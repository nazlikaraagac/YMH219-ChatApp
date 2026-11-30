using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace ChatApp.Core.UI;

/// <summary>Rounded flat button styled with the retro palette.</summary>
public sealed class RetroButton : Control
{
    private static readonly Font BtnFont = new("Segoe UI Semibold", 9.5f);

    private bool  _hover;
    private bool  _pressed;
    private Color _baseColor = RetroPalette.Berry;
    private Color _textColor = RetroPalette.Surface;

    public RetroButton()
    {
        SetStyle(ControlStyles.UserPaint
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);

        BackColor = Color.Transparent;
        Cursor    = Cursors.Hand;
        Font      = BtnFont;
        Size      = new Size(116, 36);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BaseColor
    {
        get => _baseColor;
        set { _baseColor = value; Invalidate(); }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        _hover = _pressed = false;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true;  Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e)   { base.OnMouseUp(e); _pressed = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color fill = !Enabled
            ? RetroPalette.Blend(RetroPalette.Cream, _baseColor, 0.25)
            : _pressed ? RetroPalette.Blend(_baseColor, Color.Black, 0.14)
            : _hover   ? RetroPalette.Blend(_baseColor, Color.White, 0.16)
            : _baseColor;

        Color text = !Enabled
            ? RetroPalette.Blend(RetroPalette.MutedInk, RetroPalette.Cream, 0.35)
            : _textColor;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = RetroPalette.RoundedRect(rect, 9))
        using (var brush = new SolidBrush(fill))
            g.FillPath(brush, path);

        var tr = _pressed ? new Rectangle(0, 1, Width, Height) : ClientRectangle;
        TextRenderer.DrawText(g, Text, Font, tr, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
