using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed class WelcomeForm : Form
    {
        private static readonly Color BgCanvas = Color.FromArgb(255, 251, 245);
        private static readonly Color CardBg = Color.FromArgb(246, 239, 230);
        private static readonly Color CardBorder = Color.FromArgb(228, 215, 200);
        private static readonly Color AccentOrange = Color.FromArgb(230, 126, 34);
        private static readonly Color InkDark = Color.FromArgb(46, 36, 30);
        private static readonly Color InkMuted = Color.FromArgb(110, 92, 80);

        private readonly List<Font> _ownedFonts = new List<Font>();

        public WelcomeForm(Icon appIcon, int daysTogether, int petsCount, string bondStage)
        {
            Point targetCursor = Cursor.Position;
            Rectangle targetWa = Screen.FromPoint(targetCursor).WorkingArea;
            float dpi = NativeMethods.GetDpiScaleForPoint(targetCursor);
            if (dpi < 1.0f) dpi = 1.0f;

            int pad = ScalePx(22, dpi);
            int contentW = ScalePx(404, dpi);
            int cardPad = ScalePx(14, dpi);
            int innerW = contentW - cardPad * 2;

            Text = Strings.UseEnglish ? "Meet Mini Filip" : "Знайомство з Міні Філіпом";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = BgCanvas;
            ForeColor = InkDark;

            if (appIcon != null)
            {
                Icon = appIcon;
            }

            int y = ScalePx(20, dpi);

            Label title = new Label();
            title.AutoSize = true;
            title.MaximumSize = new Size(contentW, 0);
            Font titleFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(15f, dpi), FontStyle.Bold, GraphicsUnit.Pixel);
            _ownedFonts.Add(titleFont);
            title.Font = titleFont;
            title.ForeColor = InkDark;
            title.Location = new Point(pad, y);
            title.Text = Strings.UseEnglish ? "Hi! I'm Mini Filip" : "Привіт! Я Міні Філіп";
            Controls.Add(title);
            y += title.PreferredHeight + ScalePx(4, dpi);

            Label subtitle = new Label();
            subtitle.AutoSize = true;
            subtitle.MaximumSize = new Size(contentW, 0);
            Font subtitleFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(9.5f, dpi), FontStyle.Regular, GraphicsUnit.Pixel);
            _ownedFonts.Add(subtitleFont);
            subtitle.Font = subtitleFont;
            subtitle.ForeColor = InkMuted;
            subtitle.Location = new Point(pad, y);
            if (petsCount > 0)
            {
                subtitle.Text = Strings.UseEnglish
                    ? string.Format("Your desktop French Bulldog • Day {0} together ({1})", daysTogether, bondStage)
                    : string.Format("Твій французький бульдог • Разом {0} дн. ({1})", daysTogether, bondStage);
            }
            else
            {
                subtitle.Text = Strings.UseEnglish
                    ? "Your little French Bulldog companion on the desktop."
                    : "Твій маленький французький бульдог на робочому столі.";
            }
            Controls.Add(subtitle);
            y += subtitle.PreferredHeight + ScalePx(14, dpi);

            string[,] tips = Strings.UseEnglish
                ? new string[,]
                {
                    { "Pet him", "Move your cursor back and forth over Mini Filip (without clicking)" },
                    { "Play", "Boop his nose (sneeze!), poke ears, or drag him around" },
                    { "Feed", "Click his food bowl when it's empty" },
                    { "Quiet sleep", "Click his orange bed or click Mini Filip 5 times (2 clicks to wake)" },
                    { "Toys & autonomy", "Brings out balls/bones, chases butterflies, and basks in sunbeams on his own; toss toys or use the laser via tray menu or Shift + Right-Click" },
                    { "Never gets in the way", "Auto-hides in fullscreen apps, naps during calls, and rests when you're away" }
                }
                : new string[,]
                {
                    { "Погладити", "проведи курсором туди-сюди по Міні Філіпу (не натискаючи кнопку миші)" },
                    { "Погратися", "тицьни в носик (чхне!) або у вушка; перетягни мишкою" },
                    { "Погодувати", "клікни по мисці з кормом" },
                    { "Тихий режим", "клікни по лежанці або 5 швидких кліків по Міні Філіпу (2 кліки — розбудити)" },
                    { "Іграшки та життя", "сам дістає м'ячик чи кісточку, ловить метеликів і гріється на сонечку; також можна кидати іграшки через меню в треї чи Shift + ПКМ" },
                    { "Не заважає", "сам ховається у повноекранних відео та іграх, дрімає під час дзвінків і засинає, коли відходиш від ПК" }
                };

            Font bodyFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(9.2f, dpi), FontStyle.Regular, GraphicsUnit.Pixel);
            _ownedFonts.Add(bodyFont);

            WarmCardPanel tipsCard = new WarmCardPanel(ScalePx(12, dpi), CardBg, CardBorder);
            tipsCard.Location = new Point(pad, y);
            int ty = ScalePx(12, dpi);
            for (int i = 0; i < tips.GetLength(0); i++)
            {
                Label row = new Label();
                row.AutoSize = true;
                row.MaximumSize = new Size(innerW, 0);
                row.Location = new Point(cardPad, ty);
                row.Font = bodyFont;
                row.BackColor = Color.Transparent;
                row.ForeColor = InkDark;
                row.Text = "• " + tips[i, 0] + " — " + tips[i, 1];
                tipsCard.Controls.Add(row);
                ty += row.PreferredHeight + ScalePx(8, dpi);
            }
            tipsCard.Size = new Size(contentW, ty + ScalePx(6, dpi));
            Controls.Add(tipsCard);
            y += tipsCard.Height + ScalePx(16, dpi);

            int btnW = ScalePx(140, dpi);
            int btnH = ScalePx(36, dpi);
            int clientW = contentW + pad * 2;

            Button okBtn = new Button();
            okBtn.Text = Strings.UseEnglish ? "Got it!" : "Зрозуміло!";
            Font btnFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(10f, dpi), FontStyle.Bold, GraphicsUnit.Pixel);
            _ownedFonts.Add(btnFont);
            okBtn.Font = btnFont;
            okBtn.Size = new Size(btnW, btnH);
            okBtn.Location = new Point((clientW - btnW) / 2, y);
            okBtn.FlatStyle = FlatStyle.Flat;
            okBtn.FlatAppearance.BorderSize = 0;
            okBtn.BackColor = AccentOrange;
            okBtn.ForeColor = Color.White;
            okBtn.Cursor = Cursors.Hand;
            okBtn.Click += delegate { Close(); };
            Controls.Add(okBtn);
            AcceptButton = okBtn;

            ClientSize = new Size(clientW, y + btnH + ScalePx(18, dpi));
            Location = new Point(
                targetWa.Left + (targetWa.Width - Width) / 2,
                targetWa.Top + (targetWa.Height - Height) / 2);
        }

        private static int ScalePx(int px, float dpi)
        {
            return (int)Math.Round(px * dpi);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                for (int i = 0; i < _ownedFonts.Count; i++)
                {
                    if (_ownedFonts[i] != null)
                    {
                        _ownedFonts[i].Dispose();
                    }
                }
                _ownedFonts.Clear();
            }
            base.Dispose(disposing);
        }

        private sealed class WarmCardPanel : Panel
        {
            private readonly int _radius;
            private readonly Color _fillColor;
            private readonly Color _borderColor;

            public WarmCardPanel(int radius, Color fillColor, Color borderColor)
            {
                _radius = radius;
                _fillColor = fillColor;
                _borderColor = borderColor;
                DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
                int d = Math.Max(2, _radius * 2);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                    path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();

                    using (SolidBrush bg = new SolidBrush(_fillColor))
                    {
                        e.Graphics.FillPath(bg, path);
                    }
                    using (Pen pen = new Pen(_borderColor, 1f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }
        }
    }
}
