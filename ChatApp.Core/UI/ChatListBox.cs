using System.Drawing.Drawing2D;
using ChatApp.Core.Models;

namespace ChatApp.Core.UI;

/// <summary>Owner-drawn chat list rendering timestamped, colour-coded message cards.</summary>
public sealed class ChatListBox : ListBox
{
    private static readonly Font TimeFont   = new("Consolas", 8.5f);
    private static readonly Font SenderFont = new("Segoe UI Semibold", 9.5f);
    private static readonly Font BodyFont   = new("Segoe UI", 9.5f);

    public ChatListBox()
    {
        DrawMode       = DrawMode.OwnerDrawVariable;
        BorderStyle    = BorderStyle.None;
        BackColor      = RetroPalette.Surface;
        IntegralHeight = false;
        DoubleBuffered = true;
        SelectionMode  = SelectionMode.None;
    }

    protected override void OnMeasureItem(MeasureItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count || Items[e.Index] is not ChatMessage msg)
        {
            e.ItemHeight = 32;
            return;
        }

        int textWidth = Math.Max(140, ClientSize.Width - 60);
        var measured = TextRenderer.MeasureText(msg.Text, BodyFont, new Size(textWidth, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        e.ItemHeight = Math.Max(54, measured.Height + 38);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count || Items[e.Index] is not ChatMessage msg)
            return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bg = new SolidBrush(RetroPalette.Surface))
            g.FillRectangle(bg, e.Bounds);

        Color cardBg, accent;
        string header;

        switch (msg.Kind)
        {
            case ChatMessageKind.Private:
                cardBg = RetroPalette.Blend(RetroPalette.Surface, RetroPalette.Orchid, 0.28);
                accent = RetroPalette.Berry;
                header = $"PM  {msg.Sender} \u2192 {msg.Recipient}";
                break;
            case ChatMessageKind.System:
                cardBg = RetroPalette.Blend(RetroPalette.Surface, RetroPalette.Marigold, 0.22);
                accent = RetroPalette.Marigold;
                header = "SYSTEM";
                break;
            case ChatMessageKind.Error:
                cardBg = RetroPalette.Blend(RetroPalette.Surface, RetroPalette.Crimson, 0.16);
                accent = RetroPalette.Crimson;
                header = "ERROR";
                break;
            default:
                if (msg.IsOwn)
                {
                    cardBg = RetroPalette.Blend(RetroPalette.Surface, RetroPalette.SoftPink, 0.30);
                    accent = RetroPalette.Berry;
                }
                else
                {
                    cardBg = RetroPalette.Blend(RetroPalette.Surface, RetroPalette.Cream, 0.85);
                    accent = RetroPalette.Orange;
                }
                header = msg.Sender;
                break;
        }

        var card = new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 4, Math.Max(40, e.Bounds.Width - 16), e.Bounds.Height - 8);
        using (var path = RetroPalette.RoundedRect(card, 8))
        using (var fill = new SolidBrush(cardBg))
        using (var pen  = new Pen(RetroPalette.Blend(accent, RetroPalette.Surface, 0.55), 1f))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        // Left colour bar
        using (var bar = new SolidBrush(accent))
            g.FillRectangle(bar, card.X + 2, card.Y + 6, 4, Math.Max(8, card.Height - 12));

        // Sender / tag + timestamp
        TextRenderer.DrawText(g, header, SenderFont,
            new Rectangle(card.X + 14, card.Y + 4, card.Width - 96, 18),
            accent == RetroPalette.Marigold ? RetroPalette.Orange : accent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(g, msg.TimeText, TimeFont,
            new Rectangle(card.Right - 78, card.Y + 4, 68, 18),
            RetroPalette.MutedInk,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        // Message body
        TextRenderer.DrawText(g, msg.Text, BodyFont,
            new Rectangle(card.X + 14, card.Y + 22, card.Width - 24, card.Height - 26),
            RetroPalette.PlumInk,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
}
