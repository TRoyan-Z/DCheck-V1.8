using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

class SkeuoButton : Button
{
    Color baseColor;
    bool hover = false;

    public SkeuoButton(string text, Point loc, Size sz, Color color)
    {
        Text = text; Location = loc; Size = sz; baseColor = color;
        ForeColor = Color.White; FlatStyle = FlatStyle.Flat;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        MouseEnter += (s, e) => { hover = true; Invalidate(); };
        MouseLeave += (s, e) => { hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color top = ControlPaint.Light(baseColor, hover ? 0.35f : 0.2f);
        Color bot = ControlPaint.Dark(baseColor, 0.25f);
        if (!Enabled) { top = Color.Gray; bot = Color.DimGray; }

        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var br = new LinearGradientBrush(r, top, bot, 90f)) g.FillRectangle(br, r);
        using (var gloss = new LinearGradientBrush(new Rectangle(0, 0, Width, Height / 2), Color.FromArgb(80, 255, 255, 255), Color.FromArgb(10, 255, 255, 255), 90f))
            g.FillRectangle(gloss, 1, 1, Width - 2, Height / 2);

        g.DrawRectangle(new Pen(Color.FromArgb(25, 28, 32)), r);
        TextRenderer.DrawText(g, Text, Font, r, Enabled ? ForeColor : Color.LightGray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class SkeuoProgress : Control
{
    int val = 0;
    public int Value { get { return val; } }
    public SkeuoProgress() { DoubleBuffered = true; }
    public void SetProgress(int v) { val = Math.Min(100, Math.Max(0, v)); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var bg = new LinearGradientBrush(r, Color.FromArgb(22, 25, 30), Color.FromArgb(45, 50, 58), 90f))
            g.FillRectangle(bg, r);

        int fillW = (int)((Width - 2) * (val / 100.0));
        if (fillW > 0)
        {
            Rectangle fr = new Rectangle(1, 1, fillW, Height - 2);
            using (var fg = new LinearGradientBrush(fr, Color.FromArgb(95, 235, 130), Color.FromArgb(28, 155, 65), 90f))
                g.FillRectangle(fg, fr);
            using (var gloss = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                g.FillRectangle(gloss, 1, 1, fillW, (Height - 2) / 2);
        }
        g.DrawRectangle(new Pen(Color.FromArgb(90, 100, 115)), r);
        TextRenderer.DrawText(g, val + "%", new Font("Segoe UI", 9f, FontStyle.Bold), r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class OverlayForm : Form
{
    public bool FadingOut = false;
    public double FadeAlpha = 1.0;

    public OverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        BackColor = Color.Black;
        Opacity = 0.85;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) FadingOut = true; };
    }
}

static class DCheckEffects
{
    public static bool ShowBorderlessWarning(Form owner)
    {
        DCheckForm.Beep(440, 120); DCheckForm.Beep(330, 180);
        Form w = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            Size = new Size(480, 235),
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.FromArgb(0, 102, 180),
            ForeColor = Color.White,
            ShowInTaskbar = false
        };

        w.Paint += (s, e) =>
        {
            using (var p = new Pen(Color.FromArgb(120, 195, 255), 2))
                e.Graphics.DrawRectangle(p, 1, 1, w.Width - 3, w.Height - 3);
        };

        Label title = new Label
        {
            Text = "ВНИМАНИЕ!",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            Location = new Point(25, 22),
            AutoSize = true
        };

        Label desc = new Label
        {
            Text = "Будет выполнено форматирование диска для выявления скорости передачи данных и размера диска!",
            Font = new Font("Segoe UI", 10.5f),
            Location = new Point(25, 65),
            Size = new Size(430, 75)
        };

        bool allow = false;
        Button btnRun = new Button
        {
            Text = "Выполнить в любом случае",
            Location = new Point(105, 168),
            Size = new Size(220, 36),
            BackColor = Color.FromArgb(0, 72, 130),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        btnRun.Click += (s, e) => { DCheckForm.Beep(950, 40); allow = true; w.Close(); };

        Button btnCancel = new Button
        {
            Text = "Не выполнять",
            Location = new Point(335, 168),
            Size = new Size(120, 36),
            BackColor = Color.White,
            ForeColor = Color.Black,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        btnCancel.Click += (s, e) => { DCheckForm.Beep(500, 40); w.Close(); };

        w.Controls.Add(title);
        w.Controls.Add(desc);
        w.Controls.Add(btnRun);
        w.Controls.Add(btnCancel);
        w.ShowDialog(owner);
        return allow;
    }
    public static bool CheckEasterEgg(Form owner, string input)
    {
        string c = input.ToUpperInvariant();
        if (c == "HESOYAM") { PlayHesoyamAnimation(); return true; }
        if (c == "42") { Play42Animation(); return true; }
        if (c.Contains("КОФЕ") || c.Contains("COFFEE") || c.Contains("DONATE")) { PlayDonateAnimation(); return true; }
        return false;
    }

    static void PlayHesoyamAnimation()
    {
        DCheckForm.Beep(523, 80); DCheckForm.Beep(659, 80); DCheckForm.Beep(1046, 200);
        OverlayForm ov = new OverlayForm();
        int step = 0;
        Timer t = new Timer { Interval = 16 };
        StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        ov.Paint += (s, e) =>
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float p = Math.Min(1f, step / 45f);
            int rx = ov.Width - 290;

            int money = (int)(250000 * p);
            using (var fMoney = new Font("Impact", 26f))
                g.DrawString("$" + money.ToString("D8"), fMoney, Brushes.LimeGreen, rx, 25);

            // Здоровье (красная шкала)
            g.FillRectangle(Brushes.Black, rx, 75, 244, 22);
            g.FillRectangle(Brushes.Crimson, rx + 2, 77, (int)(240 * p), 18);

            // Броня (белая шкала)
            g.FillRectangle(Brushes.Black, rx, 104, 244, 22);
            g.FillRectangle(Brushes.WhiteSmoke, rx + 2, 106, (int)(240 * p), 18);

            using (var fCenter = new Font("Impact", 38f))
                g.DrawString("СИЛА ГАЗЯВЫ!", fCenter, Brushes.Lime, ov.ClientRectangle, sf);

            using (var fHint = new Font("Segoe UI", 9.5f))
                g.DrawString("[ ESC — закрыть ]", fHint, Brushes.Gray, 20, ov.Height - 35);
        };

        t.Tick += (s, e) =>
        {
            step++;
            if (step > 120) ov.FadingOut = true;
            if (ov.FadingOut)
            {
                ov.FadeAlpha -= 0.05;
                if (ov.FadeAlpha <= 0) { t.Stop(); ov.Close(); return; }
                ov.Opacity = 0.85 * ov.FadeAlpha;
            }
            ov.Invalidate();
        };
        t.Start();
        ov.ShowDialog();
    }

    static void Play42Animation()
    {
        DCheckForm.Beep(880, 90); DCheckForm.Beep(1174, 150);
        OverlayForm ov = new OverlayForm();
        Random rnd = new Random();
        List<PointF> stars = new List<PointF>();
        List<float> speeds = new List<float>();
        int sw = Screen.PrimaryScreen.Bounds.Width;
        int sh = Screen.PrimaryScreen.Bounds.Height;

        for (int i = 0; i < 140; i++)
        {
            stars.Add(new PointF(rnd.Next(sw), rnd.Next(sh)));
            speeds.Add(2.5f + (float)rnd.NextDouble() * 6f);
        }

        int step = 0;
        Timer t = new Timer { Interval = 16 };
        StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        ov.Paint += (s, e) =>
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int alpha = (int)(255 * Math.Max(0, Math.Min(1, ov.FadeAlpha)));

            using (var sb = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
            {
                for (int i = 0; i < stars.Count; i++)
                    g.FillEllipse(sb, stars[i].X, stars[i].Y, 4, 4);

                using (var f = new Font("Segoe UI", 22f, FontStyle.Bold))
                    g.DrawString("42 — Ответ на главный вопрос жизни, вселенной\nи реального объёма диска.", f, sb, ov.ClientRectangle, sf);
            }
        };

        t.Tick += (s, e) =>
        {
            step++;
            for (int i = 0; i < stars.Count; i++)
            {
                float nx = stars[i].X + speeds[i];
                if (nx > ov.Width) nx = 0;
                stars[i] = new PointF(nx, stars[i].Y);
            }
            if (step > 110) ov.FadingOut = true;
            if (ov.FadingOut)
            {
                ov.FadeAlpha -= 0.04;
if (ov.FadeAlpha <= 0) { t.Stop(); ov.Close(); return; }
ov.Opacity = 0.88 * ov.FadeAlpha;
}
ov.Invalidate();
};
t.Start();
ov.ShowDialog();
}
static void PlayDonateAnimation()
{
DCheckForm.Beep(587, 80); DCheckForm.Beep(784, 80); DCheckForm.Beep(1174, 180);
string url = string.Concat("https://", "dalink.to/", "troyan_z");
OverlayForm ov = new OverlayForm();
int step = 0;
Timer t = new Timer { Interval = 16 };
StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
ov.Paint += (s, e) =>
{
Graphics g = e.Graphics;
g.SmoothingMode = SmoothingMode.AntiAlias;
int cx = ov.Width / 2, cy = ov.Height / 2;
float raw = Math.Min(1f, step / 22f);
float scale = 1f - (float)Math.Pow(1f - raw, 3);
int w = (int)(540 * scale), h = (int)(270 * scale);
if (w < 20 || h < 20) return;
Rectangle card = new Rectangle(cx - w / 2, cy - h / 2, w, h);
using (var br = new LinearGradientBrush(card, Color.FromArgb(255, 155, 10), Color.FromArgb(225, 80, 0), 45f))
g.FillRectangle(br, card);
using (var pen = new Pen(Color.White, 3f))
g.DrawRectangle(pen, card);
if (scale >= 0.85f)
{
// Логотип DonationAlerts (DA)
g.FillEllipse(Brushes.White, cx - 30, card.Y + 18, 60, 60);
using (var fLogo = new Font("Impact", 21f))
g.DrawString("DA", fLogo, Brushes.DarkOrange, cx - 20, card.Y + 30);
string txt = "Окей, хорошо, можешь задонатить мне на кофе — я этого ждал!\nА после тебя, возможно, я выпущу новую версию:\n" + url + "\n\n[ Кликни по карточке для перехода или нажми ESC ]";
Rectangle textRect = new Rectangle(card.X + 18, card.Y + 88, card.Width - 36, 165);
using (var fTxt = new Font("Segoe UI", 10.5f, FontStyle.Bold))
g.DrawString(txt, fTxt, Brushes.White, textRect, sf);
}
};
ov.Click += (s, e) => { t.Stop(); ov.Close(); try { Process.Start(url); } catch { } };
t.Tick += (s, e) =>
{
step++;
if (step > 160) ov.FadingOut = true;
if (ov.FadingOut)
{
ov.FadeAlpha -= 0.05;
if (ov.FadeAlpha <= 0) { t.Stop(); ov.Close(); return; }
ov.Opacity = 0.85 * ov.FadeAlpha;
}
ov.Invalidate();
};
t.Start();
ov.ShowDialog();
}
}