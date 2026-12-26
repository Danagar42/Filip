using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FrenchiePet
{
    internal sealed partial class PetForm
    {
        private ContextMenuStrip BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            _moodStatusMenuItem = new ToolStripMenuItem(Strings.FormatMenuStatus(Strings.TagFull, Strings.TagEnergetic, Strings.TagContent));
            _moodStatusMenuItem.Enabled = false;
            menu.Items.Add(_moodStatusMenuItem);
            menu.Items.Add(new ToolStripSeparator());

            _quietSleepMenuItem = new ToolStripMenuItem(Strings.MenuQuietSleep);
            _quietSleepMenuItem.Click += delegate
            {
                if (_forcedSleep)
                {
                    WakeUpFromQuietSleep();
                }
                else
                {
                    SendToBedQuietly();
                }
            };
            menu.Items.Add(_quietSleepMenuItem);

            _chaseMenuItem = new ToolStripMenuItem(Strings.MenuChaseCursor);
            _chaseMenuItem.CheckOnClick = true;
            _chaseMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _chaseCursor = _chaseMenuItem.Checked;
                if (_chaseCursor)
                {
                    _sleepingFromAfk = false;
                    SetForcedSleep(false);
                    _pendingGoToBedAfterFall = false;
                    ReleaseCarriedToy();
                    ReleaseBedOccupancy();
                    if (_state == PetState.Peeking)
                    {
                        ExitPeekToTaskbar();
                    }
                    DetachFromWindow(true);
                }
            };
            menu.Items.Add(_chaseMenuItem);

            _shimejiMenuItem = new ToolStripMenuItem(Strings.MenuSitOnWindows);
            _shimejiMenuItem.CheckOnClick = true;
            _shimejiMenuItem.Checked = _sitOnWindows;
            _shimejiMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _sitOnWindows = _shimejiMenuItem.Checked;
                _settings.SitOnWindows = _sitOnWindows;
                _settings.Save();
                if (!_sitOnWindows && _perchedWindow != IntPtr.Zero)
                {
                    DetachFromWindow(true);
                }
            };
            menu.Items.Add(_shimejiMenuItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem toysMenu = new ToolStripMenuItem(Strings.MenuBedToysFood);
            _bedMenuItem = new ToolStripMenuItem(Strings.MenuOrangeBed);
            _bedMenuItem.CheckOnClick = true;
            _bedMenuItem.Checked = _settings.ShowBed;
            _bedMenuItem.CheckedChanged += delegate { if (_suppressMenuEvents) return; ToggleBed(_bedMenuItem.Checked, true); };
            toysMenu.DropDownItems.Add(_bedMenuItem);

            _bowlMenuItem = new ToolStripMenuItem(Strings.MenuFoodBowl);
            _bowlMenuItem.CheckOnClick = true;
            _bowlMenuItem.Checked = _settings.ShowFoodBowl;
            _bowlMenuItem.CheckedChanged += delegate { if (_suppressMenuEvents) return; ToggleFoodBowl(_bowlMenuItem.Checked, true); };
            toysMenu.DropDownItems.Add(_bowlMenuItem);

            _waterBowlMenuItem = new ToolStripMenuItem(Strings.MenuWaterBowl);
            _waterBowlMenuItem.CheckOnClick = true;
            _waterBowlMenuItem.Checked = _settings.ShowWaterBowl;
            _waterBowlMenuItem.CheckedChanged += delegate { if (_suppressMenuEvents) return; ToggleWaterBowl(_waterBowlMenuItem.Checked, true); };
            toysMenu.DropDownItems.Add(_waterBowlMenuItem);

            _umbrellaMenuItem = new ToolStripMenuItem(Strings.MenuRainUmbrella);
            _umbrellaMenuItem.CheckOnClick = true;
            _umbrellaMenuItem.Checked = false;
            _umbrellaMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents || _updatingUmbrellaMenu) return;
                ToggleUmbrella(_umbrellaMenuItem.Checked, false);
            };
            toysMenu.DropDownItems.Add(_umbrellaMenuItem);

            toysMenu.DropDownItems.Add(new ToolStripSeparator());
            toysMenu.DropDownItems.Add(Strings.MenuSpawnBalloon, null, delegate { SpawnBalloon(false); });
            toysMenu.DropDownItems.Add(Strings.MenuThrowBall, null, delegate { SpawnToy(ToyKind.Ball, false); });
            toysMenu.DropDownItems.Add(Strings.MenuThrowBone, null, delegate { SpawnToy(ToyKind.Bone, false); });
            toysMenu.DropDownItems.Add(Strings.MenuSpawnButterfly, null, delegate { SpawnButterfly(false); });
            toysMenu.DropDownItems.Add(Strings.MenuSpawnFirefly, null, delegate { SpawnFirefly(false); });
            toysMenu.DropDownItems.Add(Strings.MenuTugOfWar, null, delegate { StartTugOfWar(false); });
            _laserMenuItem = new ToolStripMenuItem(Strings.MenuLaserPointer);
            _laserMenuItem.CheckOnClick = true;
            _laserMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _laserMenuRequested = _laserMenuItem.Checked;
                if (!_laserMenuRequested && _laserActive)
                {
                    DeactivateLaserMode();
                }
            };
            toysMenu.DropDownItems.Add(_laserMenuItem);
            toysMenu.DropDownItems.Add(new ToolStripSeparator());
            toysMenu.DropDownItems.Add(Strings.MenuClearToys, null, delegate { ClearAllToys(); });
            menu.Items.Add(toysMenu);

            ToolStripMenuItem actionMenu = new ToolStripMenuItem(Strings.MenuTriggerAction);
            actionMenu.DropDownItems.Add(Strings.ActionWalk, null, delegate { TriggerManualState(PetState.Walk); });
            actionMenu.DropDownItems.Add(Strings.ActionSit, null, delegate { TriggerManualState(PetState.Sit); });
            actionMenu.DropDownItems.Add(Strings.ActionSleep, null, delegate { TriggerManualSleep(); });
            actionMenu.DropDownItems.Add(Strings.ActionPlay, null, delegate { TriggerManualState(PetState.Play); });
            actionMenu.DropDownItems.Add(Strings.ActionStretch, null, delegate { TriggerManualState(PetState.Stretch); });
            actionMenu.DropDownItems.Add(Strings.ActionYawn, null, delegate { TriggerManualState(PetState.Yawn); });
            actionMenu.DropDownItems.Add(Strings.ActionEarScratch, null, delegate { TriggerManualState(PetState.EarScratch); });
            actionMenu.DropDownItems.Add(Strings.ActionBellyRoll, null, delegate { TriggerManualState(PetState.BellyRoll); });
            actionMenu.DropDownItems.Add(Strings.ActionJump, null, delegate { TriggerManualState(PetState.Jump); });
            actionMenu.DropDownItems.Add(Strings.ActionZoomies, null, delegate { TriggerManualState(PetState.Zoomies); });
            actionMenu.DropDownItems.Add(Strings.ActionPant, null, delegate { TriggerManualPanting(); });
            actionMenu.DropDownItems.Add(Strings.ActionDizzy, null, delegate { TriggerManualState(PetState.Dizzy); SpawnSweatDrop(); });
            actionMenu.DropDownItems.Add(Strings.ActionPeek, null, delegate { TriggerManualPeek(); });
            actionMenu.DropDownItems.Add(Strings.ActionHideSeek, null, delegate { TriggerManualHideSeek(); });
            actionMenu.DropDownItems.Add(Strings.ActionDigThrough, null, delegate { TriggerManualDigThrough(); });
            menu.Items.Add(actionMenu);

            ToolStripMenuItem sizeMenu = new ToolStripMenuItem(Strings.MenuSize);
            _size1xItem = new ToolStripMenuItem("1x", null, delegate { SetScale(1.0f); });
            _size15xItem = new ToolStripMenuItem("1.5x", null, delegate { SetScale(1.5f); });
            _size2xItem = new ToolStripMenuItem("2x", null, delegate { SetScale(2.0f); });
            UpdateSizeCheckmarks();
            sizeMenu.DropDownItems.Add(_size1xItem);
            sizeMenu.DropDownItems.Add(_size15xItem);
            sizeMenu.DropDownItems.Add(_size2xItem);
            menu.Items.Add(sizeMenu);

            ToolStripMenuItem optsMenu = new ToolStripMenuItem(Strings.MenuSettings);
            _autonomousMenuItem = new ToolStripMenuItem(Strings.OptAutonomousLife);
            _autonomousMenuItem.CheckOnClick = true;
            _autonomousMenuItem.Checked = _autonomousLife;
            _autonomousMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _autonomousLife = _autonomousMenuItem.Checked;
                _settings.AutonomousLife = _autonomousLife;
                _settings.Save();
            };
            optsMenu.DropDownItems.Add(_autonomousMenuItem);

            _peekMenuItem = new ToolStripMenuItem(Strings.OptPeekOnMax);
            _peekMenuItem.CheckOnClick = true;
            _peekMenuItem.Checked = _peekEnabled;
            _peekMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _peekEnabled = _peekMenuItem.Checked;
                _settings.PeekFromEdge = _peekEnabled;
                _settings.Save();
                if (!_peekEnabled && _state == PetState.Peeking)
                {
                    ExitPeekToTaskbar();
                }
            };
            optsMenu.DropDownItems.Add(_peekMenuItem);

            _hotDayMenuItem = new ToolStripMenuItem(Strings.OptHotDay);
            _hotDayMenuItem.CheckOnClick = true;
            _hotDayMenuItem.Checked = _needs.HotDayMode;
            _hotDayMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                if (!_updatingWeatherUi && _autoWeather)
                {
                    _autoWeather = false;
                    _settings.AutoWeather = false;
                    _isRaining = false;
                    _isSnowing = false;
                    if (_autoWeatherMenuItem != null)
                    {
                        _updatingWeatherUi = true;
                        try
                        {
                            _autoWeatherMenuItem.Checked = false;
                            _autoWeatherMenuItem.Text = Strings.OptAutoWeather;
                        }
                        finally
                        {
                            _updatingWeatherUi = false;
                        }
                    }
                }
                _needs.HotDayMode = _hotDayMenuItem.Checked;
                _settings.HotDayMode = _needs.HotDayMode;
                _settings.Save();
            };
            optsMenu.DropDownItems.Add(_hotDayMenuItem);

            _autoWeatherMenuItem = new ToolStripMenuItem(Strings.OptAutoWeather);
            _autoWeatherMenuItem.CheckOnClick = true;
            _autoWeatherMenuItem.Checked = _autoWeather;
            _autoWeatherMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents || _updatingWeatherUi) return;
                _autoWeather = _autoWeatherMenuItem.Checked;
                _settings.AutoWeather = _autoWeather;
                if (_autoWeather)
                {
                    _weatherPollTimerMs = 100.0;
                }
                else
                {
                    _isRaining = false;
                    _isSnowing = false;
                    _autoWeatherMenuItem.Text = Strings.OptAutoWeather;
                }
                _settings.Save();
            };
            optsMenu.DropDownItems.Add(_autoWeatherMenuItem);

            _desktopReactionsMenuItem = new ToolStripMenuItem(Strings.OptDesktopReactions);
            _desktopReactionsMenuItem.CheckOnClick = true;
            _desktopReactionsMenuItem.Checked = _desktopReactions;
            _desktopReactionsMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _desktopReactions = _desktopReactionsMenuItem.Checked;
                _settings.DesktopReactions = _desktopReactions;
                _settings.Save();
            };
            optsMenu.DropDownItems.Add(_desktopReactionsMenuItem);

            _breakRemindersMenuItem = new ToolStripMenuItem(Strings.OptBreakReminders);
            _breakRemindersMenuItem.CheckOnClick = true;
            _breakRemindersMenuItem.Checked = _breakReminders;
            _breakRemindersMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _breakReminders = _breakRemindersMenuItem.Checked;
                _settings.BreakReminders = _breakReminders;
                _settings.Save();
            };
            optsMenu.DropDownItems.Add(_breakRemindersMenuItem);

            _thoughtBubblesMenuItem = new ToolStripMenuItem(Strings.OptThoughtBubbles);
            _thoughtBubblesMenuItem.CheckOnClick = true;
            _thoughtBubblesMenuItem.Checked = _showThoughtBubbles;
            _thoughtBubblesMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _showThoughtBubbles = _thoughtBubblesMenuItem.Checked;
                _settings.ShowThoughtBubbles = _showThoughtBubbles;
                _settings.Save();
                if (!_showThoughtBubbles)
                {
                    ClearParticlesOfKind(ParticleKind.ThoughtBubble);
                    _activeThoughtDesire = PetDesire.None;
                }
            };
            optsMenu.DropDownItems.Add(_thoughtBubblesMenuItem);

            _fullscreenMenuItem = new ToolStripMenuItem(Strings.OptFullscreenPause);
            _fullscreenMenuItem.CheckOnClick = true;
            _fullscreenMenuItem.Checked = _pauseInFullscreen;
            _fullscreenMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _pauseInFullscreen = _fullscreenMenuItem.Checked;
                _settings.PauseInFullscreen = _pauseInFullscreen;
                _settings.Save();
                if (!_pauseInFullscreen && _pausedForFullscreen)
                {
                    SetFullscreenPaused(false);
                }
            };
            optsMenu.DropDownItems.Add(_fullscreenMenuItem);

            _pauseInCallsMenuItem = new ToolStripMenuItem(Strings.OptPauseInCalls);
            _pauseInCallsMenuItem.CheckOnClick = true;
            _pauseInCallsMenuItem.Checked = _pauseInCalls;
            _pauseInCallsMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _pauseInCalls = _pauseInCallsMenuItem.Checked;
                _settings.PauseInCalls = _pauseInCalls;
                _settings.Save();
                if (!_pauseInCalls && _sleepingFromCall)
                {
                    if (_lifecycle.ReleaseSleep(SleepReason.Call) && !_pomodoro.IsActive)
                    {
                        WakeUpFromQuietSleep();
                    }
                }
            };
            optsMenu.DropDownItems.Add(_pauseInCallsMenuItem);

            _autoUpdateMenuItem = new ToolStripMenuItem(Strings.OptAutoUpdate);
            _autoUpdateMenuItem.CheckOnClick = true;
            _autoUpdateMenuItem.Checked = _settings.AutoUpdate;
            _autoUpdateMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                _settings.AutoUpdate = _autoUpdateMenuItem.Checked;
                _settings.Save();
            };
            optsMenu.DropDownItems.Add(_autoUpdateMenuItem);

            _startupMenuItem = new ToolStripMenuItem(Strings.OptStartup);
            _startupMenuItem.CheckOnClick = true;
            _startupMenuItem.Checked = PetSettings.IsStartupEnabled();
            _startupMenuItem.CheckedChanged += delegate
            {
                if (_suppressMenuEvents) return;
                PetSettings.SetStartupEnabled(_startupMenuItem.Checked);
            };
            optsMenu.DropDownItems.Add(_startupMenuItem);
            menu.Items.Add(optsMenu);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem pomodoroMenu = new ToolStripMenuItem(Strings.MenuPomodoro);
            pomodoroMenu.DropDownItems.Add(Strings.MenuPomodoro25, null, delegate { StartPomodoro(25, 5, _settings.PomodoroAutoRepeat, false); });
            pomodoroMenu.DropDownItems.Add(Strings.MenuPomodoro50, null, delegate { StartPomodoro(50, 10, _settings.PomodoroAutoRepeat, false); });
            if (_settings.PomodoroWorkMinutes != 25 && _settings.PomodoroWorkMinutes != 50)
            {
                pomodoroMenu.DropDownItems.Add(
                    Strings.FormatPomodoroCustom(_settings.PomodoroWorkMinutes, _settings.PomodoroBreakMinutes),
                    null,
                    delegate { StartPomodoro(_settings.PomodoroWorkMinutes, _settings.PomodoroBreakMinutes, _settings.PomodoroAutoRepeat, false); });
            }
            _pomodoroStopItem = new ToolStripMenuItem(Strings.MenuPomodoroStop, null, delegate { StopPomodoro(); });
            _pomodoroStopItem.Enabled = false;
            pomodoroMenu.DropDownItems.Add(new ToolStripSeparator());
            pomodoroMenu.DropDownItems.Add(_pomodoroStopItem);
            menu.Items.Add(pomodoroMenu);

            ToolStripMenuItem hideMenu = new ToolStripMenuItem(Strings.MenuHidePet);
            hideMenu.DropDownItems.Add(Strings.MenuHide30Min, null, delegate { HideTemporarily(30); });
            hideMenu.DropDownItems.Add(Strings.MenuHide1Hour, null, delegate { HideTemporarily(60); });
            _hideShowNowItem = new ToolStripMenuItem(Strings.MenuShowNow, null, delegate { SetTemporarilyHidden(false, DateTime.MinValue); });
            _hideShowNowItem.Enabled = false;
            hideMenu.DropDownItems.Add(new ToolStripSeparator());
            hideMenu.DropDownItems.Add(_hideShowNowItem);
            menu.Items.Add(hideMenu);

            menu.Items.Add(Strings.MenuFriendship, null, delegate { ShowFriendshipForm(); });
            menu.Items.Add(Strings.MenuOpenSettings, null, delegate { ShowSettingsForm(); });
            menu.Items.Add(Strings.MenuCheckUpdates, null, delegate { StartUpdateCheck(true); });
            menu.Items.Add(Strings.MenuHowToPlay, null, delegate { ShowWelcomeCard(); });
            menu.Items.Add(Strings.MenuExit, null, delegate { Close(); });

            return menu;
        }

        private void StartUpdateCheck(bool isManual)
        {
            AutoUpdater.CheckAndApplyAsync(
                isManual,
                delegate(string message)
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (!IsDisposed && _trayIcon != null)
                            {
                                _trayIcon.ShowBalloonTip(3000, Strings.PetName, message, ToolTipIcon.Info);
                            }
                        });
                    }
                    catch
                    {
                    }
                },
                delegate
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (!IsDisposed)
                            {
                                Close();
                            }
                        });
                    }
                    catch
                    {
                    }
                });
        }

        private void ShowWelcomeCard()
        {
            if (_welcomeForm != null && !_welcomeForm.IsDisposed)
            {
                _welcomeForm.BringToFront();
                _welcomeForm.Activate();
                return;
            }

            Icon icon = (_trayIcon != null && _trayIcon.Icon != null) ? _trayIcon.Icon : null;
            _welcomeForm = new WelcomeForm(icon, _settings.GetDaysTogether(), _settings.PetsCount, _settings.GetBondStageText());
            _welcomeForm.FormClosed += delegate { _welcomeForm = null; };
            _welcomeForm.Show();
        }

        private void UpdateSizeCheckmarks()
        {
            if (_size1xItem == null) return;
            _size1xItem.Checked = Math.Abs(_sizeMultiplier - 1.0f) < 0.05f;
            _size15xItem.Checked = Math.Abs(_sizeMultiplier - 1.5f) < 0.05f;
            _size2xItem.Checked = Math.Abs(_sizeMultiplier - 2.0f) < 0.05f;
        }

        private void OnTrayDoubleClick(object sender, EventArgs e)
        {
            if (_pausedForFullscreen) SetFullscreenPaused(false);
            _perchedWindow = IntPtr.Zero;
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            SetForcedSleep(false);
            _pendingGoToBedAfterFall = false;
            ReleaseCarriedToy();
            ReleaseBedOccupancy();

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            _posX = wa.Left + (wa.Width - _atlas.ScaledWidth) * 0.5f;
            _posY = GetGroundY(wa);
            _velX = 0f;
            _velY = 0f;
            CheckMonitorDpiChange();
            _needs.OnSocialInteraction(18f);
            EnterState(PetState.Play);
            SpawnHearts(2);
            SpawnEmotion(ParticleKind.HappyStar);
            RenderCurrentFrame(true);
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke(new MethodInvoker(ClampAllToVisibleScreens));
            }
            catch
            {
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (IsDisposed) return;
            if (e.Mode == PowerModes.Suspend)
            {
                _suspendUtc = DateTime.UtcNow;
                try
                {
                    if (InvokeRequired && IsHandleCreated)
                    {
                        Invoke(new MethodInvoker(delegate
                        {
                            _needs.SaveToSettings(_settings);
                            _settings.Save();
                        }));
                    }
                    else
                    {
                        _needs.SaveToSettings(_settings);
                        _settings.Save();
                    }
                }
                catch
                {
                }
                return;
            }
            if (e.Mode != PowerModes.Resume) return;
            try
            {
                BeginInvoke(new MethodInvoker(HandleSystemResume));
            }
            catch
            {
            }
        }

        private void HandleSystemResume()
        {
            if (IsDisposed) return;
            TimeSpan elapsed = (_suspendUtc != DateTime.MinValue)
                ? (DateTime.UtcNow - _suspendUtc)
                : (DateTime.UtcNow - _lastTickTime);
            _suspendUtc = DateTime.MinValue;
            _lastTickTime = DateTime.UtcNow;
            _needs.ApplyOfflineTime(elapsed);
            ClampAllToVisibleScreens();

            if (!_pausedForFullscreen && !_forcedSleep && _state != PetState.Dragging && _state != PetState.Falling)
            {
                _sleepingFromAfk = false;
                ReleaseBedOccupancy();
                if (elapsed.TotalHours >= 6.0)
                {
                    _isLongReunion = elapsed.TotalHours >= 12.0;
                    StartStartupGreeting(GetWorkArea());
                }
                else
                {
                    EnterState(PetState.Stretch);
                }
                EnsurePetOnTopOfProps();
                RenderCurrentFrame(true);
            }
        }

        private void ClampAllToVisibleScreens()
        {
            if (IsDisposed) return;
            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }
            else if (_state == PetState.Greeting)
            {
                EnterState(PetState.Idle);
            }
            Rectangle wa = GetWorkArea();
            _posX = Clamp(_posX, wa.Left, wa.Right - _atlas.ScaledWidth);
            if (_perchedWindow == IntPtr.Zero && _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Jump)
            {
                _posY = GetGroundY(wa);
            }
            if (_bed != null && !_bed.IsDisposed)
            {
                _bed.PosX = ResolvePropX(_settings.SavedBedRelX, _settings.SavedBedX, wa, _bed.PropWidth, _bed.PosX);
                _bed.SnapToTaskbar();
                if (_isSleepingInBed)
                {
                    _posX = Clamp(_bed.CenterX - _atlas.ScaledWidth * 0.5f, wa.Left, wa.Right - _atlas.ScaledWidth);
                }
            }
            if (_foodBowl != null && !_foodBowl.IsDisposed)
            {
                _foodBowl.PosX = ResolvePropX(_settings.SavedBowlRelX, _settings.SavedBowlX, wa, _foodBowl.PropWidth, _foodBowl.PosX);
                _foodBowl.SnapToTaskbar();
            }
            if (_waterBowl != null && !_waterBowl.IsDisposed)
            {
                _waterBowl.PosX = ResolvePropX(_settings.SavedWaterBowlRelX, _settings.SavedWaterBowlX, wa, _waterBowl.PropWidth, _waterBowl.PosX);
                _waterBowl.SnapToTaskbar();
            }
            if (_umbrella != null && !_umbrella.IsDisposed)
            {
                _umbrella.SnapToTaskbar();
            }
            for (int i = 0; i < _snowdrifts.Count; i++) if (!_snowdrifts[i].IsDisposed) _snowdrifts[i].ClampToWorkArea(wa);
            for (int i = 0; i < _puddles.Count; i++) if (!_puddles[i].IsDisposed) _puddles[i].ClampToWorkArea(wa);
            for (int i = 0; i < _autumnLeaves.Count; i++) if (!_autumnLeaves[i].IsDisposed) _autumnLeaves[i].ClampToWorkArea(wa);
            CheckMonitorDpiChange();
            RenderCurrentFrame(true);
        }

        private void SetScale(float multiplier)
        {
            if (Math.Abs(_sizeMultiplier - multiplier) < 0.01f) return;
            _settings.SizeMultiplier = multiplier;
            _settings.Save();
            ApplyScaleAndDpi(multiplier, _atlas.DpiScale);
        }

        private void ApplyScaleAndDpi(float multiplier, float dpiScale)
        {
            if (dpiScale < 1.0f) dpiScale = 1.0f;
            bool changed = Math.Abs(_sizeMultiplier - multiplier) >= 0.01f || Math.Abs(_atlas.DpiScale - dpiScale) >= 0.02f;
            if (!changed) return;

            float centerX = _posX + _atlas.ScaledWidth * 0.5f;
            float bottomY = _posY + _atlas.ScaledHeight;

            _lastRenderedHBitmap = IntPtr.Zero;

            _sizeMultiplier = multiplier;
            _atlas.RebuildScaledFrames(_sizeMultiplier, dpiScale);
            UpdateSizeCheckmarks();

            if (_state == PetState.Peeking)
            {
                _posX = _peekFromLeft ? _peekMonitorWa.Left : (_peekMonitorWa.Right - _atlas.ScaledWidth);
                _posY = Clamp(_posY, _peekMonitorWa.Top, _peekMonitorWa.Bottom - _atlas.ScaledHeight);
            }
            else
            {
                _posX = centerX - _atlas.ScaledWidth * 0.5f;
                _posY = bottomY - _atlas.ScaledHeight;

                if (_state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Jump)
                {
                    if (_perchedWindow != IntPtr.Zero && WindowSurfaceTracker.TryGetWindowBounds(_perchedWindow, out _perchedRect))
                    {
                        _posX = Clamp(_posX, _perchedRect.Left, _perchedRect.Right - _atlas.ScaledWidth);
                        _posY = _perchedRect.Top - _atlas.ScaledHeight;
                    }
                    else
                    {
                        Rectangle wa = GetWorkArea();
                        float minLeft;
                        float maxRight;
                        GetHorizontalWrapBounds(wa, out minLeft, out maxRight);
                        _posX = Clamp(_posX, minLeft, maxRight - _atlas.ScaledWidth);
                        _posY = GetGroundY(wa);
                    }
                }
            }

            Size = new Size(_atlas.ScaledWidth, _atlas.ScaledHeight);

            float pScale = PhysicsScale;
            for (int i = 0; i < _balloons.Count; i++) _balloons[i].RebuildGraphic(pScale);
            for (int i = 0; i < _toys.Count; i++) _toys[i].RebuildGraphic(pScale);
            for (int i = 0; i < _crumbs.Count; i++) _crumbs[i].RebuildGraphic(pScale);
            for (int i = 0; i < _treasures.Count; i++) _treasures[i].RebuildGraphic(pScale);
            for (int i = 0; i < _butterflies.Count; i++) _butterflies[i].RebuildGraphic(pScale);
            for (int i = 0; i < _snowdrifts.Count; i++) if (!_snowdrifts[i].IsDisposed) _snowdrifts[i].RebuildForScale(pScale);
            for (int i = 0; i < _puddles.Count; i++) if (!_puddles[i].IsDisposed) _puddles[i].RebuildForScale(pScale);
            for (int i = 0; i < _autumnLeaves.Count; i++) if (!_autumnLeaves[i].IsDisposed) _autumnLeaves[i].RebuildForScale(pScale);
            if (_sunbeam != null && !_sunbeam.IsDisposed)
            {
                _sunbeam.RebuildGraphic(pScale);
            }
            if (_laserDot != null && !_laserDot.IsDisposed) _laserDot.RebuildGraphic(pScale);
            if (_tugRope != null && !_tugRope.IsDisposed) _tugRope.RebuildGraphic(pScale);
            if (_foodBowl != null && !_foodBowl.IsDisposed)
            {
                _foodBowl.RebuildGraphic(pScale);
                _foodBowl.SnapToTaskbar();
            }
            if (_waterBowl != null && !_waterBowl.IsDisposed)
            {
                _waterBowl.RebuildGraphic(pScale);
                _waterBowl.SnapToTaskbar();
            }
            if (_umbrella != null && !_umbrella.IsDisposed)
            {
                _umbrella.RebuildGraphic(pScale);
                _umbrella.SnapToTaskbar();
            }
            if (_bed != null && !_bed.IsDisposed)
            {
                _bed.RebuildGraphic(_atlas.SleepScaledWidth);
                _bed.SnapToTaskbar();
                if (_isSleepingInBed)
                {
                    Rectangle bedWa = Screen.FromPoint(new Point((int)Math.Round(_bed.CenterX), (int)Math.Round(_bed.CenterY))).WorkingArea;
                    _posX = Clamp(_bed.CenterX - _atlas.ScaledWidth * 0.5f, bedWa.Left, bedWa.Right - _atlas.ScaledWidth);
                    if (!_atlas.HasBuiltInSleepBed)
                    {
                        _posY = bedWa.Bottom - _atlas.ScaledHeight - (int)Math.Round(_bed.PropHeight * 0.24f);
                    }
                }
            }

            RenderCurrentFrame(true);
        }

        private void CheckMonitorDpiChange()
        {
            Point center = new Point((int)Math.Round(_posX + _atlas.ScaledWidth * 0.5f), (int)Math.Round(_posY + _atlas.ScaledHeight * 0.5f));
            float monDpi = NativeMethods.GetDpiScaleForPoint(center);
            if (Math.Abs(monDpi - _atlas.DpiScale) >= 0.05f)
            {
                ApplyScaleAndDpi(_sizeMultiplier, monDpi);
            }
        }

        private void SetFullscreenPaused(bool paused)
        {
            _pausedForFullscreen = paused;
            SetAllVisibility(!paused && !_temporarilyHidden);
        }

        private void HideTemporarily(int minutes)
        {
            DateTime until = minutes > 0 ? DateTime.UtcNow.AddMinutes(minutes) : DateTime.MinValue;
            SetTemporarilyHidden(true, until);
        }

        private void SetTemporarilyHidden(bool hidden, DateTime untilUtc)
        {
            _temporarilyHidden = hidden;
            _hiddenUntilUtc = hidden ? untilUtc : DateTime.MinValue;
            if (_hideShowNowItem != null)
            {
                _hideShowNowItem.Enabled = hidden;
            }
            SetAllVisibility(!_pausedForFullscreen && !_temporarilyHidden);
        }

        private void SetAllVisibility(bool visible)
        {
            if (!visible)
            {
                Hide();
                if (_bed != null && !_bed.IsDisposed) _bed.Hide();
                if (_foodBowl != null && !_foodBowl.IsDisposed) _foodBowl.Hide();
                if (_waterBowl != null && !_waterBowl.IsDisposed) _waterBowl.Hide();
                if (_umbrella != null && !_umbrella.IsDisposed) _umbrella.Hide();
                for (int i = 0; i < _balloons.Count; i++) _balloons[i].Hide();
                for (int i = 0; i < _toys.Count; i++) _toys[i].Hide();
                for (int i = 0; i < _crumbs.Count; i++) _crumbs[i].Hide();
                for (int i = 0; i < _treasures.Count; i++) _treasures[i].Hide();
                for (int i = 0; i < _butterflies.Count; i++) _butterflies[i].Hide();
                for (int i = 0; i < _snowdrifts.Count; i++) if (!_snowdrifts[i].IsDisposed) _snowdrifts[i].Hide();
                for (int i = 0; i < _puddles.Count; i++) if (!_puddles[i].IsDisposed) _puddles[i].Hide();
                for (int i = 0; i < _autumnLeaves.Count; i++) if (!_autumnLeaves[i].IsDisposed) _autumnLeaves[i].Hide();
                if (_sunbeam != null && !_sunbeam.IsDisposed) _sunbeam.Hide();
                if (_laserDot != null && !_laserDot.IsDisposed) _laserDot.Hide();
                if (_tugRope != null && !_tugRope.IsDisposed) _tugRope.Hide();
                if (_pomodoroBadge != null && !_pomodoroBadge.IsDisposed) _pomodoroBadge.Hide();
            }
            else
            {
                Show();
                RenderCurrentFrame(true);
                if (_sunbeam != null && !_sunbeam.IsDisposed)
                {
                    _sunbeam.Show();
                    _sunbeam.Render(true);
                }
                if (_bed != null && !_bed.IsDisposed && !(_isSleepingInBed && _atlas.HasBuiltInSleepBed && _sleepCircleTimerMs <= 0))
                {
                    _bed.Show();
                    _bed.Render(true);
                }
                if (_foodBowl != null && !_foodBowl.IsDisposed && !_isEatingAtBowl)
                {
                    _foodBowl.Show();
                    _foodBowl.Render(true);
                }
                if (_waterBowl != null && !_waterBowl.IsDisposed)
                {
                    _waterBowl.Show();
                    _waterBowl.Render(true);
                }
                if (_umbrella != null && !_umbrella.IsDisposed)
                {
                    _umbrella.Show();
                    _umbrella.Render(true);
                }
                for (int i = 0; i < _balloons.Count; i++) { _balloons[i].Show(); _balloons[i].Render(true); }
                for (int i = 0; i < _toys.Count; i++) { _toys[i].Show(); _toys[i].Render(true); }
                for (int i = 0; i < _crumbs.Count; i++) { _crumbs[i].Show(); _crumbs[i].Render(true); }
                for (int i = 0; i < _treasures.Count; i++) { _treasures[i].Show(); _treasures[i].Render(true); }
                for (int i = 0; i < _butterflies.Count; i++) { _butterflies[i].Show(); _butterflies[i].Render(true); }
                for (int i = 0; i < _snowdrifts.Count; i++) if (!_snowdrifts[i].IsDisposed) { _snowdrifts[i].Show(); _snowdrifts[i].Render(true); }
                for (int i = 0; i < _puddles.Count; i++) if (!_puddles[i].IsDisposed) { _puddles[i].Show(); _puddles[i].Render(true); }
                for (int i = 0; i < _autumnLeaves.Count; i++) if (!_autumnLeaves[i].IsDisposed) { _autumnLeaves[i].Show(); _autumnLeaves[i].Render(true); }
                if (_tugRope != null && !_tugRope.IsDisposed) { _tugRope.Show(); _tugRope.Render(true); }
                EnsurePetOnTopOfProps();
            }
        }

        private void ApplyGlobalHotkeySetting(bool enabled)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (enabled)
            {
                if (!_hotkeyRegistered)
                {
                    _hotkeyRegistered = NativeMethods.RegisterHotKey(
                        Handle,
                        HotkeyToggleHideId,
                        NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                        VkF);
                    if (!_hotkeyRegistered)
                    {
                        AppLogger.Warn("Hotkey", "Failed to register global hotkey Ctrl+Alt+F.");
                    }
                }
            }
            else if (_hotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, HotkeyToggleHideId);
                _hotkeyRegistered = false;
            }
        }

        private void RegisterLaserEscHotkey()
        {
            if (IsDisposed || !IsHandleCreated || _laserEscHotkeyRegistered) return;
            _laserEscHotkeyRegistered = NativeMethods.RegisterHotKey(
                Handle,
                HotkeyLaserEscId,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                VkEscape);
        }

        private void UnregisterLaserEscHotkey()
        {
            if (!_laserEscHotkeyRegistered) return;
            if (!IsDisposed && IsHandleCreated)
            {
                NativeMethods.UnregisterHotKey(Handle, HotkeyLaserEscId);
            }
            _laserEscHotkeyRegistered = false;
        }

        internal static bool ShouldPersistPomodoroDuration(bool fromCustomSettings)
        {
            return fromCustomSettings;
        }

        private void StartPomodoro(int workMinutes, int breakMinutes)
        {
            StartPomodoro(workMinutes, breakMinutes, _settings.PomodoroAutoRepeat, true);
        }

        private void StartPomodoro(int workMinutes, int breakMinutes, bool autoRepeat)
        {
            StartPomodoro(workMinutes, breakMinutes, autoRepeat, true);
        }

        private void StartPomodoro(int workMinutes, int breakMinutes, bool autoRepeat, bool persistCustomDuration)
        {
            if (ShouldPersistPomodoroDuration(persistCustomDuration))
            {
                _settings.PomodoroWorkMinutes = workMinutes;
                _settings.PomodoroBreakMinutes = breakMinutes;
            }
            _settings.PomodoroAutoRepeat = autoRepeat;
            _settings.Save();

            _pomodoro.Start(workMinutes, breakMinutes, autoRepeat);
            if (_pomodoroStopItem != null) _pomodoroStopItem.Enabled = true;

            if (_temporarilyHidden)
            {
                SetTemporarilyHidden(false, DateTime.MinValue);
            }
            SendToBedQuietly(SleepReason.Pomodoro);
            UpdateMoodStatusText();
            ShowTrayBalloon(Strings.FormatPomodoroStarted(workMinutes));
        }

        private void StopPomodoro()
        {
            if (!_pomodoro.IsActive) return;
            _pomodoro.Stop();
            if (_pomodoroBadge != null && !_pomodoroBadge.IsDisposed && _pomodoroBadge.Visible)
            {
                _pomodoroBadge.Hide();
            }
            if (_pomodoroStopItem != null) _pomodoroStopItem.Enabled = false;
            UpdateMoodStatusText();
        }

        private void UpdatePomodoro(double dtMs)
        {
            if (!_pomodoro.IsActive)
            {
                if (_pomodoroBadge != null && !_pomodoroBadge.IsDisposed && _pomodoroBadge.Visible)
                {
                    _pomodoroBadge.Hide();
                }
                return;
            }

            PomodoroEvent ev = _pomodoro.Update(dtMs);
            if (ev == PomodoroEvent.WorkFinished)
            {
                WakeUpFromQuietSleep();
                if (!_pausedForFullscreen && !_temporarilyHidden)
                {
                    EnterState(PetState.Jump);
                    _jumpWindupMs = 0;
                    _velY = -280f * PhysicsScale;
                    SpawnHearts(4);
                }
                ShowTrayBalloon(Strings.FormatPomodoroWorkDone(_pomodoro.BreakMinutes));
            }
            else if (ev == PomodoroEvent.BreakFinished)
            {
                if (_pomodoroStopItem != null) _pomodoroStopItem.Enabled = false;
                ShowTrayBalloon(Strings.PomodoroBreakDone);
            }
            else if (ev == PomodoroEvent.BreakFinishedRestarting)
            {
                if (_temporarilyHidden)
                {
                    SetTemporarilyHidden(false, DateTime.MinValue);
                }
                SendToBedQuietly(SleepReason.Pomodoro);
                ShowTrayBalloon(Strings.FormatPomodoroRestarting(_pomodoro.WorkMinutes, _pomodoro.CompletedSessions + 1));
            }

            UpdatePomodoroHoverBadge();
            UpdateMoodStatusText();
        }

        private void UpdatePomodoroHoverBadge()
        {
            if (!_pomodoro.IsActive || _pausedForFullscreen || _temporarilyHidden)
            {
                if (_pomodoroBadge != null && !_pomodoroBadge.IsDisposed && _pomodoroBadge.Visible)
                {
                    _pomodoroBadge.Hide();
                }
                return;
            }

            Point cur = Cursor.Position;
            bool hoveringBed = false;
            float anchorCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float anchorTopY = _posY + _atlas.TopPadding;

            if (_bed != null && !_bed.IsDisposed && _bed.Visible)
            {
                Rectangle bedBounds = new Rectangle(
                    (int)Math.Floor(_bed.PosX - 8),
                    (int)Math.Floor(_bed.PosY - 12),
                    _bed.PropWidth + 16,
                    _bed.PropHeight + 16);
                if (bedBounds.Contains(cur))
                {
                    hoveringBed = true;
                    anchorCenterX = _bed.CenterX;
                    anchorTopY = _bed.PosY;
                }
            }

            if (!hoveringBed && _isSleepingInBed)
            {
                Rectangle petBounds = new Rectangle(
                    (int)Math.Floor(_posX - 6),
                    (int)Math.Floor(_posY + _atlas.TopPadding - 6),
                    _atlas.ScaledWidth + 12,
                    _atlas.SpriteBodyHeight + 12);
                if (petBounds.Contains(cur))
                {
                    hoveringBed = true;
                }
            }

            if (!hoveringBed)
            {
                if (_pomodoroBadge != null && !_pomodoroBadge.IsDisposed && _pomodoroBadge.Visible)
                {
                    _pomodoroBadge.Hide();
                }
                return;
            }

            if (_pomodoroBadge == null || _pomodoroBadge.IsDisposed)
            {
                _pomodoroBadge = new PomodoroBadgeProp(PhysicsScale);
            }

            string phaseLabel = _pomodoro.Phase == PomodoroPhase.Working ? Strings.PomodoroPhaseWork : Strings.PomodoroPhaseBreak;
            _pomodoroBadge.UpdateContent(
                _pomodoro.FormatRemaining(),
                phaseLabel,
                _pomodoro.PhaseProgressRatio,
                _pomodoro.CompletedSessions + 1,
                PhysicsScale);

            Rectangle wa = Screen.FromPoint(new Point((int)Math.Round(anchorCenterX), (int)Math.Round(anchorTopY))).WorkingArea;
            _pomodoroBadge.PositionAbove(anchorCenterX, anchorTopY, wa);
            if (!_pomodoroBadge.Visible)
            {
                _pomodoroBadge.Show();
                NativeMethods.BringToTopWithoutActivate(_pomodoroBadge.Handle);
            }
        }

        private void ShowTrayBalloon(string text)
        {
            if (_trayIcon == null || string.IsNullOrEmpty(text)) return;
            try
            {
                _trayIcon.ShowBalloonTip(4000, Strings.PetName, text, ToolTipIcon.Info);
            }
            catch
            {
            }
        }

        private void ShowFriendshipForm()
        {
            if (_friendshipForm != null && !_friendshipForm.IsDisposed)
            {
                _friendshipForm.RefreshStats(_settings, _needs);
                _friendshipForm.BringToFront();
                _friendshipForm.Activate();
                return;
            }

            Icon icon = (_trayIcon != null && _trayIcon.Icon != null) ? _trayIcon.Icon : null;
            _friendshipForm = new FriendshipForm(icon, _settings, _needs);
            _friendshipForm.FormClosed += delegate { _friendshipForm = null; };
            _friendshipForm.Show();
        }

        private void ShowSettingsForm()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.BringToFront();
                _settingsForm.Activate();
                return;
            }

            Icon icon = (_trayIcon != null && _trayIcon.Icon != null) ? _trayIcon.Icon : null;
            _settingsForm = new SettingsForm(
                icon,
                _settings,
                ApplySettingsFromDialog,
                delegate { StartUpdateCheck(true); },
                delegate
                {
                    if (_pomodoro.IsActive) StopPomodoro();
                    else StartPomodoro(_settings.PomodoroWorkMinutes, _settings.PomodoroBreakMinutes, _settings.PomodoroAutoRepeat);
                },
                delegate { return _pomodoro.IsActive; });
            _settingsForm.FormClosed += delegate { _settingsForm = null; };
            _settingsForm.Show();
        }

        private bool _suppressMenuEvents = false;

        private void SyncMenuRuntimeState()
        {
            bool prevSuppress = _suppressMenuEvents;
            _suppressMenuEvents = true;
            try
            {
                if (_quietSleepMenuItem != null)
                {
                    _quietSleepMenuItem.Checked = _forcedSleep;
                    _quietSleepMenuItem.Text = _forcedSleep ? Strings.MenuWakeUp : Strings.MenuQuietSleep;
                }
                if (_chaseMenuItem != null) _chaseMenuItem.Checked = _chaseCursor;
                if (_laserMenuItem != null) _laserMenuItem.Checked = _laserMenuRequested || _laserActive;
                if (_umbrellaMenuItem != null)
                {
                    _updatingUmbrellaMenu = true;
                    try
                    {
                        _umbrellaMenuItem.Checked = (_umbrella != null && !_umbrella.IsDisposed && _umbrella.Visible);
                    }
                    finally
                    {
                        _updatingUmbrellaMenu = false;
                    }
                }
                if (_pomodoroStopItem != null) _pomodoroStopItem.Enabled = _pomodoro.IsActive;
                if (_hideShowNowItem != null) _hideShowNowItem.Enabled = _temporarilyHidden;
            }
            finally
            {
                _suppressMenuEvents = prevSuppress;
            }
        }

        private void RebuildContextMenu()
        {
            ContextMenuStrip oldMenu = _menu;
            _menu = BuildContextMenu();
            if (_trayIcon != null)
            {
                _trayIcon.ContextMenuStrip = _menu;
            }
            if (oldMenu != null)
            {
                oldMenu.Dispose();
            }
            SyncMenuRuntimeState();
            UpdateMoodStatusText();
        }

        private int _lastMenuPomodoroWorkMinutes = -1;
        private int _lastMenuPomodoroBreakMinutes = -1;

        private void ApplySettingsFromDialog(bool weatherLocationChanged)
        {
            bool prevEnglish = Strings.UseEnglish;
            Strings.ApplyLanguage(_settings.Language);
            bool languageChanged = (prevEnglish != Strings.UseEnglish);
            bool pomodoroDurationChanged = (_lastMenuPomodoroWorkMinutes != _settings.PomodoroWorkMinutes)
                || (_lastMenuPomodoroBreakMinutes != _settings.PomodoroBreakMinutes);
            _lastMenuPomodoroWorkMinutes = _settings.PomodoroWorkMinutes;
            _lastMenuPomodoroBreakMinutes = _settings.PomodoroBreakMinutes;

            _autonomousLife = _settings.AutonomousLife;
            _reducedMotion = _settings.ReducedMotion;
            _sitOnWindows = _settings.SitOnWindows;
            _peekEnabled = _settings.PeekFromEdge;
            _desktopReactions = _settings.DesktopReactions;
            _breakReminders = _settings.BreakReminders;
            _showThoughtBubbles = _settings.ShowThoughtBubbles;
            _pauseInFullscreen = _settings.PauseInFullscreen;
            _pauseInCalls = _settings.PauseInCalls;
            _autoWeather = _settings.AutoWeather;
            _needs.HotDayMode = _settings.HotDayMode;

            _suppressMenuEvents = true;
            try
            {
                if (_autonomousMenuItem != null) _autonomousMenuItem.Checked = _autonomousLife;
                if (_shimejiMenuItem != null) _shimejiMenuItem.Checked = _sitOnWindows;
                if (_peekMenuItem != null) _peekMenuItem.Checked = _peekEnabled;
                if (_desktopReactionsMenuItem != null) _desktopReactionsMenuItem.Checked = _desktopReactions;
                if (_breakRemindersMenuItem != null) _breakRemindersMenuItem.Checked = _breakReminders;
                if (_thoughtBubblesMenuItem != null) _thoughtBubblesMenuItem.Checked = _showThoughtBubbles;
                if (_fullscreenMenuItem != null) _fullscreenMenuItem.Checked = _pauseInFullscreen;
                if (_pauseInCallsMenuItem != null) _pauseInCallsMenuItem.Checked = _pauseInCalls;
                if (_autoUpdateMenuItem != null) _autoUpdateMenuItem.Checked = _settings.AutoUpdate;
                if (_startupMenuItem != null) _startupMenuItem.Checked = PetSettings.IsStartupEnabled();

                if (!_sitOnWindows && _perchedWindow != IntPtr.Zero) DetachFromWindow(true);
                if (!_peekEnabled && _state == PetState.Peeking) ExitPeekToTaskbar();
                if (!_showThoughtBubbles)
                {
                    ClearParticlesOfKind(ParticleKind.ThoughtBubble);
                    _activeThoughtDesire = PetDesire.None;
                }
                if (!_pauseInFullscreen && _pausedForFullscreen) SetFullscreenPaused(false);

                ToggleBed(_settings.ShowBed, false);
                if (_bedMenuItem != null) _bedMenuItem.Checked = _settings.ShowBed;
                ToggleFoodBowl(_settings.ShowFoodBowl, false);
                if (_bowlMenuItem != null) _bowlMenuItem.Checked = _settings.ShowFoodBowl;
                ToggleWaterBowl(_settings.ShowWaterBowl, false);
                if (_waterBowlMenuItem != null) _waterBowlMenuItem.Checked = _settings.ShowWaterBowl;

                if (Math.Abs(_sizeMultiplier - _settings.SizeMultiplier) > 0.05f)
                {
                    SetScale(_settings.SizeMultiplier);
                }

                _updatingWeatherUi = true;
                try
                {
                    if (_hotDayMenuItem != null) _hotDayMenuItem.Checked = _settings.HotDayMode;
                    if (_autoWeatherMenuItem != null)
                    {
                        _autoWeatherMenuItem.Checked = _autoWeather;
                        if (!_autoWeather) _autoWeatherMenuItem.Text = Strings.OptAutoWeather;
                    }
                }
                finally
                {
                    _updatingWeatherUi = false;
                }
            }
            finally
            {
                _suppressMenuEvents = false;
            }

            if (weatherLocationChanged)
            {
                _weatherService.ResetCache();
                _isRaining = false;
                _isSnowing = false;
                if (_autoWeather)
                {
                    _weatherPollTimerMs = 100.0;
                }
            }
            else if (!_autoWeather)
            {
                _isRaining = false;
                _isSnowing = false;
            }

            ApplyGlobalHotkeySetting(_settings.EnableGlobalHotkey);
            _pomodoro.AutoRepeat = _settings.PomodoroAutoRepeat;
            _settings.Save();

            if (languageChanged || pomodoroDurationChanged)
            {
                RebuildContextMenu();
            }
        }
    }
}
