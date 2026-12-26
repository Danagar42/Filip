using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed class FriendshipForm : Form
    {
        private static readonly Color BgCanvas = Color.FromArgb(255, 251, 245);
        private static readonly Color CardBg = Color.FromArgb(246, 239, 230);
        private static readonly Color CardBorder = Color.FromArgb(228, 215, 200);
        private static readonly Color AccentOrange = Color.FromArgb(230, 126, 34);
        private static readonly Color InkDark = Color.FromArgb(46, 36, 30);
        private static readonly Color InkMuted = Color.FromArgb(122, 102, 88);

        private readonly List<Font> _ownedFonts = new List<Font>();
        private Label _stageLabel;
        private Label _daysValueLabel;
        private Label _petsValueLabel;
        private Label _mealsValueLabel;
        private Label _toysValueLabel;
        private RoundedProgressBar _bondBar;
        private RoundedProgressBar _energyBar;
        private RoundedProgressBar _fullnessBar;
        private RoundedProgressBar _moodBar;

        public FriendshipForm(Icon appIcon, PetSettings settings, PetNeeds needs)
        {
            Point targetCursor = Cursor.Position;
            Rectangle targetWa = Screen.FromPoint(targetCursor).WorkingArea;
            float dpi = NativeMethods.GetDpiScaleForPoint(targetCursor);
            if (dpi < 1.0f) dpi = 1.0f;

            int pad = ScalePx(20, dpi);
            int contentW = ScalePx(360, dpi);
            int cardPad = ScalePx(14, dpi);
            int innerW = contentW - cardPad * 2;

            Text = Strings.UseEnglish ? "Our Friendship with Mini Filip" : "Наша дружба з Міні Філіпом";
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

            Font titleFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(14f, dpi), FontStyle.Bold, GraphicsUnit.Pixel);
            Font boldFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(9.5f, dpi), FontStyle.Bold, GraphicsUnit.Pixel);
            Font bodyFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(9.2f, dpi), FontStyle.Regular, GraphicsUnit.Pixel);
            Font btnFont = new Font("Segoe UI", SettingsForm.ComputePixelFontSize(9.5f, dpi), FontStyle.Bold, GraphicsUnit.Pixel);
            _ownedFonts.Add(titleFont);
            _ownedFonts.Add(boldFont);
            _ownedFonts.Add(bodyFont);
            _ownedFonts.Add(btnFont);

            int y = ScalePx(18, dpi);

            Label title = new Label();
            title.AutoSize = true;
            title.Font = titleFont;
            title.Text = Strings.UseEnglish ? "Our Friendship" : "Наша дружба";
            title.Location = new Point(pad, y);
            Controls.Add(title);
            y += title.PreferredHeight + ScalePx(4, dpi);

            _stageLabel = new Label();
            _stageLabel.AutoSize = true;
            _stageLabel.Font = boldFont;
            _stageLabel.ForeColor = AccentOrange;
            _stageLabel.Location = new Point(pad, y);
            Controls.Add(_stageLabel);
            y += ScalePx(24, dpi);

            _bondBar = new RoundedProgressBar(AccentOrange);
            _bondBar.Location = new Point(pad, y);
            _bondBar.Size = new Size(contentW, ScalePx(14, dpi));
            Controls.Add(_bondBar);
            y += ScalePx(22, dpi);

            // Card 1: Stats
            WarmCardPanel statsCard = new WarmCardPanel(ScalePx(12, dpi), CardBg, CardBorder);
            statsCard.Location = new Point(pad, y);
            int sy = ScalePx(12, dpi);
            sy = AddStatRow(statsCard, cardPad, sy, innerW, dpi, bodyFont, boldFont, Strings.UseEnglish ? "Days together:" : "Днів разом:", out _daysValueLabel);
            sy = AddStatRow(statsCard, cardPad, sy, innerW, dpi, bodyFont, boldFont, Strings.UseEnglish ? "Pets & belly rubs:" : "Погладжувань:", out _petsValueLabel);
            sy = AddStatRow(statsCard, cardPad, sy, innerW, dpi, bodyFont, boldFont, Strings.UseEnglish ? "Meals fed:" : "Годувань:", out _mealsValueLabel);
            sy = AddStatRow(statsCard, cardPad, sy, innerW, dpi, bodyFont, boldFont, Strings.UseEnglish ? "Toy games played:" : "Ігор із іграшками:", out _toysValueLabel);
            statsCard.Size = new Size(contentW, sy + ScalePx(8, dpi));
            Controls.Add(statsCard);
            y += statsCard.Height + ScalePx(12, dpi);

            // Card 2: Current Needs
            WarmCardPanel needsCard = new WarmCardPanel(ScalePx(12, dpi), CardBg, CardBorder);
            needsCard.Location = new Point(pad, y);
            int ny = ScalePx(12, dpi);

            Label needsHeader = new Label();
            needsHeader.AutoSize = true;
            needsHeader.Font = boldFont;
            needsHeader.ForeColor = InkMuted;
            needsHeader.BackColor = Color.Transparent;
            needsHeader.Text = Strings.UseEnglish ? "CURRENT MOOD & NEEDS" : "САМОПОЧУТТЯ ЗАРАЗ";
            needsHeader.Location = new Point(cardPad, ny);
            needsCard.Controls.Add(needsHeader);
            ny += needsHeader.PreferredHeight + ScalePx(10, dpi);

            ny = AddNeedRow(needsCard, cardPad, ny, innerW, dpi, bodyFont, Strings.UseEnglish ? "Energy" : "Енергія", Color.FromArgb(46, 164, 79), out _energyBar);
            ny = AddNeedRow(needsCard, cardPad, ny, innerW, dpi, bodyFont, Strings.UseEnglish ? "Fullness" : "Ситість", AccentOrange, out _fullnessBar);
            ny = AddNeedRow(needsCard, cardPad, ny, innerW, dpi, bodyFont, Strings.UseEnglish ? "Mood" : "Настрій", Color.FromArgb(52, 132, 210), out _moodBar);

            needsCard.Size = new Size(contentW, ny + ScalePx(8, dpi));
            Controls.Add(needsCard);
            y += needsCard.Height + ScalePx(16, dpi);

            int btnW = ScalePx(126, dpi);
            int btnH = ScalePx(34, dpi);
            int clientW = contentW + pad * 2;

            Button closeBtn = new Button();
            closeBtn.Text = Strings.UseEnglish ? "Close" : "Закрити";
            closeBtn.Font = btnFont;
            closeBtn.Size = new Size(btnW, btnH);
            closeBtn.Location = new Point((clientW - btnW) / 2, y);
            closeBtn.FlatStyle = FlatStyle.Flat;
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.BackColor = AccentOrange;
            closeBtn.ForeColor = Color.White;
            closeBtn.Cursor = Cursors.Hand;
            closeBtn.Click += delegate { Close(); };
            Controls.Add(closeBtn);
            AcceptButton = closeBtn;

            ClientSize = new Size(clientW, y + btnH + ScalePx(18, dpi));
            Location = new Point(
                targetWa.Left + (targetWa.Width - Width) / 2,
                targetWa.Top + (targetWa.Height - Height) / 2);
            RefreshStats(settings, needs);
        }

        private int AddStatRow(Control parent, int pad, int y, int width, float dpi, Font labelFont, Font valFont, string caption, out Label valueLabel)
        {
            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.Font = labelFont;
            lbl.BackColor = Color.Transparent;
            lbl.Text = caption;
            lbl.Location = new Point(pad, y);
            parent.Controls.Add(lbl);

            valueLabel = new Label();
            valueLabel.AutoSize = false;
            valueLabel.BackColor = Color.Transparent;
            valueLabel.Size = new Size(ScalePx(90, dpi), ScalePx(22, dpi));
            valueLabel.TextAlign = ContentAlignment.MiddleRight;
            valueLabel.Font = valFont;
            valueLabel.Location = new Point(pad + width - valueLabel.Width, y);
            parent.Controls.Add(valueLabel);

            return y + ScalePx(25, dpi);
        }

        private int AddNeedRow(Control parent, int pad, int y, int width, float dpi, Font labelFont, string caption, Color fill, out RoundedProgressBar bar)
        {
            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.Font = labelFont;
            lbl.BackColor = Color.Transparent;
            lbl.Text = caption;
            lbl.Location = new Point(pad, y);
            parent.Controls.Add(lbl);

            int barW = ScalePx(215, dpi);
            bar = new RoundedProgressBar(fill);
            bar.Size = new Size(barW, ScalePx(12, dpi));
            bar.Location = new Point(pad + width - barW, y + ScalePx(4, dpi));
            parent.Controls.Add(bar);

            return y + ScalePx(25, dpi);
        }

        public void RefreshStats(PetSettings settings, PetNeeds needs)
        {
            if (settings == null || needs == null) return;

            float bond = settings.GetBondLevel();
            _stageLabel.Text = Strings.UseEnglish
                ? string.Format("Friendship level: {0} ({1}%)", settings.GetBondStageText(), (int)Math.Round(bond * 100f))
                : string.Format("Рівень дружби: {0} ({1}%)", settings.GetBondStageText(), (int)Math.Round(bond * 100f));
            _bondBar.Ratio = bond;

            _daysValueLabel.Text = settings.GetDaysTogether().ToString();
            _petsValueLabel.Text = settings.PetsCount.ToString();
            _mealsValueLabel.Text = settings.MealsFed.ToString();
            _toysValueLabel.Text = settings.ToysPlayed.ToString();

            _energyBar.Ratio = needs.Energy / 100f;
            _fullnessBar.Ratio = (100f - needs.Hunger) / 100f;
            _moodBar.Ratio = (100f - needs.Loneliness) / 100f;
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
                    if (_ownedFonts[i] != null) _ownedFonts[i].Dispose();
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
                using (GraphicsPath path = BuildRoundedPath(rect, _radius))
                {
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

        private sealed class RoundedProgressBar : Panel
        {
            private readonly Color _fillColor;
            private float _ratio;

            public float Ratio
            {
                get { return _ratio; }
                set
                {
                    float clamped = value;
                    if (clamped < 0f) clamped = 0f;
                    if (clamped > 1f) clamped = 1f;
                    _ratio = clamped;
                    Invalidate();
                }
            }

            public RoundedProgressBar(Color fillColor)
            {
                _fillColor = fillColor;
                DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
                int r = Math.Max(3, Height / 2);
                using (GraphicsPath bgPath = BuildRoundedPath(rect, r))
                {
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(234, 224, 212)))
                    {
                        e.Graphics.FillPath(bg, bgPath);
                    }
                    int fillW = (int)Math.Round(rect.Width * _ratio);
                    if (fillW > 2)
                    {
                        Rectangle fillRect = new Rectangle(0, 0, fillW, rect.Height);
                        using (GraphicsPath fgPath = BuildRoundedPath(fillRect, Math.Min(r, fillW / 2)))
                        using (SolidBrush fg = new SolidBrush(_fillColor))
                        {
                            e.Graphics.FillPath(fg, fgPath);
                        }
                    }
                    using (Pen border = new Pen(Color.FromArgb(215, 203, 190)))
                    {
                        e.Graphics.DrawPath(border, bgPath);
                    }
                }
            }
        }

        private static GraphicsPath BuildRoundedPath(Rectangle rect, int radius)
        {
            int d = Math.Max(2, radius * 2);
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
