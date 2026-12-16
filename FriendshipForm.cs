using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed class FriendshipForm : Form
    {
        private readonly List<Font> _ownedFonts = new List<Font>();
        private Label _stageLabel;
        private Label _daysValueLabel;
        private Label _petsValueLabel;
        private Label _mealsValueLabel;
        private Label _toysValueLabel;
        private ProgressBarPanel _bondBar;
        private ProgressBarPanel _energyBar;
        private ProgressBarPanel _fullnessBar;
        private ProgressBarPanel _moodBar;

        public FriendshipForm(Icon appIcon, PetSettings settings, PetNeeds needs)
        {
            float dpi = NativeMethods.GetDpiScaleForPoint(Cursor.Position);
            if (dpi < 1.0f) dpi = 1.0f;

            int pad = ScalePx(22, dpi);
            int contentW = ScalePx(360, dpi);

            Text = "Наша дружба з Міні Філіпом";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            BackColor = Color.FromArgb(255, 251, 245);
            ForeColor = Color.FromArgb(46, 36, 30);

            if (appIcon != null)
            {
                Icon = appIcon;
            }

            Font titleFont = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            Font boldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Font bodyFont = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            Font btnFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _ownedFonts.Add(titleFont);
            _ownedFonts.Add(boldFont);
            _ownedFonts.Add(bodyFont);
            _ownedFonts.Add(btnFont);

            int y = ScalePx(18, dpi);

            Label title = new Label();
            title.AutoSize = true;
            title.Font = titleFont;
            title.Text = "Наша дружба";
            title.Location = new Point(pad, y);
            Controls.Add(title);
            y += title.PreferredHeight + ScalePx(4, dpi);

            _stageLabel = new Label();
            _stageLabel.AutoSize = true;
            _stageLabel.Font = boldFont;
            _stageLabel.ForeColor = Color.FromArgb(211, 108, 22);
            _stageLabel.Location = new Point(pad, y);
            Controls.Add(_stageLabel);
            y += ScalePx(24, dpi);

            _bondBar = new ProgressBarPanel(Color.FromArgb(230, 126, 34));
            _bondBar.Location = new Point(pad, y);
            _bondBar.Size = new Size(contentW, ScalePx(14, dpi));
            Controls.Add(_bondBar);
            y += ScalePx(24, dpi);

            y = AddStatRow(pad, y, contentW, dpi, bodyFont, boldFont, "Днів разом:", out _daysValueLabel);
            y = AddStatRow(pad, y, contentW, dpi, bodyFont, boldFont, "Погладжувань:", out _petsValueLabel);
            y = AddStatRow(pad, y, contentW, dpi, bodyFont, boldFont, "Годувань:", out _mealsValueLabel);
            y = AddStatRow(pad, y, contentW, dpi, bodyFont, boldFont, "Ігор із іграшками:", out _toysValueLabel);

            y += ScalePx(8, dpi);

            Label needsHeader = new Label();
            needsHeader.AutoSize = true;
            needsHeader.Font = boldFont;
            needsHeader.Text = "Самопочуття зараз";
            needsHeader.Location = new Point(pad, y);
            Controls.Add(needsHeader);
            y += needsHeader.PreferredHeight + ScalePx(8, dpi);

            y = AddNeedRow(pad, y, contentW, dpi, bodyFont, "Енергія", Color.FromArgb(46, 164, 79), out _energyBar);
            y = AddNeedRow(pad, y, contentW, dpi, bodyFont, "Ситість", Color.FromArgb(230, 126, 34), out _fullnessBar);
            y = AddNeedRow(pad, y, contentW, dpi, bodyFont, "Настрій", Color.FromArgb(52, 132, 210), out _moodBar);

            y += ScalePx(12, dpi);
            int btnW = ScalePx(120, dpi);
            int btnH = ScalePx(34, dpi);
            int clientW = contentW + pad * 2;

            Button closeBtn = new Button();
            closeBtn.Text = "Закрити";
            closeBtn.Font = btnFont;
            closeBtn.Size = new Size(btnW, btnH);
            closeBtn.Location = new Point((clientW - btnW) / 2, y);
            closeBtn.FlatStyle = FlatStyle.Flat;
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.BackColor = Color.FromArgb(230, 126, 34);
            closeBtn.ForeColor = Color.White;
            closeBtn.Cursor = Cursors.Hand;
            closeBtn.Click += delegate { Close(); };
            Controls.Add(closeBtn);
            AcceptButton = closeBtn;

            ClientSize = new Size(clientW, y + btnH + ScalePx(18, dpi));
            RefreshStats(settings, needs);
        }

        private int AddStatRow(int pad, int y, int width, float dpi, Font labelFont, Font valFont, string caption, out Label valueLabel)
        {
            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.Font = labelFont;
            lbl.Text = caption;
            lbl.Location = new Point(pad, y);
            Controls.Add(lbl);

            valueLabel = new Label();
            valueLabel.AutoSize = false;
            valueLabel.Size = new Size(ScalePx(100, dpi), ScalePx(24, dpi));
            valueLabel.TextAlign = ContentAlignment.MiddleRight;
            valueLabel.Font = valFont;
            valueLabel.Location = new Point(pad + width - valueLabel.Width, y);
            Controls.Add(valueLabel);

            return y + ScalePx(25, dpi);
        }

        private int AddNeedRow(int pad, int y, int width, float dpi, Font labelFont, string caption, Color fill, out ProgressBarPanel bar)
        {
            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.Font = labelFont;
            lbl.Text = caption;
            lbl.Location = new Point(pad, y);
            Controls.Add(lbl);

            int barW = ScalePx(230, dpi);
            bar = new ProgressBarPanel(fill);
            bar.Size = new Size(barW, ScalePx(12, dpi));
            bar.Location = new Point(pad + width - barW, y + ScalePx(4, dpi));
            Controls.Add(bar);

            return y + ScalePx(24, dpi);
        }

        public void RefreshStats(PetSettings settings, PetNeeds needs)
        {
            if (settings == null || needs == null) return;

            float bond = settings.GetBondLevel();
            _stageLabel.Text = string.Format("Рівень дружби: {0} ({1}%)", settings.GetBondStageText(), (int)Math.Round(bond * 100f));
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

        private sealed class ProgressBarPanel : Panel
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

            public ProgressBarPanel(Color fillColor)
            {
                _fillColor = fillColor;
                DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(236, 228, 218)))
                {
                    e.Graphics.FillRectangle(bg, rect);
                }
                int fillW = (int)Math.Round(rect.Width * _ratio);
                if (fillW > 0)
                {
                    using (SolidBrush fg = new SolidBrush(_fillColor))
                    {
                        e.Graphics.FillRectangle(fg, new Rectangle(0, 0, fillW, rect.Height));
                    }
                }
                using (Pen border = new Pen(Color.FromArgb(215, 203, 190)))
                {
                    e.Graphics.DrawRectangle(border, rect);
                }
            }
        }
    }
}
