using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed class SettingsForm : Form
    {
        private static readonly Color BgCanvas = Color.FromArgb(255, 251, 245);
        private static readonly Color CardBg = Color.FromArgb(246, 239, 230);
        private static readonly Color CardBorder = Color.FromArgb(228, 215, 200);
        private static readonly Color AccentOrange = Color.FromArgb(230, 126, 34);
        private static readonly Color PillIdleBg = Color.FromArgb(240, 230, 218);
        private static readonly Color InkDark = Color.FromArgb(46, 36, 30);
        private static readonly Color InkMuted = Color.FromArgb(122, 102, 88);

        private readonly List<Font> _ownedFonts = new List<Font>();
        private readonly PetSettings _settings;
        private readonly Action<bool> _onApply;
        private readonly Action _onCheckUpdates;
        private readonly Action _onTogglePomodoro;
        private readonly Func<bool> _isPomodoroActive;

        private readonly List<Button> _navButtons = new List<Button>();
        private readonly List<Panel> _pages = new List<Panel>();
        private int _activePageIndex = 0;

        private CheckBox _chkAutonomous;
        private CheckBox _chkReducedMotion;
        private CheckBox _chkSitOnWindows;
        private CheckBox _chkPeek;
        private CheckBox _chkDesktopReactions;
        private CheckBox _chkBreakReminders;
        private CheckBox _chkThoughtBubbles;
        private CheckBox _chkFullscreenPause;
        private CheckBox _chkPauseInCalls;

        private CheckBox _chkShowBed;
        private CheckBox _chkShowFoodBowl;
        private CheckBox _chkShowWaterBowl;
        private ComboBox _cmbSize;

        private NumericUpDown _numPomoWork;
        private NumericUpDown _numPomoBreak;
        private CheckBox _chkPomoRepeat;
        private Button _btnPomoToggle;

        private CheckBox _chkAutoWeather;
        private CheckBox _chkHotDay;
        private Label _lblCurrentCity;
        private TextBox _txtCityQuery;
        private Button _btnSearchCity;
        private ListBox _lstCityResults;
        private Button _btnSelectCity;
        private Button _btnAutoCity;
        private List<GeoCityResult> _cityResults = new List<GeoCityResult>();

        private ComboBox _cmbLanguage;
        private CheckBox _chkStartup;
        private CheckBox _chkAutoUpdate;
        private CheckBox _chkGlobalHotkey;
        private Button _btnClose;

        private bool _suppressEvents = true;

        public SettingsForm(
            Icon appIcon,
            PetSettings settings,
            Action<bool> onApply,
            Action onCheckUpdates,
            Action onTogglePomodoro,
            Func<bool> isPomodoroActive)
        {
            _settings = settings;
            _onApply = onApply;
            _onCheckUpdates = onCheckUpdates;
            _onTogglePomodoro = onTogglePomodoro;
            _isPomodoroActive = isPomodoroActive;

            if (appIcon != null)
            {
                Icon = appIcon;
            }

            Point targetCursor = Cursor.Position;
            Rectangle targetWa = Screen.FromPoint(targetCursor).WorkingArea;
            float dpi = NativeMethods.GetDpiScaleForPoint(targetCursor);
            if (dpi < 1.0f) dpi = 1.0f;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = BgCanvas;
            ForeColor = InkDark;

            BuildAllControls(dpi);
            Location = new Point(
                targetWa.Left + (targetWa.Width - Width) / 2,
                targetWa.Top + (targetWa.Height - Height) / 2);
            LoadValues();
            _suppressEvents = false;
        }

        private void BuildAllControls(float dpi)
        {
            SuspendLayout();
            Control[] oldControls = new Control[Controls.Count];
            Controls.CopyTo(oldControls, 0);
            Controls.Clear();
            for (int i = 0; i < oldControls.Length; i++)
            {
                if (oldControls[i] != null) oldControls[i].Dispose();
            }
            DisposeOwnedFonts();
            _navButtons.Clear();
            _pages.Clear();

            int pad = ScalePx(18, dpi);
            int formW = ScalePx(486, dpi);
            int formH = ScalePx(492, dpi);
            ClientSize = new Size(formW, formH);
            Text = Strings.UseEnglish ? "Mini Filip Preferences" : "Параметри Міні Філіпа";

            Font uiFont = new Font("Segoe UI", ComputePixelFontSize(9.2f, dpi), FontStyle.Regular, GraphicsUnit.Pixel);
            Font boldFont = new Font("Segoe UI", ComputePixelFontSize(9.4f, dpi), FontStyle.Bold, GraphicsUnit.Pixel);
            Font navFont = new Font("Segoe UI", ComputePixelFontSize(8.8f, dpi), FontStyle.Bold, GraphicsUnit.Pixel);
            _ownedFonts.Add(uiFont);
            _ownedFonts.Add(boldFont);
            _ownedFonts.Add(navFont);
            Font = uiFont;

            string[] tabTitles = Strings.UseEnglish
                ? new string[] { "Behavior", "Props", "Focus", "Weather", "System" }
                : new string[] { "Поведінка", "Предмети", "Фокус", "Погода", "Система" };

            int navGap = ScalePx(6, dpi);
            int navTotalW = formW - pad * 2;
            int navBtnW = (navTotalW - navGap * (tabTitles.Length - 1)) / tabTitles.Length;
            int navBtnH = ScalePx(30, dpi);

            for (int i = 0; i < tabTitles.Length; i++)
            {
                int pageIdx = i;
                Button navBtn = new Button();
                navBtn.Text = tabTitles[i];
                navBtn.Font = navFont;
                navBtn.Size = new Size(navBtnW, navBtnH);
                navBtn.Location = new Point(pad + i * (navBtnW + navGap), pad);
                navBtn.FlatStyle = FlatStyle.Flat;
                navBtn.FlatAppearance.BorderSize = 0;
                navBtn.Cursor = Cursors.Hand;
                navBtn.Click += delegate { SelectPage(pageIdx); };
                Controls.Add(navBtn);
                _navButtons.Add(navBtn);
            }

            int cardTop = pad + navBtnH + ScalePx(12, dpi);
            int cardW = formW - pad * 2;
            int cardH = formH - cardTop - ScalePx(58, dpi);

            _pages.Add(BuildBehaviorPage(dpi, boldFont, pad, cardTop, cardW, cardH));
            _pages.Add(BuildPropsPage(dpi, boldFont, pad, cardTop, cardW, cardH));
            _pages.Add(BuildFocusPage(dpi, boldFont, pad, cardTop, cardW, cardH));
            _pages.Add(BuildWeatherPage(dpi, boldFont, pad, cardTop, cardW, cardH));
            _pages.Add(BuildSystemPage(dpi, boldFont, pad, cardTop, cardW, cardH));

            for (int i = 0; i < _pages.Count; i++)
            {
                Controls.Add(_pages[i]);
            }

            int btnW = ScalePx(120, dpi);
            int btnH = ScalePx(34, dpi);
            _btnClose = CreateAccentButton(Strings.UseEnglish ? "Close" : "Закрити", boldFont, btnW, btnH);
            _btnClose.Location = new Point(formW - pad - btnW, formH - pad - btnH);
            _btnClose.Click += delegate { Close(); };
            Controls.Add(_btnClose);
            AcceptButton = _btnClose;

            SelectPage(_activePageIndex);
            ResumeLayout(true);
        }

        private void SelectPage(int index)
        {
            if (index < 0 || index >= _pages.Count) index = 0;
            _activePageIndex = index;
            for (int i = 0; i < _pages.Count; i++)
            {
                bool active = (i == index);
                _pages[i].Visible = active;
                _navButtons[i].BackColor = active ? AccentOrange : PillIdleBg;
                _navButtons[i].ForeColor = active ? Color.White : InkDark;
            }
        }

        private WarmCardPanel BuildBehaviorPage(float dpi, Font boldFont, int x, int y, int w, int h)
        {
            WarmCardPanel card = CreateCard(dpi, x, y, w, h);
            int cx = ScalePx(16, dpi);
            int cy = ScalePx(14, dpi);
            int gap = ScalePx(9, dpi);
            int cw = w - cx * 2;

            Label hdr = AddSectionHeader(card, Strings.UseEnglish ? "AUTONOMY & COMFORT" : "ПОВЕДІНКА ТА КОМФОРТ", boldFont, cx, cy);
            cy += hdr.PreferredHeight + ScalePx(10, dpi);

            _chkAutonomous = AddCheckBox(card, Strings.OptAutonomousLife, cx, cy, cw); cy += _chkAutonomous.PreferredSize.Height + gap;
            _chkReducedMotion = AddCheckBox(card, Strings.UseEnglish ? "Reduced motion (calm mode)" : "Менше руху (спокійний режим без пустощів)", cx, cy, cw); cy += _chkReducedMotion.PreferredSize.Height + gap;
            _chkSitOnWindows = AddCheckBox(card, Strings.MenuSitOnWindows, cx, cy, cw); cy += _chkSitOnWindows.PreferredSize.Height + gap;
            _chkPeek = AddCheckBox(card, Strings.UseEnglish ? "Peek from screen edge" : "Виглядати з краю екрана", cx, cy, cw); cy += _chkPeek.PreferredSize.Height + gap;
            _chkDesktopReactions = AddCheckBox(card, Strings.OptDesktopReactions, cx, cy, cw); cy += _chkDesktopReactions.PreferredSize.Height + gap;
            _chkBreakReminders = AddCheckBox(card, Strings.OptBreakReminders, cx, cy, cw); cy += _chkBreakReminders.PreferredSize.Height + gap;
            _chkThoughtBubbles = AddCheckBox(card, Strings.OptThoughtBubbles, cx, cy, cw); cy += _chkThoughtBubbles.PreferredSize.Height + gap;
            _chkFullscreenPause = AddCheckBox(card, Strings.OptFullscreenPause, cx, cy, cw); cy += _chkFullscreenPause.PreferredSize.Height + gap;
            _chkPauseInCalls = AddCheckBox(card, Strings.OptPauseInCalls, cx, cy, cw);

            EventHandler applyHandler = delegate { SaveAndNotify(false); };
            _chkAutonomous.CheckedChanged += applyHandler;
            _chkReducedMotion.CheckedChanged += applyHandler;
            _chkSitOnWindows.CheckedChanged += applyHandler;
            _chkPeek.CheckedChanged += applyHandler;
            _chkDesktopReactions.CheckedChanged += applyHandler;
            _chkBreakReminders.CheckedChanged += applyHandler;
            _chkThoughtBubbles.CheckedChanged += applyHandler;
            _chkFullscreenPause.CheckedChanged += applyHandler;
            _chkPauseInCalls.CheckedChanged += applyHandler;

            return card;
        }

        private WarmCardPanel BuildPropsPage(float dpi, Font boldFont, int x, int y, int w, int h)
        {
            WarmCardPanel card = CreateCard(dpi, x, y, w, h);
            int cx = ScalePx(16, dpi);
            int cy = ScalePx(14, dpi);
            int gap = ScalePx(12, dpi);
            int cw = w - cx * 2;

            Label hdr = AddSectionHeader(card, Strings.UseEnglish ? "DESKTOP ITEMS & SCALE" : "ПРЕДМЕТИ ТА РОЗМІР", boldFont, cx, cy);
            cy += hdr.PreferredHeight + ScalePx(12, dpi);

            _chkShowBed = AddCheckBox(card, Strings.MenuOrangeBed, cx, cy, cw); cy += _chkShowBed.PreferredSize.Height + gap;
            _chkShowFoodBowl = AddCheckBox(card, Strings.MenuFoodBowl, cx, cy, cw); cy += _chkShowFoodBowl.PreferredSize.Height + gap;
            _chkShowWaterBowl = AddCheckBox(card, Strings.MenuWaterBowl, cx, cy, cw); cy += _chkShowWaterBowl.PreferredSize.Height + gap + ScalePx(8, dpi);

            Label lblSize = new Label();
            lblSize.AutoSize = true;
            lblSize.BackColor = Color.Transparent;
            lblSize.Text = Strings.UseEnglish ? "Pet size:" : "Розмір песика:";
            lblSize.Location = new Point(cx, cy + ScalePx(4, dpi));
            card.Controls.Add(lblSize);

            _cmbSize = new ComboBox();
            _cmbSize.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbSize.Items.Add(Strings.UseEnglish ? "1x (Standard)" : "1x (Стандартний)");
            _cmbSize.Items.Add(Strings.UseEnglish ? "1.5x (Medium)" : "1.5x (Середній)");
            _cmbSize.Items.Add(Strings.UseEnglish ? "2x (Large)" : "2x (Великий)");
            _cmbSize.Location = new Point(cx + ScalePx(135, dpi), cy);
            _cmbSize.Size = new Size(ScalePx(190, dpi), ScalePx(26, dpi));
            card.Controls.Add(_cmbSize);

            EventHandler applyHandler = delegate { SaveAndNotify(false); };
            _chkShowBed.CheckedChanged += applyHandler;
            _chkShowFoodBowl.CheckedChanged += applyHandler;
            _chkShowWaterBowl.CheckedChanged += applyHandler;
            _cmbSize.SelectedIndexChanged += applyHandler;

            return card;
        }

        private WarmCardPanel BuildFocusPage(float dpi, Font boldFont, int x, int y, int w, int h)
        {
            WarmCardPanel card = CreateCard(dpi, x, y, w, h);
            int cx = ScalePx(16, dpi);
            int cy = ScalePx(14, dpi);
            int cw = w - cx * 2;

            Label hdr = AddSectionHeader(card, Strings.UseEnglish ? "POMODORO FOCUS TIMER" : "ФОКУС-ТАЙМЕР (ПОМОДОРО)", boldFont, cx, cy);
            cy += hdr.PreferredHeight + ScalePx(10, dpi);

            Label lblDesc = new Label();
            lblDesc.AutoSize = true;
            lblDesc.MaximumSize = new Size(cw, 0);
            lblDesc.BackColor = Color.Transparent;
            lblDesc.ForeColor = InkMuted;
            lblDesc.Text = Strings.UseEnglish
                ? "Filip naps quietly in his bed during work sessions and wakes you up joyfully when it's time for a break. Hover over the bed to see the countdown."
                : "Філіп спокійно спить у лежанці під час роботи та радісно будить на перерву. Наведіть курсор на лежанку, щоб побачити таймер.";
            lblDesc.Location = new Point(cx, cy);
            card.Controls.Add(lblDesc);
            cy += lblDesc.PreferredHeight + ScalePx(16, dpi);

            Label lblWork = new Label();
            lblWork.AutoSize = true;
            lblWork.BackColor = Color.Transparent;
            lblWork.Text = Strings.UseEnglish ? "Focus duration (min):" : "Тривалість фокусу (хв):";
            lblWork.Location = new Point(cx, cy + ScalePx(4, dpi));
            card.Controls.Add(lblWork);

            _numPomoWork = new NumericUpDown();
            _numPomoWork.Minimum = 5;
            _numPomoWork.Maximum = 120;
            _numPomoWork.Location = new Point(cx + ScalePx(190, dpi), cy);
            _numPomoWork.Size = new Size(ScalePx(80, dpi), ScalePx(26, dpi));
            card.Controls.Add(_numPomoWork);
            cy += ScalePx(34, dpi);

            Label lblBreak = new Label();
            lblBreak.AutoSize = true;
            lblBreak.BackColor = Color.Transparent;
            lblBreak.Text = Strings.UseEnglish ? "Break duration (min):" : "Тривалість перерви (хв):";
            lblBreak.Location = new Point(cx, cy + ScalePx(4, dpi));
            card.Controls.Add(lblBreak);

            _numPomoBreak = new NumericUpDown();
            _numPomoBreak.Minimum = 1;
            _numPomoBreak.Maximum = 60;
            _numPomoBreak.Location = new Point(cx + ScalePx(190, dpi), cy);
            _numPomoBreak.Size = new Size(ScalePx(80, dpi), ScalePx(26, dpi));
            card.Controls.Add(_numPomoBreak);
            cy += ScalePx(36, dpi);

            _chkPomoRepeat = AddCheckBox(card, Strings.UseEnglish ? "Auto-repeat focus cycles" : "Автоматично повторювати цикли", cx, cy, cw);
            cy += _chkPomoRepeat.PreferredSize.Height + ScalePx(16, dpi);

            _btnPomoToggle = CreateAccentButton(GetPomoButtonText(), boldFont, ScalePx(180, dpi), ScalePx(32, dpi));
            _btnPomoToggle.Location = new Point(cx, cy);
            _btnPomoToggle.Click += delegate
            {
                SaveAndNotify(false);
                if (_onTogglePomodoro != null) _onTogglePomodoro();
                _btnPomoToggle.Text = GetPomoButtonText();
            };
            card.Controls.Add(_btnPomoToggle);

            _numPomoWork.ValueChanged += delegate { SaveAndNotify(false); };
            _numPomoBreak.ValueChanged += delegate { SaveAndNotify(false); };
            _chkPomoRepeat.CheckedChanged += delegate { SaveAndNotify(false); };

            return card;
        }

        private string GetPomoButtonText()
        {
            bool active = (_isPomodoroActive != null && _isPomodoroActive());
            if (active) return Strings.MenuPomodoroStop;
            return Strings.UseEnglish ? "Start Focus Now" : "Запустити фокус";
        }

        private WarmCardPanel BuildWeatherPage(float dpi, Font boldFont, int x, int y, int w, int h)
        {
            WarmCardPanel card = CreateCard(dpi, x, y, w, h);
            int cx = ScalePx(16, dpi);
            int cy = ScalePx(14, dpi);
            int gap = ScalePx(8, dpi);
            int cw = w - cx * 2;

            Label hdr = AddSectionHeader(card, Strings.UseEnglish ? "WEATHER & SEASON" : "ПОГОДА ТА СЕЗОН", boldFont, cx, cy);
            cy += hdr.PreferredHeight + ScalePx(10, dpi);

            _chkAutoWeather = AddCheckBox(card, Strings.OptAutoWeather, cx, cy, cw); cy += _chkAutoWeather.PreferredSize.Height + gap;
            _chkHotDay = AddCheckBox(card, Strings.UseEnglish ? "Hot day mode (manual)" : "Спекотний день (ручний режим)", cx, cy, cw); cy += _chkHotDay.PreferredSize.Height + gap + ScalePx(2, dpi);

            _lblCurrentCity = new Label();
            _lblCurrentCity.AutoSize = true;
            _lblCurrentCity.BackColor = Color.Transparent;
            _lblCurrentCity.Font = boldFont;
            _lblCurrentCity.Location = new Point(cx, cy);
            card.Controls.Add(_lblCurrentCity);
            cy += ScalePx(24, dpi);

            Label lblSearch = new Label();
            lblSearch.AutoSize = true;
            lblSearch.BackColor = Color.Transparent;
            lblSearch.Text = Strings.UseEnglish ? "Set city manually:" : "Вказати місто вручну:";
            lblSearch.Location = new Point(cx, cy);
            card.Controls.Add(lblSearch);
            cy += ScalePx(20, dpi);

            _txtCityQuery = new TextBox();
            _txtCityQuery.Location = new Point(cx, cy);
            _txtCityQuery.Size = new Size(cw - ScalePx(108, dpi), ScalePx(28, dpi));
            _txtCityQuery.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    OnSearchCityClicked(this, EventArgs.Empty);
                }
            };
            card.Controls.Add(_txtCityQuery);

            _btnSearchCity = CreateSoftButton(Strings.UseEnglish ? "Search" : "Знайти", ScalePx(100, dpi), ScalePx(28, dpi));
            _btnSearchCity.Location = new Point(cx + cw - ScalePx(100, dpi), cy - ScalePx(1, dpi));
            _btnSearchCity.Click += OnSearchCityClicked;
            card.Controls.Add(_btnSearchCity);
            cy += ScalePx(34, dpi);

            _lstCityResults = new ListBox();
            _lstCityResults.Location = new Point(cx, cy);
            _lstCityResults.Size = new Size(cw, ScalePx(86, dpi));
            card.Controls.Add(_lstCityResults);
            cy += ScalePx(94, dpi);

            _btnSelectCity = CreateSoftButton(Strings.UseEnglish ? "Select City" : "Обрати місто", ScalePx(140, dpi), ScalePx(28, dpi));
            _btnSelectCity.Location = new Point(cx, cy);
            _btnSelectCity.Enabled = false;
            _btnSelectCity.Click += OnSelectCityClicked;
            card.Controls.Add(_btnSelectCity);

            _btnAutoCity = CreateSoftButton(Strings.UseEnglish ? "Auto-Detect" : "Автовизначення", ScalePx(140, dpi), ScalePx(28, dpi));
            _btnAutoCity.Location = new Point(cx + ScalePx(150, dpi), cy);
            _btnAutoCity.Click += OnAutoCityClicked;
            card.Controls.Add(_btnAutoCity);

            _lstCityResults.SelectedIndexChanged += delegate
            {
                _btnSelectCity.Enabled = _lstCityResults.SelectedIndex >= 0 && _lstCityResults.SelectedIndex < _cityResults.Count;
            };

            _chkAutoWeather.CheckedChanged += delegate
            {
                if (_suppressEvents) return;
                if (_chkAutoWeather.Checked)
                {
                    _suppressEvents = true;
                    _chkHotDay.Checked = false;
                    _suppressEvents = false;
                }
                SaveAndNotify(false);
            };
            _chkHotDay.CheckedChanged += delegate
            {
                if (_suppressEvents) return;
                if (_chkHotDay.Checked && _chkAutoWeather.Checked)
                {
                    _suppressEvents = true;
                    _chkAutoWeather.Checked = false;
                    _suppressEvents = false;
                }
                SaveAndNotify(false);
            };

            return card;
        }

        private WarmCardPanel BuildSystemPage(float dpi, Font boldFont, int x, int y, int w, int h)
        {
            WarmCardPanel card = CreateCard(dpi, x, y, w, h);
            int cx = ScalePx(16, dpi);
            int cy = ScalePx(14, dpi);
            int gap = ScalePx(12, dpi);
            int cw = w - cx * 2;

            Label hdr = AddSectionHeader(card, Strings.UseEnglish ? "SYSTEM & LANGUAGE" : "СИСТЕМА ТА МОВА", boldFont, cx, cy);
            cy += hdr.PreferredHeight + ScalePx(12, dpi);

            Label lblLang = new Label();
            lblLang.AutoSize = true;
            lblLang.BackColor = Color.Transparent;
            lblLang.Text = Strings.UseEnglish ? "Interface language:" : "Мова інтерфейсу:";
            lblLang.Location = new Point(cx, cy + ScalePx(4, dpi));
            card.Controls.Add(lblLang);

            _cmbLanguage = new ComboBox();
            _cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLanguage.Items.Add(Strings.UseEnglish ? "Auto (System)" : "Авто (система)");
            _cmbLanguage.Items.Add("Українська");
            _cmbLanguage.Items.Add("English");
            _cmbLanguage.Location = new Point(cx + ScalePx(145, dpi), cy);
            _cmbLanguage.Size = new Size(ScalePx(180, dpi), ScalePx(26, dpi));
            card.Controls.Add(_cmbLanguage);
            cy += ScalePx(36, dpi);

            _chkStartup = AddCheckBox(card, Strings.OptStartup, cx, cy, cw); cy += _chkStartup.PreferredSize.Height + gap;
            _chkAutoUpdate = AddCheckBox(card, Strings.OptAutoUpdate, cx, cy, cw); cy += _chkAutoUpdate.PreferredSize.Height + gap;
            _chkGlobalHotkey = AddCheckBox(card, Strings.UseEnglish ? "Global hotkey Ctrl+Alt+F (hide / show)" : "Гаряча клавіша Ctrl+Alt+F (сховати / показати)", cx, cy, cw); cy += _chkGlobalHotkey.PreferredSize.Height + gap + ScalePx(8, dpi);

            Label lblVersion = new Label();
            lblVersion.AutoSize = true;
            lblVersion.BackColor = Color.Transparent;
            lblVersion.Font = boldFont;
            lblVersion.Text = (Strings.UseEnglish ? "Version: v" : "Версія: v") + AutoUpdater.GetDisplayVersion(AutoUpdater.GetCurrentVersion());
            lblVersion.Location = new Point(cx, cy);
            card.Controls.Add(lblVersion);
            cy += ScalePx(30, dpi);

            Button btnCheckUpdate = CreateSoftButton(Strings.UseEnglish ? "Check for Updates" : "Перевірити оновлення", ScalePx(170, dpi), ScalePx(30, dpi));
            btnCheckUpdate.Location = new Point(cx, cy);
            btnCheckUpdate.Click += delegate
            {
                if (_onCheckUpdates != null) _onCheckUpdates();
            };
            card.Controls.Add(btnCheckUpdate);

            Button btnOpenLogs = CreateSoftButton(Strings.UseEnglish ? "Open Log Folder" : "Відкрити папку логів", ScalePx(170, dpi), ScalePx(30, dpi));
            btnOpenLogs.Location = new Point(cx + ScalePx(182, dpi), cy);
            btnOpenLogs.Click += OnOpenLogsClicked;
            card.Controls.Add(btnOpenLogs);

            _chkStartup.CheckedChanged += delegate
            {
                if (_suppressEvents) return;
                PetSettings.SetStartupEnabled(_chkStartup.Checked);
                if (_onApply != null) _onApply(false);
            };
            _chkAutoUpdate.CheckedChanged += delegate { SaveAndNotify(false); };
            _chkGlobalHotkey.CheckedChanged += delegate { SaveAndNotify(false); };
            _cmbLanguage.SelectedIndexChanged += delegate
            {
                if (_suppressEvents) return;
                SaveAndNotify(false);
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed) return;
                    _suppressEvents = true;
                    BuildAllControls(dpi);
                    LoadValues();
                    _suppressEvents = false;
                });
            };

            return card;
        }

        private static WarmCardPanel CreateCard(float dpi, int x, int y, int w, int h)
        {
            WarmCardPanel card = new WarmCardPanel(ScalePx(12, dpi), CardBg, CardBorder);
            card.Location = new Point(x, y);
            card.Size = new Size(w, h);
            return card;
        }

        private static Label AddSectionHeader(Control parent, string text, Font boldFont, int x, int y)
        {
            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.Font = boldFont;
            lbl.ForeColor = InkMuted;
            lbl.BackColor = Color.Transparent;
            lbl.Text = text;
            lbl.Location = new Point(x, y);
            parent.Controls.Add(lbl);
            return lbl;
        }

        private static CheckBox AddCheckBox(Control parent, string text, int x, int y, int width)
        {
            CheckBox chk = new CheckBox();
            chk.Text = text;
            chk.BackColor = Color.Transparent;
            chk.Location = new Point(x, y);
            chk.AutoSize = true;
            chk.MaximumSize = new Size(width, 0);
            parent.Controls.Add(chk);
            return chk;
        }

        private static Button CreateAccentButton(string text, Font font, int w, int h)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Font = font;
            btn.Size = new Size(w, h);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = AccentOrange;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private static Button CreateSoftButton(string text, int w, int h)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Size = new Size(w, h);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = CardBorder;
            btn.FlatAppearance.BorderSize = 1;
            btn.BackColor = BgCanvas;
            btn.ForeColor = InkDark;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private void LoadValues()
        {
            _chkAutonomous.Checked = _settings.AutonomousLife;
            _chkReducedMotion.Checked = _settings.ReducedMotion;
            _chkSitOnWindows.Checked = _settings.SitOnWindows;
            _chkPeek.Checked = _settings.PeekFromEdge;
            _chkDesktopReactions.Checked = _settings.DesktopReactions;
            _chkBreakReminders.Checked = _settings.BreakReminders;
            _chkThoughtBubbles.Checked = _settings.ShowThoughtBubbles;
            _chkFullscreenPause.Checked = _settings.PauseInFullscreen;
            _chkPauseInCalls.Checked = _settings.PauseInCalls;

            _chkShowBed.Checked = _settings.ShowBed;
            _chkShowFoodBowl.Checked = _settings.ShowFoodBowl;
            _chkShowWaterBowl.Checked = _settings.ShowWaterBowl;

            if (_settings.SizeMultiplier >= 1.8f) _cmbSize.SelectedIndex = 2;
            else if (_settings.SizeMultiplier >= 1.3f) _cmbSize.SelectedIndex = 1;
            else _cmbSize.SelectedIndex = 0;

            _numPomoWork.Value = Math.Max(5, Math.Min(120, _settings.PomodoroWorkMinutes));
            _numPomoBreak.Value = Math.Max(1, Math.Min(60, _settings.PomodoroBreakMinutes));
            _chkPomoRepeat.Checked = _settings.PomodoroAutoRepeat;
            _btnPomoToggle.Text = GetPomoButtonText();

            _chkAutoWeather.Checked = _settings.AutoWeather;
            _chkHotDay.Checked = _settings.HotDayMode;
            UpdateCurrentCityLabel();

            if (string.Equals(_settings.Language, "uk", StringComparison.OrdinalIgnoreCase)) _cmbLanguage.SelectedIndex = 1;
            else if (string.Equals(_settings.Language, "en", StringComparison.OrdinalIgnoreCase)) _cmbLanguage.SelectedIndex = 2;
            else _cmbLanguage.SelectedIndex = 0;

            _chkStartup.Checked = PetSettings.IsStartupEnabled();
            _chkAutoUpdate.Checked = _settings.AutoUpdate;
            _chkGlobalHotkey.Checked = _settings.EnableGlobalHotkey;
        }

        private void UpdateCurrentCityLabel()
        {
            string city = !string.IsNullOrEmpty(_settings.WeatherCity)
                ? _settings.WeatherCity
                : (Strings.UseEnglish ? "Auto-detect by IP" : "Автовизначення за IP");
            string mode = _settings.ManualWeatherCity
                ? (Strings.UseEnglish ? "manual" : "вручну")
                : (Strings.UseEnglish ? "auto" : "авто");
            _lblCurrentCity.Text = Strings.UseEnglish
                ? string.Format("Current city: {0} ({1})", city, mode)
                : string.Format("Поточне місто: {0} ({1})", city, mode);
        }

        private void SaveAndNotify(bool weatherLocationChanged)
        {
            if (_suppressEvents) return;

            _settings.AutonomousLife = _chkAutonomous.Checked;
            _settings.ReducedMotion = _chkReducedMotion.Checked;
            _settings.SitOnWindows = _chkSitOnWindows.Checked;
            _settings.PeekFromEdge = _chkPeek.Checked;
            _settings.DesktopReactions = _chkDesktopReactions.Checked;
            _settings.BreakReminders = _chkBreakReminders.Checked;
            _settings.ShowThoughtBubbles = _chkThoughtBubbles.Checked;
            _settings.PauseInFullscreen = _chkFullscreenPause.Checked;
            _settings.PauseInCalls = _chkPauseInCalls.Checked;

            _settings.ShowBed = _chkShowBed.Checked;
            _settings.ShowFoodBowl = _chkShowFoodBowl.Checked;
            _settings.ShowWaterBowl = _chkShowWaterBowl.Checked;

            if (_cmbSize.SelectedIndex == 2) _settings.SizeMultiplier = 2.0f;
            else if (_cmbSize.SelectedIndex == 1) _settings.SizeMultiplier = 1.5f;
            else _settings.SizeMultiplier = 1.0f;

            _settings.PomodoroWorkMinutes = (int)_numPomoWork.Value;
            _settings.PomodoroBreakMinutes = (int)_numPomoBreak.Value;
            _settings.PomodoroAutoRepeat = _chkPomoRepeat.Checked;

            _settings.AutoWeather = _chkAutoWeather.Checked;
            _settings.HotDayMode = _chkHotDay.Checked;

            if (_cmbLanguage.SelectedIndex == 1) _settings.Language = "uk";
            else if (_cmbLanguage.SelectedIndex == 2) _settings.Language = "en";
            else _settings.Language = "auto";

            _settings.AutoUpdate = _chkAutoUpdate.Checked;
            _settings.EnableGlobalHotkey = _chkGlobalHotkey.Checked;

            if (_onApply != null)
            {
                _onApply(weatherLocationChanged);
            }
        }

        private void OnSearchCityClicked(object sender, EventArgs e)
        {
            string q = _txtCityQuery.Text;
            if (string.IsNullOrEmpty(q) || string.IsNullOrEmpty(q.Trim())) return;

            _btnSearchCity.Enabled = false;
            _lstCityResults.Items.Clear();
            _cityResults.Clear();
            _btnSelectCity.Enabled = false;

            WeatherService.SearchCityAsync(q, Strings.UseEnglish, delegate(List<GeoCityResult> results)
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (IsDisposed) return;
                        _btnSearchCity.Enabled = true;
                        _cityResults = results ?? new List<GeoCityResult>();
                        _lstCityResults.Items.Clear();
                        if (_cityResults.Count == 0)
                        {
                            _lstCityResults.Items.Add(Strings.UseEnglish ? "Nothing found" : "Нічого не знайдено");
                        }
                        else
                        {
                            for (int i = 0; i < _cityResults.Count; i++)
                            {
                                _lstCityResults.Items.Add(_cityResults[i].DisplayName);
                            }
                        }
                    });
                }
                catch
                {
                }
            });
        }

        private void OnSelectCityClicked(object sender, EventArgs e)
        {
            int idx = _lstCityResults.SelectedIndex;
            if (idx < 0 || idx >= _cityResults.Count) return;

            GeoCityResult chosen = _cityResults[idx];
            _settings.HasWeatherCoords = true;
            _settings.ManualWeatherCity = true;
            _settings.WeatherLat = chosen.Latitude;
            _settings.WeatherLon = chosen.Longitude;
            _settings.WeatherCity = chosen.Name;
            _suppressEvents = true;
            _chkAutoWeather.Checked = true;
            _chkHotDay.Checked = false;
            _suppressEvents = false;
            UpdateCurrentCityLabel();
            SaveAndNotify(true);
        }

        private void OnAutoCityClicked(object sender, EventArgs e)
        {
            _settings.HasWeatherCoords = false;
            _settings.ManualWeatherCity = false;
            _settings.WeatherLat = 0.0;
            _settings.WeatherLon = 0.0;
            _settings.WeatherCity = "";
            _settings.WeatherCoordsResolvedUtc = "";
            _suppressEvents = true;
            _chkAutoWeather.Checked = true;
            _chkHotDay.Checked = false;
            _suppressEvents = false;
            UpdateCurrentCityLabel();
            SaveAndNotify(true);
        }

        internal static string QuoteExplorerArgument(string path)
        {
            if (string.IsNullOrEmpty(path)) return "\"\"";
            return "\"" + path.Replace("\"", "") + "\"";
        }

        private static void OnOpenLogsClicked(object sender, EventArgs e)
        {
            try
            {
                string dir = AppLogger.GetLogDirectory();
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", QuoteExplorerArgument(dir));
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Settings", "Failed to open log directory: " + ex.Message);
            }
        }

        internal static float ComputePixelFontSize(float ptSize, float dpi)
        {
            float scale = dpi < 1.0f ? 1.0f : dpi;
            return ptSize * scale * 96f / 72f;
        }

        private static int ScalePx(int px, float dpi)
        {
            return (int)Math.Round(px * dpi);
        }

        private void DisposeOwnedFonts()
        {
            for (int i = 0; i < _ownedFonts.Count; i++)
            {
                if (_ownedFonts[i] != null) _ownedFonts[i].Dispose();
            }
            _ownedFonts.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeOwnedFonts();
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
