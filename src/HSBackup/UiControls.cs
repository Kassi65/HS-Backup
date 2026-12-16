using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HubeSoft.Backup
{
    /// <summary>Hilfsfunktionen zum Zeichnen.</summary>
    internal static class Draw
    {
        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Karte: Fensterhintergrund, darauf abgerundete Fläche mit feinem Rand.</summary>
        public static void Card(Graphics g, Rectangle bounds, Palette p, int radius)
        {
            g.Clear(p.Back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1.5f, bounds.Height - 1.5f);
            using (GraphicsPath path = RoundedRect(r, radius))
            using (var fill = new SolidBrush(p.Card))
            using (var pen = new Pen(p.CardBorder))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
        }
    }

    /// <summary>Karte als Panel (für Inhalte, die den Platz füllen).</summary>
    internal sealed class CardPanel : Panel
    {
        private Palette palette = Palette.Light;

        public CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        public int Radius { get; set; } = 8;

        public Palette Palette
        {
            get => palette;
            set { palette = value; BackColor = value.Card; Invalidate(); }
        }

        protected override void OnPaintBackground(PaintEventArgs e) => Draw.Card(e.Graphics, ClientRectangle, palette, Radius);
    }

    /// <summary>Karte als Raster (TableLayoutPanel) – passt ihre Höhe automatisch dem Inhalt an.</summary>
    internal sealed class CardTable : TableLayoutPanel
    {
        private Palette palette = Palette.Light;

        public CardTable()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        public int Radius { get; set; } = 8;

        public Palette Palette
        {
            get => palette;
            set { palette = value; BackColor = value.Card; Invalidate(); }
        }

        protected override void OnPaintBackground(PaintEventArgs e) => Draw.Card(e.Graphics, ClientRectangle, palette, Radius);
    }

    /// <summary>Kopfbereich mit Farbverlauf, Programmsymbol, Titel und Untertitel.</summary>
    internal sealed class HeaderBanner : Control
    {
        private Palette palette = Palette.Light;

        public HeaderBanner()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            AccessibleRole = AccessibleRole.StaticText;
        }

        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public Image Logo { get; set; }
        public Font TitleFont { get; set; }
        public Font SubtitleFont { get; set; }
        public int Gap { get; set; } = 12;

        public Palette Palette
        {
            get => palette;
            set { palette = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = ClientRectangle;
            if (r.Width <= 0 || r.Height <= 0) return;

            if (palette.IsHighContrast)
            {
                g.Clear(palette.HeaderStart);
                using (var pen = new Pen(palette.Text)) g.DrawLine(pen, 0, r.Bottom - 1, r.Right, r.Bottom - 1);
            }
            else
            {
                using (var brush = new LinearGradientBrush(r, palette.HeaderStart, palette.HeaderEnd, LinearGradientMode.Horizontal))
                    g.FillRectangle(brush, r);
            }

            int x = Padding.Left;
            if (Logo != null)
            {
                int size = Logo.Height;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(Logo, new Rectangle(x, (r.Height - size) / 2, size, size));
                x += size + Gap;
            }

            Font tf = TitleFont ?? Font, sf = SubtitleFont ?? Font;
            Size ts = TextRenderer.MeasureText(g, Title, tf, Size.Empty, TextFormatFlags.NoPadding);
            Size ss = TextRenderer.MeasureText(g, Subtitle, sf, Size.Empty, TextFormatFlags.NoPadding);
            int top = (r.Height - ts.Height - ss.Height - 2) / 2;
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, Title, tf, new Rectangle(x, top, r.Width - x - Padding.Right, ts.Height), palette.HeaderText, flags);
            TextRenderer.DrawText(g, Subtitle, sf, new Rectangle(x, top + ts.Height + 2, r.Width - x - Padding.Right, ss.Height), palette.HeaderSubText, flags);
        }
    }

    /// <summary>
    /// Große Ablagefläche, die bei leerer Liste angezeigt wird. Per Klick, Eingabe- oder Leertaste
    /// öffnet sie die Dateiauswahl (Ereignis <see cref="Activated"/>).
    /// </summary>
    internal sealed class DropZone : Control
    {
        private Palette palette = Palette.Light;
        private bool hot, dragOver;

        public DropZone()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
        }

        public event EventHandler Activated;

        public string MainText { get; set; } = "";
        public string SubText { get; set; } = "";
        public Font MainFont { get; set; }
        public int Radius { get; set; } = 8;

        public Palette Palette
        {
            get => palette;
            set { palette = value; Invalidate(); }
        }

        /// <summary>Hervorhebung, während Dateien über die Fläche gezogen werden.</summary>
        public bool IsDragTarget
        {
            get => dragOver;
            set { if (dragOver != value) { dragOver = value; Invalidate(); } }
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Activated?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                Activated?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(palette.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Fläche immer leicht eingefärbt; kräftiger Rand bei Maus, Ziehen oder Tastaturfokus
            bool active = hot || dragOver || (Focused && ShowFocusCues);
            var r = new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);
            using (GraphicsPath path = Draw.RoundedRect(r, Radius))
            {
                using (var fill = new SolidBrush(palette.DropHover)) g.FillPath(fill, path);
                using (var pen = new Pen(active ? palette.Accent : palette.DropBorder, active ? 2.5f : 1.5f))
                {
                    if (!active) pen.DashStyle = DashStyle.Dash;
                    g.DrawPath(pen, path);
                }
            }

            // Symbol: Kreis mit Pfeil nach unten (Ablegen)
            Font mf = MainFont ?? Font;
            int lineH = TextRenderer.MeasureText("Ag", mf).Height;
            int subH = TextRenderer.MeasureText("Ag", Font).Height;
            int icon = Math.Max(24, lineH * 2);
            int total = icon + lineH + subH + lineH / 2 + 6;
            int top = Math.Max(4, (Height - total) / 2);
            var iconRect = new RectangleF((Width - icon) / 2f, top, icon, icon);
            using (var pen = new Pen(palette.DropAccent, Math.Max(2f, icon / 14f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawEllipse(pen, iconRect);
                float cx = iconRect.Left + icon / 2f;
                g.DrawLine(pen, cx, iconRect.Top + icon * 0.26f, cx, iconRect.Top + icon * 0.70f);
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - icon * 0.18f, iconRect.Top + icon * 0.52f),
                    new PointF(cx, iconRect.Top + icon * 0.70f),
                    new PointF(cx + icon * 0.18f, iconRect.Top + icon * 0.52f),
                });
            }

            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            int y = top + icon + lineH / 2;
            TextRenderer.DrawText(g, MainText, mf, new Rectangle(0, y, Width, lineH), palette.Text, flags);
            TextRenderer.DrawText(g, SubText, Font, new Rectangle(0, y + lineH + 4, Width, subH), palette.SubtleText, flags);

            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5), palette.Text, palette.Card);
        }

        protected override AccessibleObject CreateAccessibilityInstance() => new DropZoneAccessible(this);

        private sealed class DropZoneAccessible : ControlAccessibleObject
        {
            private readonly DropZone owner;
            public DropZoneAccessible(DropZone owner) : base(owner) { this.owner = owner; }
            public override AccessibleRole Role => AccessibleRole.PushButton;
            public override string DefaultAction => HubeSoft.Design.DesignTexte.T("Knopf_Druecken");
            public override void DoDefaultAction() => owner.Activated?.Invoke(owner, EventArgs.Empty);
        }
    }

    /// <summary>Schmaler Fortschrittsbalken in der Akzentfarbe (für Screenreader als Fortschrittsanzeige erkennbar).</summary>
    internal sealed class SlimProgressBar : Control
    {
        private Palette palette = Palette.Light;
        private int value, maximum = 100;

        public SlimProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        public Palette Palette
        {
            get => palette;
            set { palette = value; Invalidate(); }
        }

        public int Maximum
        {
            get => maximum;
            set { maximum = Math.Max(1, value); Invalidate(); }
        }

        public int Value
        {
            get => value;
            set
            {
                this.value = Math.Max(0, Math.Min(maximum, value));
                Invalidate();
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? palette.Back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float radius = Height / 2f;
            var track = new RectangleF(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Draw.RoundedRect(track, radius))
            using (var brush = new SolidBrush(palette.Track))
            {
                g.FillPath(brush, path);
                if (palette.IsHighContrast) using (var pen = new Pen(palette.Text)) g.DrawPath(pen, path);
            }
            if (value <= 0) return;
            var fill = new RectangleF(0, 0, Math.Max(Height, (Width - 1) * (float)value / maximum), Height - 1);
            using (GraphicsPath path = Draw.RoundedRect(fill, radius))
            using (var brush = new SolidBrush(palette.Accent))
                g.FillPath(brush, path);
        }

        protected override AccessibleObject CreateAccessibilityInstance() => new ProgressAccessible(this);

        private sealed class ProgressAccessible : ControlAccessibleObject
        {
            private readonly SlimProgressBar owner;
            public ProgressAccessible(SlimProgressBar owner) : base(owner) { this.owner = owner; }
            public override AccessibleRole Role => AccessibleRole.ProgressBar;
            public override string Value
            {
                get => $"{(int)Math.Round(100.0 * owner.value / owner.maximum)} %";
                set { }
            }
        }
    }

    /// <summary>
    /// ListView mit Doppelpufferung (kein Flackern beim selbst gezeichneten Inhalt). Die freie Fläche
    /// unter der letzten Zeile wird nachträglich mit der Hintergrundfarbe übermalt, weil Windows dort
    /// sonst senkrechte Spaltenlinien zeichnet.
    /// </summary>
    internal sealed class SmoothListView : ListView
    {
        private const int WM_PAINT = 0x000F;

        public SmoothListView()
        {
            DoubleBuffered = true;
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WM_PAINT || View != View.Details || Items.Count == 0) return;

            // Beim Entfernen von Einträgen kann Windows neu zeichnen, während die verwaltete Liste und das
            // Steuerelement noch nicht übereinstimmen – dann fehlt der letzte Eintrag (null bzw. Ausnahme).
            int bottom;
            try
            {
                ListViewItem last = Items[Items.Count - 1];
                if (last == null || last.ListView != this) return;
                bottom = last.Bounds.Bottom;
            }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            if (bottom >= ClientSize.Height) return;
            using (Graphics g = CreateGraphics())
            using (var brush = new SolidBrush(BackColor))
                g.FillRectangle(brush, 0, bottom, ClientSize.Width, ClientSize.Height - bottom);
        }
    }
}
