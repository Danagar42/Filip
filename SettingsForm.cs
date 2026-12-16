using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed class SettingsForm : Form
    {
        private readonly List<Font> _ownedFonts = new List<Font>();
        private readonly PetSettings _settings;
        private readonly Action<bool> _onApply;
        private readonly Action _onCheckUpdates;

        private CheckBox _chkAutonomous;
        private CheckBox _chkReducedMotion;
        private CheckBox _chkSitOnWindows;
        private CheckBox _chkPeek;
        private CheckBox _chkDesktopReactions;
        private CheckBox _chkBreakReminders;
        private CheckBox _chkThoughtBubbles;
        private CheckBox _chkFullscreenPause;

        private CheckBox _chkShowBed;
        private CheckBox _chkShowFoodBowl;
        private CheckBox _chkShowWaterBowl;
        private ComboBox _cmbSize;

        private CheckBox _chkAutoWeather;
        private CheckBox _chkHotDay;
        private Label _lblCurrentCity;
        private TextBox _txtCityQuery;
        private Button _btnSearchCity;
        private ListBox _lstCityResults;
        private Button _btnSelectCity;
        private Button _btnAutoCity;
        private List<GeoCityResult> _cityResults = new List<GeoCityResult>();

        private CheckBox _chkStartup;
        private CheckBox _chkAutoUpdate;
        private CheckBox _chkGlobalHotkey;

        private bool _suppressEvents = true;

        public SettingsForm(
            Icon appIcon,
            PetSettings settings,
            PetNeeds needs,
            Action<bool> onApply,
            Action onCheckUpdates)
        {
            _settings = settings;
            _onApply = onApply;
            _onCheckUpdates = onCheckUpdates;

            float dpi = NativeMethods.GetDpiScaleForPoint(Cursor.Position);
            if (dpi < 1.0f) dpi = 1.0f;

            int pad = ScalePx(16, dpi);
            int formW = ScalePx(450, dpi);
            int formH = ScalePx(460, dpi);

            Text = "Параметри Міні Філіпа";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            BackColor = Color.FromArgb(255, 251, 245);
            ForeColor = Color.FromArgb(46, 36, 30);
            ClientSize = new Size(formW, formH);

            if (appIcon != null)
            {
                Icon = appIcon;
            }

            Font uiFont = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            Font boldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _ownedFonts.Add(uiFont);
            _ownedFonts.Add(boldFont);
            Font = uiFont;

            TabControl tabs = new TabControl();
            tabs.Location = new Point(pad, pad);
            tabs.Size = new Size(formW - pad * 2, formH - pad * 2 - ScalePx(46, dpi));
            Controls.Add(tabs);

            TabPage tabBehavior = BuildBehaviorTab(dpi);
            TabPage tabProps = BuildPropsTab(dpi);
            TabPage tabWeather = BuildWeatherTab(dpi, boldFont);
            TabPage tabSystem = BuildSystemTab(dpi, boldFont);

            tabs.TabPages.Add(tabBehavior);
            tabs.TabPages.Add(tabProps);
            tabs.TabPages.Add(tabWeather);
            tabs.TabPages.Add(tabSystem);

            int btnW = ScalePx(116, dpi);
            int btnH = ScalePx(32, dpi);
            Button closeBtn = new Button();
            closeBtn.Text = "Закрити";
            closeBtn.Font = boldFont;
            closeBtn.Size = new Size(btnW, btnH);
            closeBtn.Location = new Point(formW - pad - btnW, formH - pad - btnH);
            closeBtn.FlatStyle = FlatStyle.Flat;
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.BackColor = Color.FromArgb(230, 126, 34);
            closeBtn.ForeColor = Color.White;
            closeBtn.Cursor = Cursors.Hand;
            closeBtn.Click += delegate { Close(); };
            Controls.Add(closeBtn);
            AcceptButton = closeBtn;

            LoadValues();
            _suppressEvents = false;
        }

        private TabPage BuildBehaviorTab(float dpi)
        {
            TabPage page = new TabPage("Поведінка");
            page.BackColor = Color.FromArgb(255, 251, 245);

            int x = ScalePx(16, dpi);
            int y = ScalePx(14, dpi);
            int gap = ScalePx(10, dpi);
            int w = ScalePx(370, dpi);

            _chkAutonomous = AddCheckBox(page, "Автономне життя (сам грається, гуляє, спить)", x, y, w); y += _chkAutonomous.PreferredSize.Height + gap;
            _chkReducedMotion = AddCheckBox(page, "Менше руху (спокійний режим без пустощів)", x, y, w); y += _chkReducedMotion.PreferredSize.Height + gap;
            _chkSitOnWindows = AddCheckBox(page, "Сидіти та стрибати на вікнах", x, y, w); y += _chkSitOnWindows.PreferredSize.Height + gap;
            _chkPeek = AddCheckBox(page, "Виглядати з краю екрана", x, y, w); y += _chkPeek.PreferredSize.Height + gap;
            _chkDesktopReactions = AddCheckBox(page, "Реакції на робочий стіл і файли", x, y, w); y += _chkDesktopReactions.PreferredSize.Height + gap;
            _chkBreakReminders = AddCheckBox(page, "Нагадування про перерву", x, y, w); y += _chkBreakReminders.PreferredSize.Height + gap;
            _chkThoughtBubbles = AddCheckBox(page, "Бульбашки думок (їжа, вода, гра)", x, y, w); y += _chkThoughtBubbles.PreferredSize.Height + gap;
            _chkFullscreenPause = AddCheckBox(page, "Ховатися в повноекранних іграх і відео", x, y, w);

            EventHandler applyHandler = delegate { SaveAndNotify(false); };
            _chkAutonomous.CheckedChanged += applyHandler;
            _chkReducedMotion.CheckedChanged += applyHandler;
            _chkSitOnWindows.CheckedChanged += applyHandler;
            _chkPeek.CheckedChanged += applyHandler;
            _chkDesktopReactions.CheckedChanged += applyHandler;
            _chkBreakReminders.CheckedChanged += applyHandler;
            _chkThoughtBubbles.CheckedChanged += applyHandler;
            _chkFullscreenPause.CheckedChanged += applyHandler;

            return page;
        }

        private TabPage BuildPropsTab(float dpi)
        {
            TabPage page = new TabPage("Предмети");
            page.BackColor = Color.FromArgb(255, 251, 245);

            int x = ScalePx(16, dpi);
            int y = ScalePx(18, dpi);
            int gap = ScalePx(12, dpi);
            int w = ScalePx(360, dpi);

            _chkShowBed = AddCheckBox(page, "Помаранчева лежанка", x, y, w); y += _chkShowBed.PreferredSize.Height + gap;
            _chkShowFoodBowl = AddCheckBox(page, "Миска з кормом", x, y, w); y += _chkShowFoodBowl.PreferredSize.Height + gap;
            _chkShowWaterBowl = AddCheckBox(page, "Миска з водою", x, y, w); y += _chkShowWaterBowl.PreferredSize.Height + gap + ScalePx(8, dpi);

            Label lblSize = new Label();
            lblSize.AutoSize = true;
            lblSize.Text = "Розмір песика:";
            lblSize.Location = new Point(x, y + ScalePx(4, dpi));
            page.Controls.Add(lblSize);

            _cmbSize = new ComboBox();
            _cmbSize.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbSize.Items.Add("1x (Стандартний)");
            _cmbSize.Items.Add("1.5x (Середній)");
            _cmbSize.Items.Add("2x (Великий)");
            _cmbSize.Location = new Point(x + ScalePx(130, dpi), y);
            _cmbSize.Size = new Size(ScalePx(180, dpi), ScalePx(26, dpi));
            page.Controls.Add(_cmbSize);

            EventHandler applyHandler = delegate { SaveAndNotify(false); };
            _chkShowBed.CheckedChanged += applyHandler;
            _chkShowFoodBowl.CheckedChanged += applyHandler;
            _chkShowWaterBowl.CheckedChanged += applyHandler;
            _cmbSize.SelectedIndexChanged += applyHandler;

            return page;
        }

        private TabPage BuildWeatherTab(float dpi, Font boldFont)
        {
            TabPage page = new TabPage("Погода");
            page.BackColor = Color.FromArgb(255, 251, 245);

            int x = ScalePx(16, dpi);
            int y = ScalePx(14, dpi);
            int gap = ScalePx(10, dpi);
            int w = ScalePx(370, dpi);

            _chkAutoWeather = AddCheckBox(page, "Авто-погода (Open-Meteo)", x, y, w); y += _chkAutoWeather.PreferredSize.Height + gap;
            _chkHotDay = AddCheckBox(page, "Спекотний день (ручний режим)", x, y, w); y += _chkHotDay.PreferredSize.Height + gap + ScalePx(4, dpi);

            _lblCurrentCity = new Label();
            _lblCurrentCity.AutoSize = true;
            _lblCurrentCity.Font = boldFont;
            _lblCurrentCity.Location = new Point(x, y);
            page.Controls.Add(_lblCurrentCity);
            y += ScalePx(26, dpi);

            Label lblSearch = new Label();
            lblSearch.AutoSize = true;
            lblSearch.Text = "Вказати місто вручну:";
            lblSearch.Location = new Point(x, y);
            page.Controls.Add(lblSearch);
            y += ScalePx(22, dpi);

            _txtCityQuery = new TextBox();
            _txtCityQuery.Location = new Point(x, y);
            _txtCityQuery.Size = new Size(ScalePx(250, dpi), ScalePx(28, dpi));
            page.Controls.Add(_txtCityQuery);

            _btnSearchCity = new Button();
            _btnSearchCity.Text = "Знайти";
            _btnSearchCity.Location = new Point(x + ScalePx(258, dpi), y - ScalePx(1, dpi));
            _btnSearchCity.Size = new Size(ScalePx(100, dpi), ScalePx(30, dpi));
            _btnSearchCity.Click += OnSearchCityClicked;
            page.Controls.Add(_btnSearchCity);
            y += ScalePx(36, dpi);

            _lstCityResults = new ListBox();
            _lstCityResults.Location = new Point(x, y);
            _lstCityResults.Size = new Size(ScalePx(358, dpi), ScalePx(92, dpi));
            page.Controls.Add(_lstCityResults);
            y += ScalePx(100, dpi);

            _btnSelectCity = new Button();
            _btnSelectCity.Text = "Обрати місто";
            _btnSelectCity.Location = new Point(x, y);
            _btnSelectCity.Size = new Size(ScalePx(140, dpi), ScalePx(28, dpi));
            _btnSelectCity.Enabled = false;
            _btnSelectCity.Click += OnSelectCityClicked;
            page.Controls.Add(_btnSelectCity);

            _btnAutoCity = new Button();
            _btnAutoCity.Text = "Автовизначення";
            _btnAutoCity.Location = new Point(x + ScalePx(150, dpi), y);
            _btnAutoCity.Size = new Size(ScalePx(140, dpi), ScalePx(28, dpi));
            _btnAutoCity.Click += OnAutoCityClicked;
            page.Controls.Add(_btnAutoCity);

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

            return page;
        }

        private TabPage BuildSystemTab(float dpi, Font boldFont)
        {
            TabPage page = new TabPage("Система");
            page.BackColor = Color.FromArgb(255, 251, 245);

            int x = ScalePx(16, dpi);
            int y = ScalePx(18, dpi);
            int gap = ScalePx(12, dpi);
            int w = ScalePx(370, dpi);

            _chkStartup = AddCheckBox(page, "Запускати разом із Windows", x, y, w); y += _chkStartup.PreferredSize.Height + gap;
            _chkAutoUpdate = AddCheckBox(page, "Автоматично перевіряти оновлення", x, y, w); y += _chkAutoUpdate.PreferredSize.Height + gap;
            _chkGlobalHotkey = AddCheckBox(page, "Гаряча клавіша Ctrl+Alt+F (сховати / показати)", x, y, w); y += _chkGlobalHotkey.PreferredSize.Height + gap + ScalePx(8, dpi);

            Label lblVersion = new Label();
            lblVersion.AutoSize = true;
            lblVersion.Font = boldFont;
            lblVersion.Text = "Версія: v" + AutoUpdater.GetDisplayVersion(AutoUpdater.GetCurrentVersion());
            lblVersion.Location = new Point(x, y);
            page.Controls.Add(lblVersion);
            y += ScalePx(30, dpi);

            Button btnCheckUpdate = new Button();
            btnCheckUpdate.Text = "Перевірити оновлення";
            btnCheckUpdate.Location = new Point(x, y);
            btnCheckUpdate.Size = new Size(ScalePx(170, dpi), ScalePx(30, dpi));
            btnCheckUpdate.Click += delegate
            {
                if (_onCheckUpdates != null) _onCheckUpdates();
            };
            page.Controls.Add(btnCheckUpdate);

            Button btnOpenLogs = new Button();
            btnOpenLogs.Text = "Відкрити папку логів";
            btnOpenLogs.Location = new Point(x + ScalePx(182, dpi), y);
            btnOpenLogs.Size = new Size(ScalePx(170, dpi), ScalePx(30, dpi));
            btnOpenLogs.Click += OnOpenLogsClicked;
            page.Controls.Add(btnOpenLogs);

            _chkStartup.CheckedChanged += delegate
            {
                if (_suppressEvents) return;
                PetSettings.SetStartupEnabled(_chkStartup.Checked);
                if (_onApply != null) _onApply(false);
            };
            _chkAutoUpdate.CheckedChanged += delegate { SaveAndNotify(false); };
            _chkGlobalHotkey.CheckedChanged += delegate { SaveAndNotify(false); };

            return page;
        }

        private static CheckBox AddCheckBox(Control parent, string text, int x, int y, int width)
        {
            CheckBox chk = new CheckBox();
            chk.Text = text;
            chk.Location = new Point(x, y);
            chk.AutoSize = true;
            chk.MaximumSize = new Size(width, 0);
            parent.Controls.Add(chk);
            return chk;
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

            _chkShowBed.Checked = _settings.ShowBed;
            _chkShowFoodBowl.Checked = _settings.ShowFoodBowl;
            _chkShowWaterBowl.Checked = _settings.ShowWaterBowl;

            if (_settings.SizeMultiplier >= 1.8f) _cmbSize.SelectedIndex = 2;
            else if (_settings.SizeMultiplier >= 1.3f) _cmbSize.SelectedIndex = 1;
            else _cmbSize.SelectedIndex = 0;

            _chkAutoWeather.Checked = _settings.AutoWeather;
            _chkHotDay.Checked = _settings.HotDayMode;
            UpdateCurrentCityLabel();

            _chkStartup.Checked = PetSettings.IsStartupEnabled();
            _chkAutoUpdate.Checked = _settings.AutoUpdate;
            _chkGlobalHotkey.Checked = _settings.EnableGlobalHotkey;
        }

        private void UpdateCurrentCityLabel()
        {
            string city = !string.IsNullOrEmpty(_settings.WeatherCity) ? _settings.WeatherCity : "Автовизначення за IP";
            string mode = _settings.ManualWeatherCity ? "вручну" : "авто";
            _lblCurrentCity.Text = string.Format("Поточне місто: {0} ({1})", city, mode);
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

            _settings.ShowBed = _chkShowBed.Checked;
            _settings.ShowFoodBowl = _chkShowFoodBowl.Checked;
            _settings.ShowWaterBowl = _chkShowWaterBowl.Checked;

            if (_cmbSize.SelectedIndex == 2) _settings.SizeMultiplier = 2.0f;
            else if (_cmbSize.SelectedIndex == 1) _settings.SizeMultiplier = 1.5f;
            else _settings.SizeMultiplier = 1.0f;

            _settings.AutoWeather = _chkAutoWeather.Checked;
            _settings.HotDayMode = _chkHotDay.Checked;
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

            WeatherService.SearchCityAsync(q, delegate(List<GeoCityResult> results)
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
                            _lstCityResults.Items.Add("Нічого не знайдено");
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
            _suppressEvents = true;
            _chkAutoWeather.Checked = true;
            _chkHotDay.Checked = false;
            _suppressEvents = false;
            UpdateCurrentCityLabel();
            SaveAndNotify(true);
        }

        private static void OnOpenLogsClicked(object sender, EventArgs e)
        {
            try
            {
                string dir = AppLogger.GetLogDirectory();
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Settings", "Failed to open log directory: " + ex.Message);
            }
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
    }
}
