using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed class WelcomeForm : Form
    {
        private readonly List<Font> _ownedFonts = new List<Font>();

        public WelcomeForm(Icon appIcon, int daysTogether, int petsCount, string bondStage)
        {
            float dpi = NativeMethods.GetDpiScaleForPoint(Cursor.Position);
            if (dpi < 1.0f) dpi = 1.0f;

            int pad = ScalePx(24, dpi);
            int contentW = ScalePx(392, dpi);

            Text = Strings.UseEnglish ? "Meet Mini Filip" : "Знайомство з Міні Філіпом";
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

            int y = ScalePx(20, dpi);

            Label title = new Label();
            title.AutoSize = true;
            title.MaximumSize = new Size(contentW, 0);
            Font titleFont = new Font("Segoe UI", 15f, FontStyle.Bold);
            _ownedFonts.Add(titleFont);
            title.Font = titleFont;
            title.ForeColor = Color.FromArgb(46, 36, 30);
            title.Location = new Point(pad, y);
            title.Text = Strings.UseEnglish ? "Hi! I'm Mini Filip" : "Привіт! Я Міні Філіп";
            Controls.Add(title);
            y += title.PreferredHeight + ScalePx(6, dpi);

            Label subtitle = new Label();
            subtitle.AutoSize = true;
            subtitle.MaximumSize = new Size(contentW, 0);
            Font subtitleFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            _ownedFonts.Add(subtitleFont);
            subtitle.Font = subtitleFont;
            subtitle.ForeColor = Color.FromArgb(110, 92, 80);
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
            y += subtitle.PreferredHeight + ScalePx(16, dpi);

            string[,] tips = Strings.UseEnglish
                ? new string[,]
                {
                    { "Pet him", "Move your cursor back and forth over Mini Filip (without clicking)" },
                    { "Play", "Boop his nose (sneeze!), poke ears, or drag him around" },
                    { "Feed", "Click his food bowl when it's empty" },
                    { "Quiet sleep", "Click his orange bed or click Mini Filip 5 times (2 clicks to wake)" },
                    { "Toys & autonomy", "Brings out balls/bones, chases butterflies, and basks in sunbeams on his own; you can also toss toys or use the laser via the tray menu or Shift + Right-Click" },
                    { "Never gets in the way", "Auto-hides in fullscreen apps and naps when you're away" }
                }
                : new string[,]
                {
                    { "Погладити", "проведи курсором туди-сюди по Міні Філіпу (не натискаючи кнопку миші)" },
                    { "Погратися", "тицьни в носик (чхне!) або у вушка; перетягни мишкою" },
                    { "Погодувати", "клікни по мисці з кормом" },
                    { "Тихий режим", "клікни по лежанці або 5 швидких кліків по Міні Філіпу (2 кліки — розбудити)" },
                    { "Іграшки та життя", "сам дістає м'ячик чи кісточку, ловить метеликів і гріється на сонечку; також можна кидати іграшки або вмикати лазер через меню в треї чи Shift + ПКМ" },
                    { "Не заважає", "сам ховається у повноекранних відео та іграх і засинає, коли відходиш від ПК" }
                };

            Font bodyFont = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            _ownedFonts.Add(bodyFont);

            for (int i = 0; i < tips.GetLength(0); i++)
            {
                Label row = new Label();
                row.AutoSize = true;
                row.MaximumSize = new Size(contentW, 0);
                row.Location = new Point(pad, y);
                row.Font = bodyFont;
                row.ForeColor = Color.FromArgb(58, 46, 39);
                row.Text = "• " + tips[i, 0] + " — " + tips[i, 1];
                Controls.Add(row);
                y += row.PreferredHeight + ScalePx(8, dpi);
            }

            y += ScalePx(10, dpi);
            int btnW = ScalePx(140, dpi);
            int btnH = ScalePx(36, dpi);
            int clientW = contentW + pad * 2;

            Button okBtn = new Button();
            okBtn.Text = Strings.UseEnglish ? "Got it!" : "Зрозуміло!";
            Font btnFont = new Font("Segoe UI", 10f, FontStyle.Bold);
            _ownedFonts.Add(btnFont);
            okBtn.Font = btnFont;
            okBtn.Size = new Size(btnW, btnH);
            okBtn.Location = new Point((clientW - btnW) / 2, y);
            okBtn.FlatStyle = FlatStyle.Flat;
            okBtn.FlatAppearance.BorderSize = 0;
            okBtn.BackColor = Color.FromArgb(230, 126, 34);
            okBtn.ForeColor = Color.White;
            okBtn.Cursor = Cursors.Hand;
            okBtn.Click += delegate { Close(); };
            Controls.Add(okBtn);
            AcceptButton = okBtn;

            ClientSize = new Size(clientW, y + btnH + ScalePx(20, dpi));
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
    }
}
