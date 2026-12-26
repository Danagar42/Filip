using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FrenchiePet
{
    internal sealed partial class PetForm : Form
    {
        private const uint AfkSleepThresholdMs = 210000; // 3.5 minutes
        private const int RapidClicksToSleep = 5;
        private const double RapidClickWindowMs = 750.0;
        private const float AutonomousToyIdleDespawnSec = 45.0f;
        private const float AutonomousToyFadeOutSec = 1.5f;
        private const float AutonomousBalloonIdleDespawnSec = 42.0f;

        private readonly SpriteAtlas _atlas;
        private readonly PetSettings _settings;
        private readonly AnimationManifest _manifest;
        private readonly PetNeeds _needs = new PetNeeds();
        private readonly PetLifecycleController _lifecycle = new PetLifecycleController();
        private readonly Dictionary<PetState, IPetState> _states = new Dictionary<PetState, IPetState>();
        private readonly System.Windows.Forms.Timer _tickTimer;
        private readonly Random _rng = new Random();
        private readonly NotifyIcon _trayIcon;
        private ContextMenuStrip _menu;

        private readonly List<FloatingParticle> _particles = new List<FloatingParticle>();
        private readonly List<BalloonProp> _balloons = new List<BalloonProp>();
        private readonly List<ToyProp> _toys = new List<ToyProp>();
        private readonly List<CrumbProp> _crumbs = new List<CrumbProp>();
        private readonly List<ButterflyProp> _butterflies = new List<ButterflyProp>();
        private readonly List<TreasureProp> _treasures = new List<TreasureProp>();
        private FoodBowlProp _foodBowl;
        private WaterBowlProp _waterBowl;
        private BedProp _bed;
        private UmbrellaProp _umbrella;
        private LaserDotProp _laserDot;
        private SunbeamProp _sunbeam;
        private TreasureProp _carriedTreasure;
        private TugRopeProp _tugRope;
        private PomodoroBadgeProp _pomodoroBadge;

        private ToolStripMenuItem _quietSleepMenuItem;
        private ToolStripMenuItem _moodStatusMenuItem;
        private ToolStripMenuItem _chaseMenuItem;
        private ToolStripMenuItem _shimejiMenuItem;
        private ToolStripMenuItem _autonomousMenuItem;
        private ToolStripMenuItem _bedMenuItem;
        private ToolStripMenuItem _bowlMenuItem;
        private ToolStripMenuItem _waterBowlMenuItem;
        private ToolStripMenuItem _umbrellaMenuItem;
        private ToolStripMenuItem _fullscreenMenuItem;
        private ToolStripMenuItem _pauseInCallsMenuItem;
        private ToolStripMenuItem _peekMenuItem;
        private ToolStripMenuItem _hotDayMenuItem;
        private ToolStripMenuItem _autoWeatherMenuItem;
        private ToolStripMenuItem _desktopReactionsMenuItem;
        private ToolStripMenuItem _breakRemindersMenuItem;
        private ToolStripMenuItem _thoughtBubblesMenuItem;
        private ToolStripMenuItem _autoUpdateMenuItem;
        private ToolStripMenuItem _startupMenuItem;
        private ToolStripMenuItem _laserMenuItem;
        private ToolStripMenuItem _size1xItem;
        private ToolStripMenuItem _size15xItem;
        private ToolStripMenuItem _size2xItem;
        private const int HotkeyToggleHideId = 0x4649;
        private const uint VkF = 0x46;
        private const int HotkeyLaserEscId = 0x464A;
        private const uint VkEscape = 0x1B;

        private readonly PomodoroTimer _pomodoro = new PomodoroTimer();
        private bool _reducedMotion = false;
        private bool _temporarilyHidden = false;
        private bool _altPassThroughActive = false;
        private DateTime _hiddenUntilUtc = DateTime.MinValue;
        private bool _hotkeyRegistered = false;
        private bool _laserEscHotkeyRegistered = false;
        private DateTime _lastLunchReactionDate = DateTime.MinValue;
        private DateTime _lastMondaySleepyDate = DateTime.MinValue;
        private DateTime _lastFridayJoyDate = DateTime.MinValue;
        private SettingsForm _settingsForm;
        private FriendshipForm _friendshipForm;
        private ToolStripMenuItem _pomodoroStopItem;
        private ToolStripMenuItem _hideShowNowItem;
        private WelcomeForm _welcomeForm;

        private PetState _state = PetState.Idle;
        private bool _facingRight = true;
        private bool _chaseCursor = false;
        private bool _sitOnWindows = true;
        private bool _pauseInFullscreen = true;
        private bool _pausedForFullscreen = false;
        private bool _pauseInCalls = true;
        private bool _sleepingFromCall
        {
            get { return _lifecycle.SleepingFromCall; }
        }
        private double _callCheckTimerMs = 0;
        private int _callCheckInFlight = 0;
        private volatile bool _lastCallActive = false;
        private bool _peekEnabled = true;
        private bool _autonomousLife = true;
        private float _sizeMultiplier = 1.0f;

        private float _posX;
        private float _posY;
        private float _velX;
        private float _velY;

        private int _frameIndex;
        private double _frameTimerMs;
        private double _stateTimerMs;
        private double _jumpWindupMs;
        private double _eatBiteTimerMs;
        private double _sleepZzzTimerMs;
        private double _fullscreenCheckTimerMs;
        private double _occlusionCheckTimerMs;
        private DateTime _lastTickTime;

        // Window perching & smart Shimeji jumping
        private IntPtr _perchedWindow = IntPtr.Zero;
        private Rectangle _perchedRect = Rectangle.Empty;
        private IntPtr _jumpIgnoreWindow = IntPtr.Zero;
        private bool _hasPlannedJump = false;
        private float _plannedJumpVelX = 0f;
        private float _plannedJumpVelY = 0f;
        private double _windowJumpCooldownMs = 8000.0;
        private int _winShakeLastDir = 0;
        private int _winShakeReversals = 0;
        private double _winShakeTimerMs = 0;
        private double _winClingCooldownMs = 0;

        // Fetch cycle state
        private ToyProp _fetchTarget;
        private FetchPhase _fetchPhase = FetchPhase.ChasingToy;
        private int _toySelfPlayBounces = 0;

        // Autonomous life director timers
        private double _autoToyTimerMs;
        private double _autoExistingToyTimerMs;
        private double _autoSurpriseTimerMs;
        private double _autoBalloonTimerMs;
        private double _autoHungerTimerMs;
        private double _curiosityTimerMs;
        private double _waitForFoodTimerMs;
        private double _waitFoodEmotionTimerMs;
        private bool _curiousArrived;
        private double _curiousHoldTimerMs;

        // Startup greeting scene state
        private bool _greetingArrived;
        private double _greetingHoldTimerMs;
        private float _greetingTargetX;
        private Rectangle _greetingWa = Rectangle.Empty;

        // Screen-edge Peeking state
        private bool _peekFromLeft = true;
        private PeekPhase _peekPhase = PeekPhase.SlidingIn;
        private float _peekProgress = 0f;
        private double _peekHoldTimerMs = 0;
        private double _peekCooldownMs = 50000.0;
        private Rectangle _peekMonitorWa = Rectangle.Empty;

        // Sleep, bed, and 5-click Quiet Mode
        private bool _sleepingFromAfk
        {
            get { return _lifecycle.SleepingFromAfk; }
            set
            {
                if (value) _lifecycle.RequestSleep(SleepReason.Afk);
                else _lifecycle.ReleaseSleep(SleepReason.Afk);
            }
        }
        private bool _forcedSleep
        {
            get { return _lifecycle.IsForcedQuiet; }
            set
            {
                if (value) _lifecycle.RequestSleep(SleepReason.QuietManual);
                else _lifecycle.ForceClearSleep();
            }
        }
        private bool _pendingGoToBedAfterFall
        {
            get { return _lifecycle.PendingGoToBedAfterFall; }
            set { _lifecycle.PendingGoToBedAfterFall = value; }
        }
        private bool _isSleepingInBed = false;
        private bool _isEatingAtBowl = false;
        private double _afkCheckTimerMs = 0;

        // Time-of-day cycle
        private DayPeriod _lastDayPeriod
        {
            get { return _lifecycle.LastDayPeriod; }
            set { _lifecycle.LastDayPeriod = value; }
        }
        private double _dayCycleCheckTimerMs = 5000.0;
        private double _eveningDrowsyTimerMs = 28000.0;
        private bool _sleepingFromNight
        {
            get { return _lifecycle.SleepingFromNight; }
            set
            {
                if (value) _lifecycle.RequestSleep(SleepReason.Night);
                else _lifecycle.ReleaseSleep(SleepReason.Night);
            }
        }
        private bool _nightWakeOverride
        {
            get { return _lifecycle.NightWakeOverride; }
            set { _lifecycle.NightWakeOverride = value; }
        }
        private double _nightWakeOverrideTimerMs
        {
            get { return _lifecycle.NightWakeOverrideTimerMs; }
            set { _lifecycle.NightWakeOverrideTimerMs = value; }
        }
        private bool _isNightVisualMode = false;
        private double _nightVisualPollTimerMs = 0;

        // Open-Meteo real weather & rain shelter
        private readonly WeatherService _weatherService = new WeatherService();
        private bool _autoWeather = true;
        private bool _isRaining = false;
        private bool _isSnowing = false;
        private bool _updatingWeatherUi = false;
        private double _weatherPollTimerMs = 3000.0;
        private DateTime _lastAppliedWeatherUtc = DateTime.MinValue;
        private bool _rainShelterArrived = false;
        private float _rainShelterTargetX = 0f;
        private double _rainShelterCooldownMs = 0;
        private double _rainDropTimerMs = 0;
        private double _snowFlakeTimerMs = 0;
        private double _snowHuntCooldownMs = 20000.0;
        private double _snowShakeTimerMs = 0;
        private double _snowWalkAccumMs = 0;
        private bool _wasRaining = false;
        private double _snowdriftSpawnTimerMs = 8000.0;
        private double _autumnLeafSpawnTimerMs = 15000.0;
        private double _puddleSplashCooldownMs = 0;
        private readonly List<SnowdriftProp> _snowdrifts = new List<SnowdriftProp>();
        private readonly List<PuddleProp> _puddles = new List<PuddleProp>();
        private readonly List<FallingLeafProp> _autumnLeaves = new List<FallingLeafProp>();

        // Water drinking state
        private bool _drinkingArrived = false;
        private double _drinkSipTimerMs = 0;
        private int _drinkSipsRemaining = 0;
        private double _drinkCooldownMs = 0;

        // Desktop event reactions, break reminders, USB & file sniffing
        private readonly DesktopEventMonitor _desktopMonitor = new DesktopEventMonitor();
        private bool _desktopReactions = true;
        private bool _breakReminders = true;
        private bool _showThoughtBubbles = true;
        private double _thoughtBubbleCooldownMs = 4000.0;
        private double _thoughtBubbleHoverCooldownMs = 0;
        private PetDesire _activeThoughtDesire = PetDesire.None;
        private double _typingReactionCooldownMs = 0;
        private double _minimizeJumpCooldownMs = 0;
        private double _recycleDigCooldownMs = 0;
        private double _autoDigTimerMs = 0;
        private float _typingRestTargetX = 0f;
        private bool _typingRestArrived = false;
        private readonly LaserChaseState _laserState = new LaserChaseState();
        private readonly DiggingState _diggingState = new DiggingState();
        private readonly TugOfWarState _tugState = new TugOfWarState();
        private readonly WindowHideSeekState _hideSeekState = new WindowHideSeekState();

        private double _digDustTimerMs { get { return _diggingState.DustTimerMs; } set { _diggingState.DustTimerMs = value; } }
        private enum DigThroughPhase { None, PreDig, Sinking, Underground }
        private bool _digThroughScreen { get { return _diggingState.ThroughScreen; } set { _diggingState.ThroughScreen = value; } }
        private bool _digThroughPendingManual { get { return _diggingState.ThroughPendingManual; } set { _diggingState.ThroughPendingManual = value; } }
        private DigThroughPhase _digThroughPhase = DigThroughPhase.None;
        private float _digBurrowProgress { get { return _diggingState.BurrowProgress; } set { _diggingState.BurrowProgress = value; } }
        private double _digThroughPhaseTotalMs { get { return _diggingState.ThroughPhaseTotalMs; } set { _diggingState.ThroughPhaseTotalMs = value; } }
        private bool _sniffingArrived = false;
        private bool _sniffInPlace = false;
        private float _sniffTargetX = 0f;
        private bool _pendingUsbSniff = false;
        private bool _pendingFileDropSniff = false;
        private double _sniffCooldownMs = 0;

        // Timers for status & particles
        private double _lonelyReminderMs = 45000.0;
        private double _trayStatusTimerMs = 0;
        private double _autoSaveTimerMs = 60000.0;
        private DateTime _suspendUtc = DateTime.MinValue;
        private double _autonomousGlobalCooldownMs = 35000.0;

        // Character quirks, rituals, squash & stretch, sunbeam, butterfly, reunion
        private bool _isLongReunion = false;
        private float _squashX = 1.0f;
        private float _squashY = 1.0f;
        private double _sleepCircleTimerMs = 0;
        private double _sleepCircleFlipTimerMs = 0;
        private double _sleepDreamTimerMs = 0;
        private double _sleepTwitchTimerMs = 0;
        private double _stubbornTimerMs = 0;
        private double _justAteTimerMs = 0;
        private double _cursorWatchCooldownMs = 0;
        private double _startleCooldownMs = 0;
        private Point _lastWatchedCursor = Point.Empty;
        private double _pawPrintTimerMs = 0;
        private double _zoomiesFlipTimerMs = 0;
        private double _zoomiesJumpTimerMs = 0;
        private double _autoButterflyTimerMs = 0;
        private double _autoSunbeamTimerMs = 0;
        private double _butterflyJumpCooldownMs = 0;
        private double _butterflyCatchCooldownMs = 0;
        private int _butterflyCatches = 0;
        private double _sunbeamBaskTimerMs = 0;

        // Frenchie brachycephalic details, heat/panting, dust, and dizziness
        private double _runDustTimerMs = 0;
        private double _sleepBubbleTimerMs = 0;
        private double _snoreSoundTimerMs = 0;
        private double _snortTimerMs = 6000.0;
        private double _pantBreathTimerMs = 0;
        private double _pantSweatTimerMs = 0;
        private double _heatSweatCooldownMs = 0;
        private double _dizzyTimerMs = 0;
        private bool _dizzyPendingAfterDrag = false;
        private int _dragShakeLastX = int.MinValue;
        private int _dragShakeLastDir = 0;
        private int _dragShakeReversals = 0;
        private DateTime _dragShakeLastTime = DateTime.MinValue;

        // Laser pointer state (menu toggle / Esc to stop)
        private bool _laserActive = false;
        private bool _laserMenuRequested = false;
        private LaserPhase _laserPhase { get { return _laserState.Phase; } set { _laserState.Phase = value; } }
        private double _laserMissTimerMs { get { return _laserState.MissTimerMs; } set { _laserState.MissTimerMs = value; } }
        private double _laserPounceCooldownMs { get { return _laserState.PounceCooldownMs; } set { _laserState.PounceCooldownMs = value; } }
        private float _laserMissSlideVelX { get { return _laserState.MissSlideVelX; } set { _laserState.MissSlideVelX = value; } }

        // Tug-of-War state
        private TugPhase _tugPhase { get { return _tugState.Phase; } set { _tugState.Phase = value; } }
        private double _tugTimerMs { get { return _tugState.TimerMs; } set { _tugState.TimerMs = value; } }
        private double _tugInviteHintTimerMs { get { return _tugState.InviteHintTimerMs; } set { _tugState.InviteHintTimerMs = value; } }
        private double _tugDurationMs { get { return _tugState.DurationMs; } set { _tugState.DurationMs = value; } }
        private double _tugDustTimerMs { get { return _tugState.DustTimerMs; } set { _tugState.DustTimerMs = value; } }
        private double _tugPuffTimerMs { get { return _tugState.PuffTimerMs; } set { _tugState.PuffTimerMs = value; } }
        private float _tugTensionPhase { get { return _tugState.TensionPhase; } set { _tugState.TensionPhase = value; } }
        private double _autoTugTimerMs = 0;

        // Window Hide-and-Seek state
        private IntPtr _hideWindowHandle = IntPtr.Zero;
        private Rectangle _hideWindowRect = Rectangle.Empty;
        private bool _hideOnRightEdge = true;
        private float _hideRelY = 0.5f;
        private HideSeekPhase _hidePhase = HideSeekPhase.SlidingOut;
        private float _hideProgress = 0f;
        private double _hideHoldTimerMs = 0;
        private double _hideHintTimerMs = 0;
        private double _autoHideSeekTimerMs = 0;

        // Emotion tracking
        private double _emptyBowlReminderMs = 45000.0;
        private double _playMusicTimerMs = 0;
        private bool _balloonNoticeShown = false;
        private Point _lastChaseCursorPos = Point.Empty;
        private double _chaseQuestionCooldownMs = 0;
        private Point _stationaryCursorPos = Point.Empty;
        private double _stationaryCursorMs = 0;
        private bool _sleepingNearCursor
        {
            get { return _lifecycle.SleepingNearCursor; }
            set
            {
                if (value) _lifecycle.RequestSleep(SleepReason.CursorNap);
                else _lifecycle.ReleaseSleep(SleepReason.CursorNap);
            }
        }
        private float _cursorNapTargetX = 0f;
        private bool _cursorNapPending
        {
            get { return _lifecycle.CursorNapPending; }
            set { _lifecycle.CursorNapPending = value; }
        }

        // Rapid click detection (5 clicks -> go to bed; 2 clicks while in Quiet Sleep -> wake up)
        private int _rapidClickCount = 0;
        private DateTime _lastClickUtc = DateTime.MinValue;

        // Petting detection
        private int _lastPetCursorX = int.MinValue;
        private int _lastPetDir = 0;
        private int _petRubCount = 0;
        private DateTime _lastPetRubTime = DateTime.MinValue;
        private DateTime _lastPetRewardTime = DateTime.MinValue;
        private float _petTravelPx = 0f;
        private double _petOutsideMs = 0;
        private Point _lastPetCursorPos = Point.Empty;
        private bool _isCursorNearPet = false;

        // Balloon / Toy interaction cooldowns
        private double _balloonBoopCooldownMs = 0;
        private double _toyKickCooldownMs = 0;

        // Mouse drag state
        private bool _mouseDown;
        private bool _isDragging;
        private Point _mouseDownScreen;
        private Point _dragOffset;

        // Render deduplication
        private IntPtr _lastRenderedHBitmap = IntPtr.Zero;
        private int _lastRenderedX = int.MinValue;
        private int _lastRenderedY = int.MinValue;
        private int _lastRenderedRow = -1;
        private int _lastRenderedCol = -1;
        private bool _lastRenderedFacing = true;
        private int _lastRenderedSquashKey = 100100;
        private byte _lastRenderedAlpha = 255;

        public PetForm(SpriteAtlas atlas)
        {
            _atlas = atlas;
            _settings = PetSettings.Load();
            Strings.ApplyLanguage(_settings.Language);
            if (string.IsNullOrEmpty(_settings.FirstMetUtc))
            {
                _settings.FirstMetUtc = DateTime.UtcNow.ToString("O");
                _settings.Save();
            }
            if (UserRoutineTracker.RecordArrival(DateTime.Now, _settings))
            {
                _settings.Save();
            }
            if (UserRoutineTracker.IsNearUsualArrival(DateTime.Now, _settings))
            {
                _isLongReunion = true;
            }
            _needs.LoadFromSettings(_settings);
            if (!string.IsNullOrEmpty(_settings.LastSeenUtc))
            {
                DateTime lastSeen;
                if (DateTime.TryParse(_settings.LastSeenUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out lastSeen))
                {
                    TimeSpan elapsed = DateTime.UtcNow - lastSeen.ToUniversalTime();
                    _needs.ApplyOfflineTime(elapsed);
                    if (elapsed.TotalHours >= 12.0)
                    {
                        _isLongReunion = true;
                    }
                }
            }
            string manifestPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "animations.json");
            _manifest = AnimationManifest.LoadDefaultOrFromDisk(manifestPath);
            _sizeMultiplier = _settings.SizeMultiplier;
            _sitOnWindows = _settings.SitOnWindows;
            _pauseInFullscreen = _settings.PauseInFullscreen;
            _pauseInCalls = _settings.PauseInCalls;
            _peekEnabled = _settings.PeekFromEdge;
            _autonomousLife = _settings.AutonomousLife;
            _autoWeather = _settings.AutoWeather;
            _desktopReactions = _settings.DesktopReactions;
            _breakReminders = _settings.BreakReminders;
            _showThoughtBubbles = _settings.ShowThoughtBubbles;
            _reducedMotion = _settings.ReducedMotion;
            _autoDigTimerMs = _rng.Next(600000, 960000);
            InitializeStates();

            // Lively yet calm initial schedule for the autonomous life director
            _autoToyTimerMs = _rng.Next(180000, 300000);
            _autoExistingToyTimerMs = _rng.Next(90000, 150000);
            _autoSurpriseTimerMs = _rng.Next(150000, 270000);
            _autoBalloonTimerMs = _rng.Next(300000, 480000);
            _autoHungerTimerMs = _rng.Next(780000, 1200000);
            _curiosityTimerMs = _rng.Next(120000, 210000);
            _autoButterflyTimerMs = _rng.Next(240000, 420000);
            _autoSunbeamTimerMs = _rng.Next(150000, 300000);
            _peekCooldownMs = _rng.Next(150000, 240000);
            _autoTugTimerMs = _rng.Next(260000, 440000);
            _autoHideSeekTimerMs = _rng.Next(180000, 320000);

            Rectangle primaryWa = Screen.PrimaryScreen.WorkingArea;
            float initialDpi = NativeMethods.GetDpiScaleForPoint(new Point(primaryWa.Left + primaryWa.Width / 2, primaryWa.Bottom - 20));
            _atlas.RebuildScaledFrames(_sizeMultiplier, initialDpi);

            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;

            Size = new Size(_atlas.ScaledWidth, _atlas.ScaledHeight);

            _lastDayPeriod = PetNeeds.GetDayPeriod(DateTime.Now.Hour);
            if (_lastDayPeriod == DayPeriod.Night && _autonomousLife)
            {
                _posX = primaryWa.Left + (primaryWa.Width - _atlas.ScaledWidth) * 0.5f;
                _posY = GetGroundY(primaryWa);
            }
            else
            {
                StartStartupGreeting(primaryWa);
            }
            Location = new Point((int)Math.Round(_posX), (int)Math.Round(_posY));

            _menu = BuildContextMenu();
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _atlas.CreateTrayIcon();
            _trayIcon.Text = Strings.PetName;
            _trayIcon.ContextMenuStrip = _menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += OnTrayDoubleClick;
            UpdateMoodStatusText();

            MouseDown += OnPetMouseDown;
            MouseMove += OnPetMouseMove;
            MouseUp += OnPetMouseUp;
            MouseCaptureChanged += OnPetMouseCaptureChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;

            _lastTickTime = DateTime.UtcNow;
            _tickTimer = new System.Windows.Forms.Timer();
            _tickTimer.Interval = 30;
            _tickTimer.Tick += OnTick;
            _tickTimer.Start();

            if (_settings.AutoUpdate)
            {
                StartUpdateCheck(false);
            }
        }

        private float PhysicsScale
        {
            get { return _sizeMultiplier * _atlas.DpiScale; }
        }

        private static bool IsNightHours()
        {
            int hour = DateTime.Now.Hour;
            return hour >= 22 || hour < 8;
        }

        private static bool IsMorningHours()
        {
            int h = DateTime.Now.Hour;
            return h >= 6 && h < 10;
        }

        private static bool IsLateNightHours()
        {
            int h = DateTime.Now.Hour;
            return h >= 0 && h < 6;
        }

        private static bool IsWeekend()
        {
            DayOfWeek d = DateTime.Now.DayOfWeek;
            return d == DayOfWeek.Saturday || d == DayOfWeek.Sunday;
        }

        private static bool IsWarmAfternoon()
        {
            DateTime now = DateTime.Now;
            bool warmSeason = now.Month >= 5 && now.Month <= 9;
            return (now.Hour >= 12 && now.Hour <= 17) && warmSeason;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)NativeMethods.MA_NOACTIVATE;
                return;
            }
            if (m.Msg == NativeMethods.WM_DEVICECHANGE)
            {
                if (m.WParam.ToInt32() == NativeMethods.DBT_DEVICEARRIVAL)
                {
                    _pendingUsbSniff = true;
                }
            }
            else if (m.Msg == NativeMethods.WM_DROPFILES)
            {
                NativeMethods.DragFinish(m.WParam);
                _pendingFileDropSniff = true;
                return;
            }
            if (m.Msg == NativeMethods.WM_DPICHANGED)
            {
                CheckMonitorDpiChange();
                return;
            }
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HotkeyToggleHideId)
                {
                    SetTemporarilyHidden(!_temporarilyHidden, DateTime.MinValue);
                    return;
                }
                if (id == HotkeyLaserEscId)
                {
                    _laserMenuRequested = false;
                    DeactivateLaserMode();
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            NativeMethods.DragAcceptFiles(Handle, true);
            ApplyGlobalHotkeySetting(_settings.EnableGlobalHotkey);
            if (_settings.ShowBed)
            {
                ToggleBed(true, false);
            }
            if (_settings.ShowFoodBowl)
            {
                ToggleFoodBowl(true, false);
            }
            if (_settings.ShowWaterBowl)
            {
                ToggleWaterBowl(true, false);
            }
            if (_lastDayPeriod == DayPeriod.Night && _autonomousLife)
            {
                _sleepingFromNight = true;
                EnterBedSleep();
            }
            EnsurePetOnTopOfProps();
            RenderCurrentFrame(true);
            string updateNotes = AutoUpdater.ConsumePendingUpdateNotes();
            if (!string.IsNullOrEmpty(updateNotes) && _trayIcon != null)
            {
                try
                {
                    _trayIcon.ShowBalloonTip(5000, Strings.PetName, Strings.FormatUpdatedNotes(updateNotes), ToolTipIcon.Info);
                }
                catch
                {
                }
            }
            if (!_settings.WelcomeShown)
            {
                _settings.WelcomeShown = true;
                _settings.Save();
                try
                {
                    BeginInvoke(new MethodInvoker(ShowWelcomeCard));
                }
                catch
                {
                }
            }
        }

        private void EnsurePetOnTopOfProps()
        {
            if (IsDisposed || !IsHandleCreated || !Visible || _pausedForFullscreen) return;
            NativeMethods.BringToTopWithoutActivate(Handle);
            if (_fetchTarget != null && _fetchTarget.IsCarried && !_fetchTarget.IsDisposed && _fetchTarget.Visible)
            {
                NativeMethods.BringToTopWithoutActivate(_fetchTarget.Handle);
            }
            if (_carriedTreasure != null && _carriedTreasure.IsCarried && !_carriedTreasure.IsDisposed && _carriedTreasure.Visible)
            {
                NativeMethods.BringToTopWithoutActivate(_carriedTreasure.Handle);
            }
            if (_tugRope != null && !_tugRope.IsDisposed && _tugRope.Visible)
            {
                NativeMethods.BringToTopWithoutActivate(_tugRope.Handle);
            }
        }

        private Rectangle GetWorkArea()
        {
            int centerX = (int)Math.Round(_posX + _atlas.ScaledWidth * 0.5f);
            int centerY = (int)Math.Round(_posY + _atlas.ScaledHeight * 0.5f);
            return Screen.FromPoint(new Point(centerX, centerY)).WorkingArea;
        }

        private float GetGroundY(Rectangle workArea)
        {
            return workArea.Bottom - _atlas.ScaledHeight;
        }

        private static bool HasAdjacentScreen(Rectangle currentWa, bool checkLeft)
        {
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                Rectangle bounds = screens[i].Bounds;
                bool verticalOverlap = bounds.Bottom > currentWa.Top && bounds.Top < currentWa.Bottom;
                if (!verticalOverlap) continue;

                if (checkLeft && bounds.Right <= currentWa.Left + 4 && bounds.Left < currentWa.Left)
                {
                    return true;
                }
                if (!checkLeft && bounds.Left >= currentWa.Right - 4 && bounds.Right > currentWa.Right)
                {
                    return true;
                }
            }
            return false;
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (max < min) return min;
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ApplyGlobalHotkeySetting(false);
                UnregisterLaserEscHotkey();
                _needs.SaveToSettings(_settings);
                _settings.Save();
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                SystemEvents.PowerModeChanged -= OnPowerModeChanged;

                if (_tickTimer != null)
                {
                    _tickTimer.Stop();
                    _tickTimer.Dispose();
                }

                ClearAllToys();

                if (_bed != null && !_bed.IsDisposed)
                {
                    _bed.BedClicked -= OnBedClicked;
                    _bed.BedMoved -= OnBedMoved;
                    _bed.PropInteracted -= EnsurePetOnTopOfProps;
                    _bed.Close();
                    _bed.Dispose();
                    _bed = null;
                }

                if (_foodBowl != null && !_foodBowl.IsDisposed)
                {
                    _foodBowl.BowlRefilled -= OnBowlRefilled;
                    _foodBowl.MouseUp -= OnBowlMouseUp;
                    _foodBowl.PropInteracted -= EnsurePetOnTopOfProps;
                    _foodBowl.Close();
                    _foodBowl.Dispose();
                    _foodBowl = null;
                }

                if (_waterBowl != null && !_waterBowl.IsDisposed)
                {
                    _waterBowl.BowlRefilled -= OnWaterBowlRefilled;
                    _waterBowl.MouseUp -= OnWaterBowlMouseUp;
                    _waterBowl.PropInteracted -= EnsurePetOnTopOfProps;
                    _waterBowl.Close();
                    _waterBowl.Dispose();
                    _waterBowl = null;
                }

                if (_desktopMonitor != null)
                {
                    _desktopMonitor.Dispose();
                }

                if (_laserDot != null && !_laserDot.IsDisposed)
                {
                    _laserDot.Close();
                    _laserDot.Dispose();
                    _laserDot = null;
                }

                if (_sunbeam != null && !_sunbeam.IsDisposed)
                {
                    _sunbeam.Close();
                    _sunbeam.Dispose();
                    _sunbeam = null;
                }

                if (_tugRope != null && !_tugRope.IsDisposed)
                {
                    _tugRope.GrabStarted -= OnTugRopeGrabbed;
                    _tugRope.GrabReleased -= OnTugRopeReleased;
                    _tugRope.RightClicked -= OnTugRopeRightClicked;
                    _tugRope.PropInteracted -= EnsurePetOnTopOfProps;
                    _tugRope.Close();
                    _tugRope.Dispose();
                    _tugRope = null;
                }

                if (_pomodoroBadge != null && !_pomodoroBadge.IsDisposed)
                {
                    _pomodoroBadge.Close();
                    _pomodoroBadge.Dispose();
                    _pomodoroBadge = null;
                }

                if (_umbrella != null && !_umbrella.IsDisposed)
                {
                    _umbrella.UmbrellaClicked -= OnUmbrellaClicked;
                    _umbrella.UmbrellaMoved -= OnUmbrellaMoved;
                    _umbrella.PropInteracted -= EnsurePetOnTopOfProps;
                    _umbrella.Close();
                    _umbrella.Dispose();
                    _umbrella = null;
                }

                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    if (_trayIcon.Icon != null) _trayIcon.Icon.Dispose();
                    _trayIcon.Dispose();
                }

                if (_menu != null)
                {
                    _menu.Dispose();
                }

                if (_welcomeForm != null && !_welcomeForm.IsDisposed)
                {
                    _welcomeForm.Close();
                    _welcomeForm.Dispose();
                    _welcomeForm = null;
                }
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.Close();
                    _settingsForm.Dispose();
                    _settingsForm = null;
                }
                if (_friendshipForm != null && !_friendshipForm.IsDisposed)
                {
                    _friendshipForm.Close();
                    _friendshipForm.Dispose();
                    _friendshipForm = null;
                }

                _lastRenderedHBitmap = IntPtr.Zero;
                if (_atlas != null)
                {
                    _atlas.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
