using System;
using System.Drawing;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed partial class PetForm
    {
        private void InitializeStates()
        {
            _states[PetState.Idle] = new AutonomousBasicState(PetState.Idle);
            _states[PetState.Walk] = new AutonomousBasicState(PetState.Walk);
            _states[PetState.Run] = new AutonomousBasicState(PetState.Run);
            _states[PetState.Sit] = new AutonomousBasicState(PetState.Sit);
            _states[PetState.Sleep] = new AutonomousBasicState(PetState.Sleep);
            _states[PetState.Jump] = new AutonomousBasicState(PetState.Jump);
            _states[PetState.Play] = new AutonomousBasicState(PetState.Play);
            _states[PetState.Stretch] = new AutonomousBasicState(PetState.Stretch);
            _states[PetState.GoingToBed] = new GoingToBedState();
            _states[PetState.Eating] = new EatingState();
            _states[PetState.WaitingForFood] = new WaitingForFoodState();
            _states[PetState.CleaningCrumbs] = new CleaningCrumbsState();
            _states[PetState.Fetching] = new FetchingState();
            _states[PetState.CuriousCursor] = new CuriousCursorState();
            _states[PetState.Greeting] = new GreetingState();
            _states[PetState.Dizzy] = new DizzyState();
            _states[PetState.Panting] = new PantingState();
            _states[PetState.Falling] = new FallingState();
            _states[PetState.Peeking] = new PeekingState();
            _states[PetState.Dragging] = new DraggingState();
            _states[PetState.LaserChase] = _laserState;
            _states[PetState.Zoomies] = new ZoomiesState();
            _states[PetState.ButterflyHunt] = new ButterflyHuntState();
            _states[PetState.RainShelter] = new RainShelterState();
            _states[PetState.TypingRest] = new TypingRestState();
            _states[PetState.Digging] = _diggingState;
            _states[PetState.Drinking] = new DrinkingState();
            _states[PetState.CarryingTreasure] = new CarryingTreasureState();
            _states[PetState.Sniffing] = new SniffingState();
            _states[PetState.TugOfWar] = _tugState;
            _states[PetState.WindowHideSeek] = _hideSeekState;
            _states[PetState.Yawn] = new AutonomousBasicState(PetState.Yawn);
            _states[PetState.EarScratch] = new AutonomousBasicState(PetState.EarScratch);
            _states[PetState.BellyRoll] = new AutonomousBasicState(PetState.BellyRoll);
        }

        private void SetForcedSleep(bool value)
        {
            if (value)
            {
                _lifecycle.RequestSleep(SleepReason.QuietManual);
            }
            else
            {
                _lifecycle.ForceClearSleep();
            }
            if (_quietSleepMenuItem != null)
            {
                bool forced = _lifecycle.IsForcedQuiet;
                _quietSleepMenuItem.Checked = forced;
                _quietSleepMenuItem.Text = forced ? Strings.MenuWakeUp : Strings.MenuQuietSleep;
            }
        }

        private void SendToBedQuietly()
        {
            SendToBedQuietly(SleepReason.QuietManual);
        }

        private void SendToBedQuietly(SleepReason reason)
        {
            _lifecycle.RequestSleep(reason);
            if (_quietSleepMenuItem != null)
            {
                bool forced = _lifecycle.IsForcedQuiet;
                _quietSleepMenuItem.Checked = forced;
                _quietSleepMenuItem.Text = forced ? Strings.MenuWakeUp : Strings.MenuQuietSleep;
            }
            _chaseCursor = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;
            if (_laserActive || _laserMenuRequested) DeactivateLaserMode();
            ReleaseCarriedToy();
            ClearAllToys();

            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }
            else if (_state == PetState.WindowHideSeek)
            {
                ExitWindowHideSeekToTaskbar();
            }

            SpawnZzz();

            if (_state == PetState.Sleep && (_isSleepingInBed || _bed == null || _bed.IsDisposed))
            {
                return;
            }

            if (_perchedWindow != IntPtr.Zero)
            {
                _pendingGoToBedAfterFall = true;
                DetachFromWindow(true);
                if (_state != PetState.Falling)
                {
                    _pendingGoToBedAfterFall = false;
                    StartGoingToBedOrSleepNow();
                }
                return;
            }

            if (_state == PetState.Falling || _state == PetState.Dragging)
            {
                _pendingGoToBedAfterFall = true;
                return;
            }

            StartGoingToBedOrSleepNow();
        }

        private void StartGoingToBedOrSleepNow()
        {
            if (_bed != null && !_bed.IsDisposed)
            {
                EnterState(PetState.GoingToBed);
            }
            else
            {
                EnterState(PetState.Sleep);
            }
        }

        private void WakeUpFromQuietSleep()
        {
            SetForcedSleep(false);
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            _pendingGoToBedAfterFall = false;
            ReleaseBedOccupancy();
            if (_state == PetState.Sleep || _state == PetState.GoingToBed)
            {
                EnterState(PetState.Stretch);
                SpawnHearts(1);
            }
        }

        internal void OnExitEatingState()
        {
            ReleaseFoodBowlOccupancy();
        }

        private void ReleaseFoodBowlOccupancy()
        {
            if (!_isEatingAtBowl) return;
            _isEatingAtBowl = false;

            if (_foodBowl != null && !_foodBowl.IsDisposed && !_pausedForFullscreen)
            {
                if (!_foodBowl.Visible)
                {
                    _foodBowl.Show();
                }
                _foodBowl.Render(true);
                EnsurePetOnTopOfProps();
            }
        }

        private void ReleaseBedOccupancy()
        {
            if (!_isSleepingInBed) return;
            _isSleepingInBed = false;

            if (_bed != null && !_bed.IsDisposed && !_pausedForFullscreen)
            {
                if (!_bed.Visible)
                {
                    _bed.Show();
                }
                _bed.Render(true);
                EnsurePetOnTopOfProps();
            }

            if (_state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Jump && _state != PetState.Peeking && _perchedWindow == IntPtr.Zero)
            {
                _posY = GetGroundY(GetWorkArea());
            }
        }

        private void ReleaseCarriedToy()
        {
            if (_fetchTarget != null)
            {
                if (!_fetchTarget.IsDisposed)
                {
                    _fetchTarget.IsCarried = false;
                    _fetchTarget.PendingFetch = false;
                }
                _fetchTarget = null;
            }
            ReleaseCarriedTreasure();
        }

        private void ReleaseCarriedTreasure()
        {
            if (_carriedTreasure != null)
            {
                if (!_carriedTreasure.IsDisposed && _carriedTreasure.IsCarried)
                {
                    float pScale = PhysicsScale;
                    _carriedTreasure.DropAt((_facingRight ? 35f : -35f) * pScale, -55f * pScale);
                }
                _carriedTreasure = null;
            }
        }

        private void EnterBedSleep()
        {
            if (_bed == null || _bed.IsDisposed)
            {
                EnterState(PetState.Sleep);
                return;
            }

            _bed.SnapToTaskbar();
            Rectangle bedWa = Screen.FromPoint(new Point((int)Math.Round(_bed.CenterX), (int)Math.Round(_bed.CenterY))).WorkingArea;
            _posX = Clamp(_bed.CenterX - _atlas.ScaledWidth * 0.5f, bedWa.Left, bedWa.Right - _atlas.ScaledWidth);
            CheckMonitorDpiChange();

            _isSleepingInBed = true;
            if (_atlas.HasBuiltInSleepBed)
            {
                _posY = GetGroundY(bedWa);
            }
            else
            {
                _posY = bedWa.Bottom - _atlas.ScaledHeight - (int)Math.Round(_bed.PropHeight * 0.24f);
            }

            EnterState(PetState.Sleep);

            if (_atlas.HasBuiltInSleepBed)
            {
                if (_sleepCircleTimerMs <= 0)
                {
                    _bed.Hide();
                }
                else
                {
                    if (!_bed.Visible && !_pausedForFullscreen) _bed.Show();
                    NativeMethods.BringToTopWithoutActivate(Handle);
                }
            }
            else
            {
                if (!_bed.Visible && !_pausedForFullscreen) _bed.Show();
                NativeMethods.BringToTopWithoutActivate(Handle);
            }

            RenderCurrentFrame(true);
        }

        private void TriggerManualState(PetState target)
        {
            _chaseCursor = false;
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            SetForcedSleep(false);
            _pendingGoToBedAfterFall = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;
            ReleaseCarriedToy();
            ReleaseTugRope();

            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }
            else if (_state == PetState.WindowHideSeek)
            {
                ExitWindowHideSeekToTaskbar();
            }

            if (_state == PetState.Dragging || _state == PetState.Falling)
            {
                return;
            }

            ReleaseBedOccupancy();
            EnterState(target);
        }

        private void TriggerManualSleep()
        {
            _chaseCursor = false;
            _sleepingFromAfk = false;
            _sleepingFromNight = false;
            SetForcedSleep(false);
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;
            ReleaseCarriedToy();
            ReleaseTugRope();

            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }
            else if (_state == PetState.WindowHideSeek)
            {
                ExitWindowHideSeekToTaskbar();
            }

            if (_state == PetState.Dragging || _state == PetState.Falling)
            {
                return;
            }

            if (_perchedWindow == IntPtr.Zero && _bed != null && !_bed.IsDisposed)
            {
                EnterState(PetState.GoingToBed);
            }
            else
            {
                EnterState(PetState.Sleep);
            }
        }

        private void EnterDizzyState()
        {
            _dizzyPendingAfterDrag = false;
            _chaseCursor = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;
            if (_laserActive || _laserMenuRequested) DeactivateLaserMode();
            ReleaseCarriedToy();
            ReleaseTugRope();
            ReleaseBedOccupancy();
            EnterState(PetState.Dizzy);
            SpawnSweatDrop();
        }

        private void TriggerManualPanting()
        {
            _needs.HeatExertion = 1.0f;
            TriggerManualState(PetState.Panting);
        }

        private void UpdateHeatAndPanting(float dt, double dtMs)
        {
            if (_heatSweatCooldownMs > 0) _heatSweatCooldownMs -= dtMs;

            if (_forcedSleep || _sleepingFromAfk || _state == PetState.Peeking || _state == PetState.Dragging || _state == PetState.Falling)
            {
                _needs.HeatExertion = Math.Max(0f, _needs.HeatExertion - 0.04f * dt);
                return;
            }

            float heatMult = _needs.HotDayMode ? 2.4f : (IsWarmAfternoon() ? 1.45f : 1.0f);

            if (_state == PetState.Panting)
            {
                _needs.HeatExertion = Math.Max(0f, _needs.HeatExertion - 0.19f * dt);
                return;
            }

            if (IsActivelyRunningOnGround() || (_chaseCursor && _state == PetState.Run))
            {
                _needs.HeatExertion = Math.Min(1.1f, _needs.HeatExertion + 0.105f * heatMult * dt);
            }
            else if (_state == PetState.Jump || _state == PetState.Play)
            {
                _needs.HeatExertion = Math.Min(1.1f, _needs.HeatExertion + 0.045f * heatMult * dt);
            }
            else if (_state == PetState.Walk)
            {
                if (_needs.HotDayMode)
                {
                    _needs.HeatExertion = Math.Min(1.1f, _needs.HeatExertion + 0.055f * dt);
                }
                else
                {
                    _needs.HeatExertion = Math.Max(0f, _needs.HeatExertion - 0.015f * dt);
                }
            }
            else
            {
                float coolRate = _needs.HotDayMode ? 0.025f : 0.065f;
                _needs.HeatExertion = Math.Max(0f, _needs.HeatExertion - coolRate * dt);
            }

            // Show an occasional sweat drop while exerting in warm conditions
            if ((_needs.HotDayMode || IsWarmAfternoon()) && _needs.HeatExertion >= 0.55f && _heatSweatCooldownMs <= 0 &&
                (IsActivelyRunningOnGround() || _state == PetState.Play))
            {
                _heatSweatCooldownMs = _rng.Next(1800, 3200);
                SpawnSweatDrop();
            }

            // Trigger water break or brachycephalic panting break when overheated
            bool canCoolDown = (_state == PetState.Run || _state == PetState.Walk || _state == PetState.Play || _state == PetState.Idle || _state == PetState.Sit);
            float drinkThreshold = _needs.HotDayMode ? 0.50f : 0.72f;
            if (_needs.HeatExertion >= drinkThreshold && canCoolDown && !_chaseCursor && _drinkCooldownMs <= 0)
            {
                if (TryGoDrinkWater())
                {
                    return;
                }
            }

            bool canEnterPanting = canCoolDown;
            if (_needs.HeatExertion >= 1.0f && canEnterPanting && !_chaseCursor)
            {
                EnterState(PetState.Panting);
            }
        }

        private void TriggerManualPeek()
        {
            _chaseCursor = false;
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            SetForcedSleep(false);
            _pendingGoToBedAfterFall = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;

            if (_state == PetState.Dragging || _state == PetState.Falling)
            {
                return;
            }

            StartPeeking(GetWorkArea());
        }

        private void TriggerManualDigThrough()
        {
            _chaseCursor = false;
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            SetForcedSleep(false);
            _pendingGoToBedAfterFall = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;

            if (_state == PetState.Dragging || _state == PetState.Falling)
            {
                return;
            }

            ReleaseCarriedToy();
            ReleaseBedOccupancy();
            DetachFromWindow(false);
            Rectangle wa = GetWorkArea();
            _posY = GetGroundY(wa);
            _digThroughPendingManual = true;
            EnterState(PetState.Digging);
        }

        internal static int ComputeDesiredTickIntervalMs(bool pausedOrHidden, PetState state, int particlesCount, int dynamicPropsCount, bool cursorNearPet)
        {
            if (pausedOrHidden) return 250;
            if (state == PetState.Sleep && particlesCount == 0 && dynamicPropsCount == 0)
            {
                return 100;
            }
            if ((state == PetState.Idle || state == PetState.Sit || state == PetState.RainShelter || state == PetState.TypingRest)
                && particlesCount == 0 && dynamicPropsCount == 0 && !cursorNearPet)
            {
                return 80;
            }
            return 30;
        }

        private void OnTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            double dtMs = (now - _lastTickTime).TotalMilliseconds;
            _lastTickTime = now;
            double maxDt = Math.Max(200.0, _tickTimer.Interval + 100.0);
            if (dtMs <= 0 || dtMs > maxDt) dtMs = _tickTimer.Interval;
            float dt = (float)(dtMs / 1000.0);

            UpdatePomodoro(dtMs);

            if (_temporarilyHidden && _hiddenUntilUtc != DateTime.MinValue && now >= _hiddenUntilUtc)
            {
                SetTemporarilyHidden(false, DateTime.MinValue);
            }

            if (_pauseInFullscreen)
            {
                _fullscreenCheckTimerMs += dtMs;
                if (_fullscreenCheckTimerMs >= 1000.0)
                {
                    _fullscreenCheckTimerMs = 0;
                    bool fs = NativeMethods.IsFullscreenAppActive();
                    if (fs != _pausedForFullscreen)
                    {
                        SetFullscreenPaused(fs);
                    }
                }
            }

            if (_pauseInCalls && !_pausedForFullscreen && !_temporarilyHidden)
            {
                _callCheckTimerMs += dtMs;
                if (_callCheckTimerMs >= 2500.0)
                {
                    _callCheckTimerMs = 0;
                    if (System.Threading.Interlocked.CompareExchange(ref _callCheckInFlight, 1, 0) == 0)
                    {
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                _lastCallActive = NativeMethods.IsCallOrScreenShareActive();
                            }
                            catch
                            {
                            }
                            finally
                            {
                                System.Threading.Interlocked.Exchange(ref _callCheckInFlight, 0);
                            }
                        });
                    }

                    bool inCall = _lastCallActive;
                    if (inCall && !_sleepingFromCall)
                    {
                        if (_lifecycle.RequestSleep(SleepReason.Call))
                        {
                            SendToBedQuietly(SleepReason.Call);
                        }
                    }
                    else if (!inCall && _sleepingFromCall)
                    {
                        if (_lifecycle.ReleaseSleep(SleepReason.Call) && !_pomodoro.IsActive)
                        {
                            WakeUpFromQuietSleep();
                        }
                    }
                }
            }
            else if (!_pauseInCalls && _sleepingFromCall)
            {
                if (_lifecycle.ReleaseSleep(SleepReason.Call) && !_pomodoro.IsActive)
                {
                    WakeUpFromQuietSleep();
                }
            }

            int dynamicPropsCount = _toys.Count + _balloons.Count + _butterflies.Count + _crumbs.Count + _treasures.Count;
            int desiredInterval = ComputeDesiredTickIntervalMs(
                _pausedForFullscreen || _temporarilyHidden,
                _state,
                _particles.Count,
                dynamicPropsCount,
                _isCursorNearPet);
            if (_tickTimer.Interval != desiredInterval)
            {
                _tickTimer.Interval = desiredInterval;
            }

            if (_pausedForFullscreen || _temporarilyHidden)
            {
                return;
            }

            UpdateAltPassThrough();

            if (_balloonBoopCooldownMs > 0) _balloonBoopCooldownMs -= dtMs;
            if (_toyKickCooldownMs > 0) _toyKickCooldownMs -= dtMs;
            if (_windowJumpCooldownMs > 0) _windowJumpCooldownMs -= dtMs;
            if (_chaseQuestionCooldownMs > 0) _chaseQuestionCooldownMs -= dtMs;
            if (_stubbornTimerMs > 0) _stubbornTimerMs -= dtMs;
            if (_justAteTimerMs > 0) _justAteTimerMs -= dtMs;
            if (_cursorWatchCooldownMs > 0) _cursorWatchCooldownMs -= dtMs;
            if (_startleCooldownMs > 0) _startleCooldownMs -= dtMs;
            if (_autonomousGlobalCooldownMs > 0) _autonomousGlobalCooldownMs -= dtMs;
            if (_rainShelterCooldownMs > 0) _rainShelterCooldownMs -= dtMs;
            if (_drinkCooldownMs > 0) _drinkCooldownMs -= dtMs;
            if (_sniffCooldownMs > 0) _sniffCooldownMs -= dtMs;
            if (_snowHuntCooldownMs > 0) _snowHuntCooldownMs -= dtMs;
            if (_snowShakeTimerMs > 0)
            {
                _snowShakeTimerMs -= dtMs;
                float wave = (float)Math.Sin(_snowShakeTimerMs * 0.055);
                _squashX = 1.0f + 0.14f * wave;
                _squashY = 1.0f - 0.10f * wave;
            }

            _autoSaveTimerMs -= dtMs;
            if (_autoSaveTimerMs <= 0)
            {
                _autoSaveTimerMs = 60000.0;
                _needs.SaveToSettings(_settings);
                _settings.Save();
            }

            UpdateSquashAndSleepTwitch(dt, dtMs);
            UpdateProps(dt);
            CleanupAutonomousProps();
            UpdateLaserInput(dtMs);
            UpdateParticles(dt, dtMs);
            UpdateHoverPetting(dtMs);
            UpdateAfkSync(dtMs);
            UpdateDayCycle(dtMs);
            UpdateEmptyBowlEmotion(dtMs);
            UpdateHeatAndPanting(dt, dtMs);
            UpdateNeedsAndMemory(dt, dtMs);
            UpdateThoughtBubble(dtMs);

            Rectangle wa = GetWorkArea();
            float groundY = GetGroundY(wa);
            UpdateWeather(dtMs, wa);
            UpdateDesktopEventReactions(dtMs, wa);
            UpdateCursorNap(dt, dtMs, wa);

            if (_state == PetState.Dragging)
            {
                RenderCurrentFrame(false);
                return;
            }

            if (_state == PetState.Peeking)
            {
                UpdatePeeking(dt, dtMs);
                AdvanceAnimation(dtMs);
                RenderCurrentFrame(false);
                return;
            }

            if (_state == PetState.WindowHideSeek)
            {
                UpdateWindowHideSeek(dt, dtMs);
                AdvanceAnimation(dtMs);
                RenderCurrentFrame(false);
                return;
            }

            if (_state == PetState.Falling)
            {
                UpdateFalling(dt, wa, groundY);
                RenderCurrentFrame(false);
                return;
            }

            float activeLeft = wa.Left;
            float activeRight = wa.Right;
            float activeGroundY = groundY;

            if (_perchedWindow != IntPtr.Zero)
            {
                if (!ValidatePerchedWindow(dtMs, out activeLeft, out activeRight, out activeGroundY))
                {
                    SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Question : ParticleKind.Grumpy);
                    SpawnSweatDrop();
                    DetachFromWindow(true);
                    RenderCurrentFrame(false);
                    return;
                }
            }

            if (_cursorNapPending)
            {
                // Dedicated cursor-nap walk owns horizontal movement; do not double-step in UpdateAutonomousState.
            }
            else if (_state == PetState.GoingToBed)
            {
                _states[PetState.GoingToBed].Update(this, dt, dtMs, wa, groundY, activeLeft, activeRight, activeGroundY);
            }
            else if (_forcedSleep && _state == PetState.Sleep)
            {
                // Stay peacefully asleep in Quiet Mode until user wakes him up
            }
            else if (_chaseCursor && _state != PetState.Jump)
            {
                UpdateChaseCursor(dt, wa);
            }
            else
            {
                IPetState activeState;
                if (_states.TryGetValue(_state, out activeState))
                {
                    activeState.Update(this, dt, dtMs, wa, groundY, activeLeft, activeRight, activeGroundY);
                }
            }

            AdvanceAnimation(dtMs);
            RenderCurrentFrame(false);
        }

        internal void TickAutonomousOrIdle(float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            ToyProp pendingToy = FindPendingFetchToy();
            if (!_sleepingFromAfk && !_forcedSleep && _perchedWindow == IntPtr.Zero && _state != PetState.Jump && _foodBowl != null && !_foodBowl.IsDisposed && _foodBowl.FoodLevel > 0)
            {
                if (_sleepingFromNight) MarkUserNightInteraction();
                ReleaseBedOccupancy();
                SpawnEmotion(ParticleKind.Exclamation);
                EnterState(PetState.Eating);
                return;
            }
            if (!_sleepingFromAfk && !_forcedSleep && !_sleepingFromNight && _perchedWindow == IntPtr.Zero && _state != PetState.Jump && HasGroundedCrumb())
            {
                ReleaseBedOccupancy();
                EnterState(PetState.CleaningCrumbs);
                return;
            }
            if (!_sleepingFromAfk && !_forcedSleep && _perchedWindow == IntPtr.Zero && _state != PetState.Jump && pendingToy != null)
            {
                if (_sleepingFromNight) MarkUserNightInteraction();
                StartFetch(pendingToy);
                return;
            }
            if (!_sleepingFromAfk && !_forcedSleep && !_sleepingFromNight && _perchedWindow == IntPtr.Zero && _state != PetState.Jump && TryPlayBalloonVolleyball(dt, wa, groundY))
            {
                return;
            }

            if (TryTriggerAutonomousDirector(dtMs, wa))
            {
                return;
            }

            if (TryTriggerAutonomousPeek(dtMs))
            {
                return;
            }

            UpdateAutonomousState(dt, dtMs, activeLeft, activeRight, activeGroundY);
            CheckToyCollision();
        }

        internal void UpdateDizzyState(double dtMs, float activeGroundY)
        {
            _posY = activeGroundY;
            _dizzyTimerMs -= dtMs;
            if (_dizzyTimerMs <= 0)
            {
                EnterState(PetState.Idle);
            }
        }

        internal void UpdatePantingState(double dtMs, float activeGroundY)
        {
            _posY = activeGroundY;
            _stateTimerMs -= dtMs;
            if (_stateTimerMs <= 0)
            {
                _needs.HeatExertion = 0.2f;
                if (_perchedWindow == IntPtr.Zero && _needs.Energy < 55f && _rng.Next(100) < 35)
                {
                    EnterSleepOrGoToBed();
                }
                else
                {
                    EnterState(_needs.Energy < 75f ? PetState.Sit : PetState.Idle);
                }
            }
        }

        private void MarkUserNightInteraction()
        {
            _lifecycle.MarkUserNightInteraction(DateTime.Now.Hour);
        }

        private void UpdateDayCycle(double dtMs)
        {
            if (_nightWakeOverride && _nightWakeOverrideTimerMs > 0)
            {
                _nightWakeOverrideTimerMs -= dtMs;
                if (_nightWakeOverrideTimerMs <= 0)
                {
                    _nightWakeOverride = false;
                }
            }

            _dayCycleCheckTimerMs -= dtMs;
            if (_dayCycleCheckTimerMs <= 0)
            {
                _dayCycleCheckTimerMs = 5000.0;
                bool isCalm = (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Sit || _state == PetState.Play);
                bool isBusyInput = _chaseCursor || _laserActive;
                DayCycleAction action = _lifecycle.EvaluateDayCycle(DateTime.Now.Hour, _autonomousLife, isCalm, isBusyInput);

                if (action == DayCycleAction.WakeMorning)
                {
                    ReleaseBedOccupancy();
                    if (_state == PetState.Sleep || _state == PetState.GoingToBed)
                    {
                        EnterState(PetState.Stretch);
                        SpawnHearts(1);
                    }
                }
                else if (action == DayCycleAction.EnterNightSleep)
                {
                    if (_perchedWindow != IntPtr.Zero)
                    {
                        _pendingGoToBedAfterFall = true;
                        DetachFromWindow(true);
                        if (_state != PetState.Falling)
                        {
                            _pendingGoToBedAfterFall = false;
                            StartGoingToBedOrSleepNow();
                        }
                    }
                    else
                    {
                        StartGoingToBedOrSleepNow();
                    }
                }
            }

            if (_lastDayPeriod == DayPeriod.Evening && !_forcedSleep && !_sleepingFromAfk && (_state == PetState.Idle || _state == PetState.Sit))
            {
                _eveningDrowsyTimerMs -= dtMs;
                if (_eveningDrowsyTimerMs <= 0)
                {
                    _eveningDrowsyTimerMs = _rng.Next(24000, 42000);
                    SpawnZzz();
                }
            }

            UpdateTimeAndWeekdayReactions();
        }

        private void UpdateTimeAndWeekdayReactions()
        {
            if (_reducedMotion || _forcedSleep || _sleepingFromAfk || _sleepingFromNight || _state == PetState.Sleep || _state == PetState.Dragging || _state == PetState.Falling)
            {
                return;
            }

            DateTime localNow = DateTime.Now;
            DateTime today = localNow.Date;
            int hour = localNow.Hour;
            int minute = localNow.Minute;

            bool lunchTime = (_settings.RoutineLunchSamples >= UserRoutineTracker.MinSamplesForHabit)
                ? UserRoutineTracker.IsNearUsualLunch(localNow, _settings)
                : (hour == 13 && minute <= 15);
            if (lunchTime && _lastLunchReactionDate != today)
            {
                _lastLunchReactionDate = today;
                SpawnThoughtBubble(PetDesire.Food);
                SpawnEmotion(ParticleKind.Exclamation);
                if (_foodBowl != null && !_foodBowl.IsDisposed && _foodBowl.FoodLevel == 0 && _perchedWindow == IntPtr.Zero &&
                    (_state == PetState.Idle || _state == PetState.Sit || _state == PetState.Walk))
                {
                    EnterState(PetState.WaitingForFood);
                }
                else if (_state == PetState.Idle || _state == PetState.Sit)
                {
                    EnterState(PetState.Jump);
                    _jumpWindupMs = 0;
                    _velY = -220f * PhysicsScale;
                }
            }
            else if (localNow.DayOfWeek == DayOfWeek.Monday && (hour > 8 || (hour == 8 && minute >= 0)) && (hour < 10 || (hour == 10 && minute <= 30)) && _lastMondaySleepyDate != today)
            {
                _lastMondaySleepyDate = today;
                if (_state == PetState.Idle || _state == PetState.Sit)
                {
                    EnterState(PetState.Stretch);
                    SpawnZzz();
                }
            }
            else if (localNow.DayOfWeek == DayOfWeek.Friday && hour >= 17 && hour <= 20 && _lastFridayJoyDate != today)
            {
                _lastFridayJoyDate = today;
                if (_state == PetState.Idle || _state == PetState.Sit || _state == PetState.Walk)
                {
                    EnterState(PetState.Play);
                    SpawnHearts(3);
                }
            }
        }

        private bool TryTriggerAutonomousDirector(double dtMs, Rectangle wa)
        {
            if (!_autonomousLife || _reducedMotion || _forcedSleep || _sleepingFromAfk || _sleepingFromNight || _chaseCursor || _perchedWindow != IntPtr.Zero)
            {
                return false;
            }

            bool isCalmState = (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Sit);
            if (!isCalmState)
            {
                return false;
            }

            bool night = IsNightHours();
            bool lateNight = IsLateNightHours();
            uint userIdleMs = NativeMethods.GetIdleTimeMs();

            // 1. Autonomous hunger -> walk to bowl, ask with MeatIcon/BoneIcon, self-refill if untouched
            if (_foodBowl != null && !_foodBowl.IsDisposed && _foodBowl.FoodLevel == 0 && userIdleMs < 60000)
            {
                _autoHungerTimerMs -= dtMs * (_needs.Hunger >= 68f ? 4.5 : 1.0);
                if (_autoHungerTimerMs <= 0 || _needs.Hunger >= 82f)
                {
                    _autoHungerTimerMs = _rng.Next(1500000, 2400000);
                    ReleaseBedOccupancy();
                    SpawnEmotion(_needs.Hunger >= 65f ? ParticleKind.MeatIcon : ParticleKind.BoneIcon);
                    EnterState(PetState.WaitingForFood);
                    return true;
                }
            }

            if (_autonomousGlobalCooldownMs <= 0 && !lateNight)
            {
                // 2a. Autonomous play with an existing toy already on screen (dribble/juggle or bring to cursor)
                if (_toys.Count > 0 && _needs.Energy > 22f)
                {
                    _autoExistingToyTimerMs -= dtMs * (_needs.Loneliness >= 50f ? 1.8 : 1.0);
                    if (_autoExistingToyTimerMs <= 0)
                    {
                        _autoExistingToyTimerMs = night ? _rng.Next(240000, 360000) : _rng.Next(150000, 270000);
                        ToyProp idleToy = FindIdleToy();
                        if (idleToy != null)
                        {
                            _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                            int bringChance = 48 + (int)Math.Round(_settings.GetBondLevel() * 24f);
                            bool bringToUser = (userIdleMs < 90000 && _rng.Next(100) < bringChance);
                            int bounces = bringToUser ? 0 : _rng.Next(1, 3);
                            StartFetch(idleToy, bounces);
                            return true;
                        }
                    }
                }

                // 2b. Spontaneous toy bring -> dog finds a ball/bone and brings it right to the cursor
                if (_toys.Count == 0 && _balloons.Count == 0 && _crumbs.Count == 0)
                {
                    _autoToyTimerMs -= dtMs * (_needs.Loneliness >= 55f ? 2.2 : 1.0);
                    if (_autoToyTimerMs <= 0)
                    {
                        _autoToyTimerMs = night ? _rng.Next(600000, 900000) : _rng.Next(360000, 600000);
                        if (userIdleMs < 90000 && _needs.Energy > 25f)
                        {
                            _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                            ToyKind kind = (_rng.Next(2) == 0) ? ToyKind.Ball : ToyKind.Bone;
                            SpawnEmotion(ParticleKind.IdeaBulb);
                            SpawnToy(kind, true);
                            return true;
                        }
                    }
                }

                // 2c. Spontaneous Tug-of-War invitation
                if (_tugRope == null && _toys.Count == 0 && _balloons.Count == 0 && _needs.Energy > 38f)
                {
                    _autoTugTimerMs -= dtMs * (_needs.Loneliness >= 50f ? 2.2 : 1.0);
                    if (_autoTugTimerMs <= 0)
                    {
                        _autoTugTimerMs = night ? _rng.Next(480000, 720000) : _rng.Next(280000, 460000);
                        if (userIdleMs < 60000)
                        {
                            _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                            StartTugOfWar(true);
                            return true;
                        }
                    }
                }

                // 3. Spontaneous floating balloon visit
                if (_balloons.Count == 0 && _crumbs.Count == 0)
                {
                    _autoBalloonTimerMs -= dtMs;
                    if (_autoBalloonTimerMs <= 0)
                    {
                        _autoBalloonTimerMs = night ? _rng.Next(720000, 1080000) : _rng.Next(480000, 780000);
                        if (userIdleMs < 90000)
                        {
                            _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                            SpawnBalloon(true);
                            return false;
                        }
                    }
                }

                // 4. Spontaneous friendly curiosity toward the user's cursor (accelerated when lonely)
                _curiosityTimerMs -= dtMs * (_needs.Loneliness >= 60f ? 2.5 : 1.0);
                if (_curiosityTimerMs <= 0)
                {
                    _curiosityTimerMs = night ? _rng.Next(300000, 480000) : _rng.Next(210000, 360000);
                    Point cur = Cursor.Position;
                    float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                    bool cursorInLowerArea = cur.Y >= wa.Top + (int)(wa.Height * 0.25) && cur.Y <= wa.Bottom;
                    bool cursorNearby = Math.Abs(cur.X - petCenterX) > 70f * PhysicsScale && Math.Abs(cur.X - petCenterX) < 580f * PhysicsScale;
                    if (userIdleMs < 25000 && cursorInLowerArea && cursorNearby && wa.Contains(cur))
                    {
                        _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                        ReleaseBedOccupancy();
                        SpawnEmotion(_needs.Loneliness >= 65f ? ParticleKind.SadDrop : ParticleKind.IdeaBulb);
                        EnterState(PetState.CuriousCursor);
                        return true;
                    }
                }

                // 5. Spontaneous butterfly (day) or firefly (evening/night) visit
                if (_butterflies.Count == 0 && _balloons.Count == 0)
                {
                    _autoButterflyTimerMs -= dtMs;
                    if (_autoButterflyTimerMs <= 0)
                    {
                        _autoButterflyTimerMs = _rng.Next(360000, 660000);
                        if (userIdleMs < 90000 && _needs.Energy > 28f)
                        {
                            _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                            if (ShouldSpawnFireflyForHour(DateTime.Now.Hour))
                            {
                                SpawnFirefly(true);
                            }
                            else
                            {
                                SpawnButterfly(true);
                            }
                            return true;
                        }
                    }
                }

                // 5b. Spontaneous micro-surprises: treasure dig (hidden crumb), show-off jump, or playful spin
                if (_needs.Energy > 28f)
                {
                    _autoSurpriseTimerMs -= dtMs;
                    if (_autoSurpriseTimerMs <= 0)
                    {
                        _autoSurpriseTimerMs = night ? _rng.Next(480000, 780000) : _rng.Next(300000, 480000);
                        if (userIdleMs < 90000)
                        {
                            _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                            int roll = _rng.Next(100);
                            float pScale = PhysicsScale;
                            if (roll < 8 && !_reducedMotion && _perchedWindow == IntPtr.Zero)
                            {
                                // Rare surprise: digs straight through the bottom of the screen and falls from the top!
                                _digThroughPendingManual = true;
                                EnterState(PetState.Digging);
                                return true;
                            }
                            else if (roll < 45 && _crumbs.Count < 4)
                            {
                                // Digs up a surprise hidden snack right in front of himself
                                float dir = _facingRight ? 1f : -1f;
                                float crumbX = Clamp(_posX + _atlas.ScaledWidth * (_facingRight ? 0.78f : 0.22f), wa.Left + 24f, wa.Right - 24f);
                                float crumbY = _posY + _atlas.ScaledHeight - 16f * pScale;
                                CrumbProp crumb = new CrumbProp(crumbX, crumbY, dir * _rng.Next(55, 115) * pScale, -_rng.Next(125, 185) * pScale, pScale);
                                if (!_pausedForFullscreen) crumb.Show();
                                _crumbs.Add(crumb);
                                SpawnRunDust();
                                SpawnSparks(6, _facingRight ? 0.76f : 0.24f, 0.78f);
                                SpawnEmotion(ParticleKind.IdeaBulb);
                                return true;
                            }
                            else if (roll < 80)
                            {
                                // Sudden happy show-off hop with sparks & hearts
                                SetSquash(0.84f, 1.22f);
                                SpawnHearts(2);
                                SpawnSparks(6, 0.50f, 0.35f);
                                SpawnEmotion(ParticleKind.HappyStar);
                                EnterState(PetState.Jump);
                                _jumpWindupMs = 0;
                                _velX = (_facingRight ? 1f : -1f) * 65f * pScale;
                                _velY = -245f * pScale;
                                return true;
                            }
                            else
                            {
                                // Playful wiggle & music notes
                                SpawnEmotion(ParticleKind.MusicNote);
                                SpawnSparks(5, 0.50f, 0.30f);
                                EnterState(PetState.Play);
                                return true;
                            }
                        }
                    }
                }
            }

            // 6. Spontaneous daytime sunbeam on the taskbar
            int hour = DateTime.Now.Hour;
            bool weekend = IsWeekend();
            int sunEndHour = weekend ? 18 : 17;
            WeatherSnapshot wxSnap = _weatherService.LatestSnapshot;
            bool isDaytime = (wxSnap == null || !_autoWeather || wxSnap.IsDay);
            if (!_isRaining && isDaytime && hour >= 9 && hour <= sunEndHour && _sunbeam == null && _butterflies.Count == 0)
            {
                _autoSunbeamTimerMs -= dtMs;
                if (_autoSunbeamTimerMs <= 0)
                {
                    _autoSunbeamTimerMs = weekend ? _rng.Next(210000, 390000) : _rng.Next(300000, 540000);
                    SpawnSunbeam();
                }
            }

            // If a sunbeam is active, walk over and bask in it
            if (_sunbeam != null && !_sunbeam.IsDisposed && _stubbornTimerMs <= 0 && _needs.Hunger < 75f)
            {
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float diffX = _sunbeam.CenterX - petCenterX;
                if (Math.Abs(diffX) > 16f * PhysicsScale)
                {
                    _facingRight = diffX > 0;
                    if (_state != PetState.Walk)
                    {
                        EnterState(PetState.Walk);
                    }
                    float speed = 82f * PhysicsScale;
                    MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * (float)(dtMs / 1000.0), wa);
                    return true;
                }
                else
                {
                    _sunbeamBaskTimerMs -= dtMs;
                    if (_sunbeamBaskTimerMs <= 0)
                    {
                        _sunbeamBaskTimerMs = 4500.0;
                        SpawnHearts(1);
                    }
                    if (_state != PetState.Sit && _state != PetState.Sleep)
                    {
                        bool shouldNap = _needs.Energy <= 65f && _rng.Next(100) < 35;
                        EnterState(shouldNap ? PetState.Sleep : PetState.Sit);
                    }
                    return true;
                }
            }

            if (_peekEnabled && userIdleMs < 45000)
            {
                _autoHideSeekTimerMs -= dtMs;
                if (_autoHideSeekTimerMs <= 0)
                {
                    _autoHideSeekTimerMs = night ? _rng.Next(300000, 480000) : _rng.Next(180000, 320000);
                    if (TryStartWindowHideSeek())
                    {
                        _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                        return true;
                    }
                }
            }

            return false;
        }

        private void UpdateEmptyBowlEmotion(double dtMs)
        {
            if (_foodBowl == null || _foodBowl.IsDisposed || _foodBowl.FoodLevel > 0)
            {
                _emptyBowlReminderMs = 90000.0;
                return;
            }

            if (_forcedSleep || _sleepingFromAfk || _state == PetState.Sleep || _state == PetState.Dragging || _state == PetState.Falling || _state == PetState.Peeking || _state == PetState.WaitingForFood)
            {
                return;
            }

            _emptyBowlReminderMs -= dtMs;
            if (_emptyBowlReminderMs <= 0)
            {
                _emptyBowlReminderMs = 90000.0;
                if (_autoHungerTimerMs < 360000.0 || _needs.Hunger >= 60f)
                {
                    SpawnEmotion(_needs.Hunger >= 70f ? ParticleKind.MeatIcon : ParticleKind.BoneIcon);
                }
            }
        }

        private void UpdateAfkSync(double dtMs)
        {
            if (_forcedSleep) return;

            _afkCheckTimerMs += dtMs;
            if (_afkCheckTimerMs < 500.0) return;
            _afkCheckTimerMs = 0;

            uint idleMs = NativeMethods.GetIdleTimeMs();

            if (!_sleepingFromAfk && idleMs >= AfkSleepThresholdMs)
            {
                if (_state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Jump && _state != PetState.Peeking && _state != PetState.WindowHideSeek)
                {
                    _sleepingFromAfk = true;
                    ReleaseCarriedToy();
                    ReleaseTugRope();
                    if (_state != PetState.Sleep && _state != PetState.GoingToBed)
                    {
                        if (_perchedWindow != IntPtr.Zero && _bed != null && !_bed.IsDisposed)
                        {
                            _pendingGoToBedAfterFall = true;
                            DetachFromWindow(true);
                            if (_state != PetState.Falling)
                            {
                                _pendingGoToBedAfterFall = false;
                                EnterState(PetState.GoingToBed);
                            }
                        }
                        else if (_perchedWindow == IntPtr.Zero && _bed != null && !_bed.IsDisposed)
                        {
                            EnterState(PetState.GoingToBed);
                        }
                        else
                        {
                            EnterState(PetState.Sleep);
                        }
                    }
                }
            }
            else if (_sleepingFromAfk && idleMs < 2000)
            {
                _sleepingFromAfk = false;
                if (_state == PetState.Sleep || _state == PetState.GoingToBed)
                {
                    ReleaseBedOccupancy();
                    EnterState(PetState.Stretch);
                }
            }
        }

        internal void UpdateGoingToBed(float dt, Rectangle wa, float groundY)
        {
            if (_bed == null || _bed.IsDisposed)
            {
                EnterState(PetState.Sleep);
                return;
            }

            float pScale = PhysicsScale;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = _bed.CenterX - petCenterX;

            if (IsWithinHorizontalReach(_bed.CenterX, 14f * pScale, wa))
            {
                EnterBedSleep();
                return;
            }

            _facingRight = diffX > 0;
            float speed = (_forcedSleep ? 185f : 115f) * pScale;
            MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
        }

        private void UpdateAutonomousState(float dt, double dtMs, float leftBound, float rightBound, float groundY)
        {
            float pScale = PhysicsScale;

            if (_state == PetState.Jump)
            {
                if (_jumpWindupMs > 0)
                {
                    _jumpWindupMs -= dtMs;
                    _posY = groundY;
                    _frameIndex = 0;
                    if (_jumpWindupMs <= 0)
                    {
                        if (_hasPlannedJump)
                        {
                            _velX = _plannedJumpVelX;
                            _velY = _plannedJumpVelY;
                            _hasPlannedJump = false;
                        }
                        else
                        {
                            _velY = -430f * pScale;
                            _velX = (_facingRight ? 1f : -1f) * _rng.Next(45, 110) * pScale;
                        }
                        SetSquash(0.84f, 1.18f);
                        _frameIndex = 1;
                    }
                    return;
                }

                float prevFeetY = _posY + _atlas.ScaledHeight;
                float gravity = 1150f * pScale;
                _velY += gravity * dt;
                _posX += _velX * dt;
                _posY += _velY * dt;

                CheckMidAirBalloonBoop();

                Rectangle jumpBounds = (_perchedWindow != IntPtr.Zero)
                    ? new Rectangle((int)leftBound, 0, (int)(rightBound - leftBound), 100)
                    : SystemInformation.VirtualScreen;

                if (_posX < jumpBounds.Left)
                {
                    _posX = jumpBounds.Left;
                    _velX = Math.Abs(_velX);
                    _facingRight = true;
                }
                else if (_posX > jumpBounds.Right - _atlas.ScaledWidth)
                {
                    _posX = jumpBounds.Right - _atlas.ScaledWidth;
                    _velX = -Math.Abs(_velX);
                    _facingRight = false;
                }

                if (_velY < -140f * pScale) _frameIndex = 1;
                else if (_velY < 140f * pScale) _frameIndex = 2;
                else _frameIndex = 3;

                if (_sitOnWindows && _perchedWindow == IntPtr.Zero && _velY > 0 && TryLandOnWindowSweep(prevFeetY, _posY + _atlas.ScaledHeight, _jumpIgnoreWindow))
                {
                    bool wasHop = (_jumpIgnoreWindow != IntPtr.Zero);
                    _velX = 0f;
                    _velY = 0f;
                    _jumpIgnoreWindow = IntPtr.Zero;
                    SpawnLandingDust(1.0f);
                    if (wasHop)
                    {
                        SpawnSparks(4, 0.5f, 0.72f);
                    }
                    EnterState(PetState.Idle);
                    return;
                }

                Rectangle currentWa = GetWorkArea();
                float currentGroundY = (_perchedWindow != IntPtr.Zero) ? groundY : GetGroundY(currentWa);

                if (_posY >= currentGroundY)
                {
                    _posY = currentGroundY;
                    _velX = 0f;
                    _velY = 0f;
                    _jumpIgnoreWindow = IntPtr.Zero;
                    SetSquash(1.18f, 0.82f);
                    SpawnLandingDust(1.0f);
                    EnterState(_rng.Next(3) == 0 ? PetState.Play : PetState.Idle);
                }
                return;
            }

            if (!_isSleepingInBed)
            {
                _posY = groundY;
            }

            // Pre-sleep circling ritual
            if (_state == PetState.Sleep && _sleepCircleTimerMs > 0)
            {
                _sleepCircleTimerMs -= dtMs;
                if (_sleepCircleTimerMs <= 0)
                {
                    _sleepCircleTimerMs = 0;
                    if (_isSleepingInBed && _atlas.HasBuiltInSleepBed && _bed != null && !_bed.IsDisposed && _bed.Visible)
                    {
                        _bed.Hide();
                    }
                    return;
                }
                _sleepCircleFlipTimerMs -= dtMs;
                if (_sleepCircleFlipTimerMs <= 0)
                {
                    _sleepCircleFlipTimerMs = 340.0;
                    _facingRight = !_facingRight;
                    SpawnRunDust();
                }
                return;
            }

            // Cursor watching & sudden-cursor startle hop while at rest
            if ((_state == PetState.Idle || _state == PetState.Sit) && !_isSleepingInBed && _stubbornTimerMs <= 0 && _cursorWatchCooldownMs <= 0 && !_isCursorNearPet)
            {
                Point cur = Cursor.Position;
                if (Math.Abs(cur.X - _lastWatchedCursor.X) > 6 || Math.Abs(cur.Y - _lastWatchedCursor.Y) > 6)
                {
                    bool hadPrev = (_lastWatchedCursor != Point.Empty);
                    float moveDx = cur.X - _lastWatchedCursor.X;
                    float moveDy = cur.Y - _lastWatchedCursor.Y;
                    float moveDistSq = moveDx * moveDx + moveDy * moveDy;
                    _lastWatchedCursor = cur;

                    float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                    float petCenterY = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.5f;
                    float dx = cur.X - petCenterX;
                    float dy = cur.Y - petCenterY;

                    // Startle hop if the user suddenly flicks the cursor right next to him
                    if (hadPrev && _startleCooldownMs <= 0 && _perchedWindow == IntPtr.Zero && _needs.Energy > 25f &&
                        moveDistSq > (230f * pScale) * (230f * pScale) &&
                        Math.Abs(dx) < 150f * pScale && Math.Abs(dy) < 130f * pScale)
                    {
                        _startleCooldownMs = 18000.0;
                        _facingRight = dx >= 0;
                        SetSquash(0.84f, 1.22f);
                        SpawnEmotion(ParticleKind.Exclamation);
                        EnterState(PetState.Jump);
                        _jumpWindupMs = 0;
                        _velX = (_facingRight ? -1f : 1f) * 52f * pScale;
                        _velY = -225f * pScale;
                        return;
                    }

                    if (Math.Abs(dx) > 36f * pScale && Math.Abs(dx) < 300f * pScale)
                    {
                        bool shouldFaceRight = dx > 0;
                        if (shouldFaceRight != _facingRight)
                        {
                            _facingRight = shouldFaceRight;
                            _cursorWatchCooldownMs = 450.0;
                        }
                    }
                }
            }

            if (_state == PetState.Walk || _state == PetState.Run)
            {
                float speed = (_state == PetState.Run ? 165f : 72f) * pScale;
                float deltaX = (_facingRight ? speed : -speed) * dt;

                if (_perchedWindow != IntPtr.Zero)
                {
                    _posX += deltaX;
                    if (_posX <= leftBound)
                    {
                        _posX = leftBound;
                        if (_rng.Next(100) < 62 && TryHopToAdjacentWindow(false))
                        {
                            return;
                        }
                        _facingRight = true;
                    }
                    else if (_posX >= rightBound - _atlas.ScaledWidth)
                    {
                        _posX = rightBound - _atlas.ScaledWidth;
                        if (_rng.Next(100) < 62 && TryHopToAdjacentWindow(true))
                        {
                            return;
                        }
                        _facingRight = false;
                    }
                }
                else
                {
                    MoveHorizontallyWithWrap(deltaX, GetWorkArea(), true);
                }
            }

            if (_state == PetState.Stretch || (_state == PetState.Sleep && (_sleepingFromAfk || _forcedSleep || _sleepingFromNight)))
            {
                return;
            }

            _stateTimerMs -= dtMs;
            if (_stateTimerMs <= 0)
            {
                if (_perchedWindow == IntPtr.Zero && (_state == PetState.Walk || _state == PetState.Run) && IsPartiallyOffScreen(GetWorkArea()))
                {
                    return;
                }
                PickNextState();
            }
        }

        private void EnterSleepOrGoToBed()
        {
            if (_perchedWindow == IntPtr.Zero && _bed != null && !_bed.IsDisposed)
            {
                EnterState(PetState.GoingToBed);
            }
            else
            {
                EnterState(PetState.Sleep);
            }
        }

        private void UpdateNeedsAndMemory(float dt, double dtMs)
        {
            _needs.Update(_state, _forcedSleep, _sleepingFromAfk, dt, dtMs);

            // Periodic sad/lonely sigh when ignored for a long time
            if (!_forcedSleep && !_sleepingFromAfk && (_state == PetState.Idle || _state == PetState.Sit) && _needs.Loneliness >= 72f)
            {
                _lonelyReminderMs -= dtMs;
                if (_lonelyReminderMs <= 0)
                {
                    _lonelyReminderMs = _rng.Next(45000, 75000);
                    SpawnEmotion(ParticleKind.SadDrop);
                }
            }

            _trayStatusTimerMs -= dtMs;
            if (_trayStatusTimerMs <= 0)
            {
                _trayStatusTimerMs = 2500.0;
                UpdateMoodStatusText();
            }
        }

        private PetDesire GetCurrentDisplayDesire()
        {
            if (!_showThoughtBubbles || _forcedSleep || _sleepingFromAfk || _pausedForFullscreen)
            {
                return PetDesire.None;
            }

            bool allowedState = (_state == PetState.Idle || _state == PetState.Sit || _state == PetState.Walk ||
                                 _state == PetState.WaitingForFood || _state == PetState.Panting ||
                                 _state == PetState.RainShelter || _state == PetState.TypingRest ||
                                 _state == PetState.CuriousCursor);
            if (!allowedState)
            {
                return PetDesire.None;
            }

            if (_state == PetState.WaitingForFood) return PetDesire.Food;
            if (_state == PetState.Panting) return PetDesire.Water;

            PetDesire desire = _needs.GetPrimaryDesire();
            if (desire == PetDesire.Food && _foodBowl != null && !_foodBowl.IsDisposed && _foodBowl.FoodLevel > 0)
            {
                return PetDesire.None;
            }
            if (desire == PetDesire.Water && _waterBowl != null && !_waterBowl.IsDisposed && _waterBowl.WaterLevel > 0 && _drinkCooldownMs <= 0)
            {
                return PetDesire.None;
            }
            return desire;
        }

        private void UpdateThoughtBubble(double dtMs)
        {
            if (_thoughtBubbleCooldownMs > 0) _thoughtBubbleCooldownMs -= dtMs;
            if (_thoughtBubbleHoverCooldownMs > 0) _thoughtBubbleHoverCooldownMs -= dtMs;

            PetDesire desire = GetCurrentDisplayDesire();
            if (desire == PetDesire.None)
            {
                if (HasParticleOfKind(ParticleKind.ThoughtBubble))
                {
                    ClearParticlesOfKind(ParticleKind.ThoughtBubble);
                }
                _activeThoughtDesire = PetDesire.None;
                return;
            }

            bool hasActive = HasParticleOfKind(ParticleKind.ThoughtBubble);
            if (hasActive)
            {
                if (_activeThoughtDesire != desire)
                {
                    SpawnThoughtBubble(desire);
                }
                return;
            }

            _activeThoughtDesire = PetDesire.None;

            if (_isCursorNearPet && _thoughtBubbleHoverCooldownMs <= 0)
            {
                SpawnThoughtBubble(desire);
                _thoughtBubbleHoverCooldownMs = 6000.0;
                _thoughtBubbleCooldownMs = 12000.0;
                return;
            }

            if (_thoughtBubbleCooldownMs <= 0)
            {
                SpawnThoughtBubble(desire);
                _thoughtBubbleCooldownMs = _needs.IsDesireUrgent(desire)
                    ? _rng.Next(8500, 12500)
                    : _rng.Next(14000, 21000);
            }
        }

        private void UpdateMoodStatusText()
        {
            string moodWord;
            if (_state == PetState.Sleep)
            {
                moodWord = Strings.MoodSleeping;
            }
            else if (_state == PetState.Panting)
            {
                moodWord = Strings.MoodPanting;
            }
            else if (_state == PetState.Dizzy)
            {
                moodWord = Strings.MoodDizzy;
            }
            else if (_state == PetState.LaserChase)
            {
                moodWord = Strings.MoodLaser;
            }
            else if (_state == PetState.Zoomies)
            {
                moodWord = Strings.MoodZoomies;
            }
            else if (_state == PetState.ButterflyHunt)
            {
                bool hasFirefly = false;
                for (int i = 0; i < _butterflies.Count; i++)
                {
                    if (_butterflies[i] != null && !_butterflies[i].IsDisposed && _butterflies[i].IsFirefly)
                    {
                        hasFirefly = true;
                        break;
                    }
                }
                moodWord = hasFirefly ? Strings.MoodFirefly : Strings.MoodButterfly;
            }
            else if (_state == PetState.RainShelter)
            {
                moodWord = Strings.MoodRainShelter;
            }
            else if (_state == PetState.Digging)
            {
                moodWord = Strings.MoodDigging;
            }
            else if (_state == PetState.Drinking)
            {
                moodWord = Strings.MoodDrinking;
            }
            else if (_state == PetState.CarryingTreasure)
            {
                moodWord = Strings.MoodCarryingTreasure;
            }
            else if (_state == PetState.Sniffing)
            {
                moodWord = Strings.MoodSniffing;
            }
            else if (_state == PetState.TugOfWar)
            {
                moodWord = Strings.MoodTugOfWar;
            }
            else if (_state == PetState.WindowHideSeek)
            {
                moodWord = Strings.MoodHideSeek;
            }
            else if (_state == PetState.Yawn)
            {
                moodWord = Strings.MoodYawn;
            }
            else if (_state == PetState.EarScratch)
            {
                moodWord = Strings.MoodEarScratch;
            }
            else if (_state == PetState.BellyRoll)
            {
                moodWord = Strings.MoodBellyRoll;
            }
            else if (_needs.Hunger >= 72f)
            {
                moodWord = Strings.MoodHungry;
            }
            else if (_needs.Energy <= 28f)
            {
                moodWord = Strings.MoodTired;
            }
            else if (_needs.Loneliness >= 68f)
            {
                moodWord = Strings.MoodLonely;
            }
            else
            {
                moodWord = Strings.MoodLively;
            }

            if (_trayIcon != null)
            {
                string trayText = _pomodoro.IsActive
                    ? string.Format("{0} ({1} {2})", Strings.PetName, _pomodoro.Phase == PomodoroPhase.Working ? Strings.PomodoroPhaseWork : Strings.PomodoroPhaseBreak, _pomodoro.FormatRemaining())
                    : Strings.FormatTrayMood(moodWord);
                if (trayText.Length > 63)
                {
                    trayText = trayText.Substring(0, 63);
                }
                if (_trayIcon.Text != trayText)
                {
                    _trayIcon.Text = trayText;
                }
            }

            if (_moodStatusMenuItem != null)
            {
                string hungerTag = _needs.Hunger >= 70f ? Strings.TagHungry : (_needs.Hunger <= 30f ? Strings.TagFull : Strings.TagPeckish);
                string energyTag = _needs.Energy <= 30f ? Strings.TagSleepy : (_needs.Energy >= 70f ? Strings.TagEnergetic : Strings.TagCalm);
                string socialTag = _needs.Loneliness >= 65f ? Strings.TagLonely : Strings.TagContent;
                _moodStatusMenuItem.Text = Strings.FormatMenuStatusWithDays(_settings.GetDaysTogether(), hungerTag, energyTag, socialTag);
            }
        }

        private void PickNextState()
        {
            if (_reducedMotion)
            {
                int roll = _rng.Next(100);
                if (roll < 35)
                {
                    EnterSleepOrGoToBed();
                }
                else if (roll < 70)
                {
                    EnterState(PetState.Sit);
                }
                else
                {
                    EnterState(PetState.Idle);
                }
                return;
            }

            bool night = IsNightHours();
            bool lateNight = IsLateNightHours();

            // Occasionally jump up onto a nearby low non-maximized window when rested
            if (!lateNight && _state != PetState.Sleep && _state != PetState.Stretch)
            {
                int windowJumpChance = night ? 5 : (_needs.Energy > 55f ? 12 : 6);
                if (_perchedWindow == IntPtr.Zero && _sitOnWindows && _windowJumpCooldownMs <= 0 && _needs.Energy > 35f && _rng.Next(100) < windowJumpChance)
                {
                    Rectangle wa = GetWorkArea();
                    if (TryAutonomousJumpToWindow(wa, GetGroundY(wa)))
                    {
                        SpawnEmotion(ParticleKind.IdeaBulb);
                        return;
                    }
                }
            }

            PetState chosen = _needs.PickNextState(_state, PetNeeds.GetDayPeriod(DateTime.Now.Hour), _rng);
            if (chosen == PetState.Sleep)
            {
                EnterSleepOrGoToBed();
            }
            else
            {
                EnterState(chosen);
            }
        }

        private void EnterState(PetState next)
        {
            IPetState prevState;
            if (_states.TryGetValue(_state, out prevState))
            {
                prevState.Exit(this);
            }

            if (next != PetState.Jump)
            {
                _hasPlannedJump = false;
                _jumpIgnoreWindow = IntPtr.Zero;
            }
            if (next != PetState.Walk && next != PetState.Sleep)
            {
                _cursorNapPending = false;
                _sleepingNearCursor = false;
            }

            _state = next;
            _frameIndex = 0;
            _frameTimerMs = 0;
            _velX = 0f;
            _velY = 0f;

            IPetState nextState;
            if (_states.TryGetValue(next, out nextState))
            {
                nextState.Enter(this);
            }
        }

        internal void OnExitSleepState()
        {
            _sleepingFromNight = false;
            ReleaseBedOccupancy();
            ClearParticlesOfKind(ParticleKind.SleepBubble);
        }

        internal void OnExitFetchingState()
        {
            ReleaseCarriedToy();
        }

        internal void OnExitCarryingTreasureState()
        {
            ReleaseCarriedTreasure();
        }

        internal void OnExitDizzyState()
        {
            ClearParticlesOfKind(ParticleKind.DizzyStar);
        }

        internal void OnEnterBasicState(PetState kind)
        {
            switch (kind)
            {
                case PetState.Idle:
                    _stateTimerMs = _rng.Next(4500, 9000);
                    break;
                case PetState.Walk:
                    if (_rng.Next(100) < 40) _facingRight = !_facingRight;
                    _stateTimerMs = _rng.Next(3000, 6200);
                    break;
                case PetState.Run:
                    if (_rng.Next(100) < 35) _facingRight = !_facingRight;
                    _stateTimerMs = _rng.Next(2200, 4200);
                    break;
                case PetState.Sit:
                    _stateTimerMs = _rng.Next(6000, 13000);
                    break;
                case PetState.Sleep:
                    int baseSleepMs = IsNightHours() ? _rng.Next(24000, 42000) : _rng.Next(14000, 26000);
                    _stateTimerMs = _isNightVisualMode ? baseSleepMs * 1.35 : baseSleepMs;
                    _sleepCircleTimerMs = _forcedSleep ? 0 : 1400.0;
                    _sleepCircleFlipTimerMs = 340.0;
                    _sleepZzzTimerMs = 400.0;
                    _sleepBubbleTimerMs = 550.0;
                    _sleepDreamTimerMs = _rng.Next(4500, 8500);
                    _snoreSoundTimerMs = 1200.0;
                    break;
                case PetState.Play:
                    _stateTimerMs = _rng.Next(2600, 4400);
                    _playMusicTimerMs = 350.0;
                    break;
                case PetState.EarScratch:
                    _stateTimerMs = _rng.Next(2200, 3600);
                    break;
                case PetState.BellyRoll:
                    _stateTimerMs = _rng.Next(3200, 4800);
                    SpawnHearts(2);
                    break;
                case PetState.Jump:
                    _jumpWindupMs = 120.0;
                    break;
            }
        }

        internal void OnEnterEatingState() { _eatBiteTimerMs = 420.0; }
        internal void OnEnterCleaningCrumbsState() { _eatBiteTimerMs = 280.0; }
        internal void OnEnterWaitingForFoodState()
        {
            _waitForFoodTimerMs = 150000.0;
            _waitFoodEmotionTimerMs = 600.0;
        }
        internal void OnEnterCuriousCursorState()
        {
            _curiousArrived = false;
            _curiousHoldTimerMs = 0;
            _stateTimerMs = 5500.0;
        }
        internal void OnEnterGreetingState()
        {
            _greetingArrived = false;
            _greetingHoldTimerMs = 0;
            _stateTimerMs = 5500.0;
        }
        internal void OnEnterDizzyState()
        {
            _dizzyTimerMs = _rng.Next(2600, 3400);
            SpawnDizzyStars((float)_dizzyTimerMs);
        }
        internal void OnEnterLaserChaseState()
        {
            _laserPhase = LaserPhase.Chasing;
            _laserPounceCooldownMs = 350.0;
            _laserMissTimerMs = 0;
            _laserMissSlideVelX = 0f;
            _jumpWindupMs = 0;
        }

        internal void OnExitLaserChaseState()
        {
            _laserMissSlideVelX = 0f;
            _jumpWindupMs = 0;
        }

        internal void OnEnterPantingState()
        {
            _stateTimerMs = _rng.Next(4200, 6200);
            _pantBreathTimerMs = 240.0;
            _pantSweatTimerMs = 420.0;
            SpawnSweatDrop();
        }

        internal void OnEnterZoomiesState()
        {
            _stateTimerMs = _rng.Next(5500, 8000);
            _zoomiesFlipTimerMs = _rng.Next(2000, 3600);
            _zoomiesJumpTimerMs = _rng.Next(1100, 1900);
            _pawPrintTimerMs = 80.0;
            SetSquash(0.86f, 1.15f);
            SpawnEmotion(ParticleKind.Exclamation);
            SpawnRunDust();
        }

        internal void OnEnterButterflyHuntState()
        {
            _butterflyJumpCooldownMs = 400.0;
            _butterflyCatchCooldownMs = 0;
            _butterflyCatches = 0;
            _pawPrintTimerMs = 100.0;
        }

        internal void OnEnterRainShelterState()
        {
            _rainShelterArrived = false;
            _stateTimerMs = _rng.Next(20000, 35000);
        }

        internal void UpdateRainShelter(float dt, double dtMs, Rectangle wa, float groundY)
        {
            bool hasUmbrella = (_umbrella != null && !_umbrella.IsDisposed && _umbrella.Visible);
            if (!(_isRaining && _autoWeather) && !hasUmbrella)
            {
                EnterState(PetState.Idle);
                return;
            }

            if (hasUmbrella)
            {
                _rainShelterTargetX = _umbrella.CenterX;
            }

            float pScale = PhysicsScale;
            if (!_rainShelterArrived)
            {
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float diffX = _rainShelterTargetX - petCenterX;
                if (IsWithinHorizontalReach(_rainShelterTargetX, 14f * pScale, wa))
                {
                    _rainShelterArrived = true;
                    _posY = groundY;
                    _facingRight = (petCenterX < wa.Left + wa.Width * 0.5f);
                }
                else
                {
                    _facingRight = diffX > 0;
                    float speed = 92f * pScale;
                    MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
                    _stateTimerMs -= dtMs;
                    if (_stateTimerMs <= 0)
                    {
                        _rainShelterCooldownMs = 45000.0;
                        EnterState(PetState.Idle);
                    }
                }
            }
            else
            {
                _posY = groundY;
                _stateTimerMs -= dtMs;
                if (_stateTimerMs <= 0)
                {
                    _rainShelterCooldownMs = 45000.0;
                    EnterState(PetState.Idle);
                }
            }
        }

        private void UpdateWeather(double dtMs, Rectangle wa)
        {
            if (_autoWeather)
            {
                if (!_weatherService.IsFetching && _weatherService.LastFetchFailed &&
                    _weatherPollTimerMs > 120000.0 && _weatherService.LatestSnapshot == null)
                {
                    _weatherPollTimerMs = 120000.0;
                }
                _weatherPollTimerMs -= dtMs;
                if (_weatherPollTimerMs <= 0)
                {
                    _weatherPollTimerMs = 1800000.0;
                    bool useCachedCoords = _settings.HasWeatherCoords &&
                        !WeatherService.IsAutoCoordsExpired(_settings.ManualWeatherCity, _settings.WeatherCoordsResolvedUtc, DateTime.UtcNow, 12.0);
                    _weatherService.RequestRefreshAsync(
                        useCachedCoords,
                        _settings.WeatherLat,
                        _settings.WeatherLon,
                        _settings.WeatherCity);
                }
            }

            WeatherSnapshot snap = _weatherService.LatestSnapshot;
            if (snap != null && snap.IsValid && snap.FetchedUtc > _lastAppliedWeatherUtc)
            {
                _lastAppliedWeatherUtc = snap.FetchedUtc;
                double resolvedLat, resolvedLon;
                string resolvedCity;
                if (!_settings.ManualWeatherCity && _weatherService.TryGetResolvedCoords(out resolvedLat, out resolvedLon, out resolvedCity))
                {
                    _settings.HasWeatherCoords = true;
                    _settings.WeatherLat = resolvedLat;
                    _settings.WeatherLon = resolvedLon;
                    _settings.WeatherCity = resolvedCity;
                    _settings.WeatherCoordsResolvedUtc = DateTime.UtcNow.ToString("O");
                    _settings.Save();
                }

                if (_autoWeather)
                {
                    _needs.HotDayMode = snap.IsHot;
                    _settings.HotDayMode = snap.IsHot;
                    _isRaining = snap.IsRaining;
                    _isSnowing = snap.IsSnowing;

                    _updatingWeatherUi = true;
                    try
                    {
                        if (_hotDayMenuItem != null) _hotDayMenuItem.Checked = snap.IsHot;
                        if (_autoWeatherMenuItem != null) _autoWeatherMenuItem.Text = Strings.FormatAutoWeatherMenu(snap.TemperatureC, snap.IsRaining, snap.IsSnowing);
                    }
                    finally
                    {
                        _updatingWeatherUi = false;
                    }
                }
            }

            if (_isSnowing && _autoWeather)
            {
                if (!_isSleepingInBed && _state != PetState.Sleep && _state != PetState.Dragging && _state != PetState.Peeking)
                {
                    _snowFlakeTimerMs -= dtMs;
                    if (_snowFlakeTimerMs <= 0)
                    {
                        _snowFlakeTimerMs = _rng.Next(420, 820);
                        SpawnSnowflakes(_rng.Next(1, 3), false);
                    }
                }

                if (_state == PetState.Walk || _state == PetState.Run || _state == PetState.Play || _state == PetState.Zoomies)
                {
                    _snowWalkAccumMs += dtMs;
                }

                if (_snowWalkAccumMs >= 12000.0 && _perchedWindow == IntPtr.Zero &&
                    (_state == PetState.Idle || _state == PetState.Sit || _state == PetState.Walk))
                {
                    _snowWalkAccumMs = 0;
                    _snowShakeTimerMs = 650.0;
                    SpawnSnowflakes(8, true);
                    SpawnSnoutPuff(true);
                }

                if (_snowHuntCooldownMs <= 0 && _autonomousLife && !_forcedSleep && !_sleepingFromAfk && !_sleepingFromNight &&
                    !_chaseCursor && !_laserActive && _perchedWindow == IntPtr.Zero && _needs.Energy > 35f &&
                    (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Sit))
                {
                    _snowHuntCooldownMs = _rng.Next(25000, 45000);
                    _snowWalkAccumMs += 4000.0;
                    float pScale = PhysicsScale;
                    SetSquash(0.84f, 1.22f);
                    SpawnEmotion(ParticleKind.HappyStar);
                    SpawnSnowflakes(5, false);
                    EnterState(PetState.Jump);
                    _jumpWindupMs = 0;
                    _velX = (_facingRight ? 1f : -1f) * 55f * pScale;
                    _velY = -270f * pScale;
                }
            }

            if (_isRaining && _autoWeather)
            {
                if (_umbrella == null || _umbrella.IsDisposed)
                {
                    ToggleUmbrella(true, true);
                }

                if (!_isSleepingInBed && _state != PetState.Sleep && _state != PetState.Dragging && _state != PetState.Peeking)
                {
                    _rainDropTimerMs -= dtMs;
                    if (_rainDropTimerMs <= 0)
                    {
                        _rainDropTimerMs = _rng.Next(650, 1250);
                        SpawnRainDrops(_rng.Next(1, 3));
                    }
                }

                if (_perchedWindow != IntPtr.Zero)
                {
                    DetachFromWindow(true);
                    return;
                }

                if (_rainShelterCooldownMs <= 0 &&
                    _autonomousLife && !_forcedSleep && !_sleepingFromAfk && !_sleepingFromNight &&
                    !_chaseCursor && !_laserActive && _perchedWindow == IntPtr.Zero &&
                    (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Sit))
                {
                    float targetX;
                    if (TryFindWindowShelterX(wa, out targetX))
                    {
                        _rainShelterTargetX = targetX;
                        EnterState(PetState.RainShelter);
                    }
                }
            }
            else if (_umbrella != null && !_umbrella.IsDisposed && _umbrella.IsAutoRain)
            {
                ToggleUmbrella(false, false);
            }

            UpdateSeasonalEffects(dtMs, wa);
        }

        internal static bool IsHolidayGarlandDate(DateTime localDate)
        {
            return localDate.Month == 12 || (localDate.Month == 1 && localDate.Day <= 14);
        }

        internal static bool IsAutumnMonth(int month)
        {
            return month >= 9 && month <= 11;
        }

        private void UpdateSeasonalEffects(double dtMs, Rectangle wa)
        {
            _nightVisualPollTimerMs -= dtMs;
            if (_nightVisualPollTimerMs <= 0)
            {
                _nightVisualPollTimerMs = 30000.0;
                _isNightVisualMode = NativeMethods.IsSystemDarkTheme() || NativeMethods.IsNightLightActive();
            }

            bool currentlyRaining = _isRaining && _autoWeather;
            bool currentlySnowing = _isSnowing && _autoWeather;

            if (_puddleSplashCooldownMs > 0)
            {
                _puddleSplashCooldownMs -= dtMs;
            }

            // Rain just stopped -> spawn 1-2 puddles
            if (_wasRaining && !currentlyRaining && !_temporarilyHidden)
            {
                int toSpawn = Math.Min(2, 3 - _puddles.Count);
                for (int i = 0; i < toSpawn; i++)
                {
                    float px = wa.Left + 100f + (float)_rng.NextDouble() * Math.Max(80f, wa.Width - 200f);
                    PuddleProp puddle = new PuddleProp(px, wa, PhysicsScale);
                    puddle.Show();
                    _puddles.Add(puddle);
                    EnsurePetOnTopOfProps();
                }
            }
            _wasRaining = currentlyRaining;

            // Update puddles & splash when walking through
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float petBottomY = _posY + _atlas.ScaledHeight;
            for (int i = _puddles.Count - 1; i >= 0; i--)
            {
                PuddleProp p = _puddles[i];
                if (p.IsDisposed)
                {
                    _puddles.RemoveAt(i);
                    continue;
                }
                p.Step(dtMs);
                if (p.IsExpired)
                {
                    p.Close();
                    p.Dispose();
                    _puddles.RemoveAt(i);
                    continue;
                }
                if (!_temporarilyHidden && _puddleSplashCooldownMs <= 0 &&
                    (_state == PetState.Walk || _state == PetState.Run || _state == PetState.Zoomies) &&
                    Math.Abs(petBottomY - wa.Bottom) < 18f &&
                    petCenterX >= p.PosX && petCenterX <= p.PosX + p.PropWidth)
                {
                    _puddleSplashCooldownMs = 3500.0;
                    SpawnRainDrops(3);
                }
            }

            // Snowdrifts on taskbar while snowing
            if (currentlySnowing && !_temporarilyHidden)
            {
                _snowdriftSpawnTimerMs -= dtMs;
                if (_snowdriftSpawnTimerMs <= 0)
                {
                    _snowdriftSpawnTimerMs = 14000.0;
                    bool grew = false;
                    for (int i = 0; i < _snowdrifts.Count; i++)
                    {
                        if (_snowdrifts[i].Level < 3)
                        {
                            _snowdrifts[i].Grow(wa);
                            grew = true;
                            break;
                        }
                    }
                    if (!grew && _snowdrifts.Count < 4)
                    {
                        float sx = wa.Left + 80f + (float)_rng.NextDouble() * Math.Max(80f, wa.Width - 160f);
                        SnowdriftProp drift = new SnowdriftProp(sx, wa, PhysicsScale);
                        drift.Show();
                        _snowdrifts.Add(drift);
                        EnsurePetOnTopOfProps();
                    }
                }
            }
            for (int i = _snowdrifts.Count - 1; i >= 0; i--)
            {
                SnowdriftProp s = _snowdrifts[i];
                if (s.IsDisposed)
                {
                    _snowdrifts.RemoveAt(i);
                    continue;
                }
                s.Step(dtMs, currentlySnowing);
                if (s.IsExpired)
                {
                    s.Close();
                    s.Dispose();
                    _snowdrifts.RemoveAt(i);
                    continue;
                }
                if (currentlySnowing && !_temporarilyHidden && _puddleSplashCooldownMs <= 0 &&
                    (_state == PetState.Walk || _state == PetState.Run || _state == PetState.Zoomies) &&
                    Math.Abs(petBottomY - wa.Bottom) < 18f &&
                    petCenterX >= s.PosX && petCenterX <= s.PosX + s.PropWidth)
                {
                    _puddleSplashCooldownMs = 3200.0;
                    SpawnSnowflakes(3, true);
                }
            }

            // Autumn falling leaves
            if (IsAutumnMonth(DateTime.Now.Month) && !currentlyRaining && !currentlySnowing && !_temporarilyHidden)
            {
                _autumnLeafSpawnTimerMs -= dtMs;
                if (_autumnLeafSpawnTimerMs <= 0 && _autumnLeaves.Count < 4)
                {
                    _autumnLeafSpawnTimerMs = _rng.Next(9000, 18000);
                    Color[] leafColors = new Color[]
                    {
                        Color.FromArgb(255, 224, 118, 42),
                        Color.FromArgb(255, 204, 72, 42),
                        Color.FromArgb(255, 238, 178, 52)
                    };
                    float lx = wa.Left + 40f + (float)_rng.NextDouble() * Math.Max(80f, wa.Width - 80f);
                    FallingLeafProp leaf = new FallingLeafProp(lx, wa.Top + 10f, PhysicsScale, leafColors[_rng.Next(leafColors.Length)], (float)(_rng.NextDouble() * 10.0));
                    leaf.Show();
                    _autumnLeaves.Add(leaf);
                    EnsurePetOnTopOfProps();
                }
            }
            float wind = 0f;
            WeatherSnapshot snap = _weatherService.LatestSnapshot;
            if (snap != null && snap.IsValid)
            {
                wind = Math.Max(-12f, Math.Min(12f, (float)(snap.WindSpeedKmh * 0.25)));
            }
            for (int i = _autumnLeaves.Count - 1; i >= 0; i--)
            {
                FallingLeafProp leaf = _autumnLeaves[i];
                if (leaf.IsDisposed)
                {
                    _autumnLeaves.RemoveAt(i);
                    continue;
                }
                leaf.Step(dtMs, wind, wa);
                if (leaf.IsExpired)
                {
                    leaf.Close();
                    leaf.Dispose();
                    _autumnLeaves.RemoveAt(i);
                }
            }
        }

        private bool TryFindWindowShelterX(Rectangle wa, out float targetCenterX)
        {
            if (_umbrella != null && !_umbrella.IsDisposed && _umbrella.Visible)
            {
                targetCenterX = _umbrella.CenterX;
                return true;
            }

            var surfaces = WindowSurfaceTracker.GetTopLevelSurfaces();
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float bestDist = float.MaxValue;
            float bestX = 0f;
            bool foundWindow = false;
            float margin = Math.Max(24f, _atlas.ScaledWidth * 0.55f);

            for (int i = 0; i < surfaces.Count; i++)
            {
                Rectangle r = surfaces[i].Bounds;
                if (r.Right <= wa.Left + 20 || r.Left >= wa.Right - 20) continue;
                bool isMax = r.Width >= (int)(wa.Width * 0.92) && r.Height >= (int)(wa.Height * 0.90);
                if (isMax) continue;

                float leftSpot = Clamp(r.Left + margin, wa.Left + margin, wa.Right - margin);
                float rightSpot = Clamp(r.Right - margin, wa.Left + margin, wa.Right - margin);
                float dLeft = Math.Abs(leftSpot - petCenterX);
                float dRight = Math.Abs(rightSpot - petCenterX);
                float spot = dLeft <= dRight ? leftSpot : rightSpot;
                float dist = Math.Min(dLeft, dRight);

                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestX = spot;
                    foundWindow = true;
                }
            }

            if (foundWindow)
            {
                targetCenterX = bestX;
                return true;
            }

            // Fallback: nearest screen corner
            float leftCorner = wa.Left + margin;
            float rightCorner = wa.Right - margin;
            targetCenterX = (Math.Abs(petCenterX - leftCorner) <= Math.Abs(petCenterX - rightCorner)) ? leftCorner : rightCorner;
            return true;
        }

        internal void OnEnterTypingRestState()
        {
            _typingRestArrived = false;
            _stateTimerMs = _rng.Next(14000, 22000);
        }

        internal void UpdateTypingRest(float dt, double dtMs, Rectangle wa, float groundY)
        {
            float pScale = PhysicsScale;
            if (!_typingRestArrived)
            {
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float diffX = _typingRestTargetX - petCenterX;
                if (Math.Abs(diffX) <= 14f * pScale)
                {
                    _typingRestArrived = true;
                    _posY = groundY;
                    SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Heart : ParticleKind.Zzz);
                }
                else
                {
                    _facingRight = diffX > 0;
                    float speed = 82f * pScale;
                    _posX = Clamp(_posX + (_facingRight ? speed : -speed) * dt, wa.Left, wa.Right - _atlas.ScaledWidth);
                    _posY = groundY;
                }
            }
            else
            {
                _posY = groundY;
                _stateTimerMs -= dtMs;
                if (_stateTimerMs <= 0)
                {
                    EnterState(PetState.Idle);
                }
            }
        }

        internal static float ComputeDigBurrowProgress(float linearT)
        {
            float t = Clamp(linearT, 0f, 1f);
            // Smooth ease-in-out so Filip accelerates into the ground and settles cleanly
            return t * t * (3f - 2f * t);
        }

        internal static PointF ComputeDigThroughDropPosition(float currentX, Rectangle wa, int spriteWidth, int spriteHeight, float horizontalJitter)
        {
            float margin = Math.Min(24f, Math.Max(0f, (wa.Width - spriteWidth) * 0.5f));
            float minX = wa.Left + margin;
            float maxX = Math.Max(minX, wa.Right - spriteWidth - margin);
            float dropX = Clamp(currentX + horizontalJitter, minX, maxX);
            // Center Y stays slightly below wa.Top so Screen.FromPoint stays on the same monitor
            float dropY = wa.Top - spriteHeight * 0.48f;
            return new PointF(dropX, dropY);
        }

        internal void OnEnterDiggingState()
        {
            bool startDigThrough = _digThroughPendingManual ||
                (!_reducedMotion && _perchedWindow == IntPtr.Zero && _rng.Next(100) < 12);
            _digThroughPendingManual = false;

            if (startDigThrough)
            {
                _digThroughScreen = true;
                _digThroughPhase = DigThroughPhase.PreDig;
                _digBurrowProgress = 0f;
                _digThroughPhaseTotalMs = 1100.0;
                _stateTimerMs = 1100.0;
                _digDustTimerMs = 120.0;
                SetSquash(1.14f, 0.86f);
                SpawnRunDust();
            }
            else
            {
                _digThroughScreen = false;
                _digThroughPhase = DigThroughPhase.None;
                _digBurrowProgress = 0f;
                _stateTimerMs = 2400.0;
                _digDustTimerMs = 150.0;
                SetSquash(1.12f, 0.88f);
                SpawnRunDust();
            }
        }

        internal void OnExitDiggingState()
        {
            _digThroughScreen = false;
            _digThroughPhase = DigThroughPhase.None;
            _digBurrowProgress = 0f;
            _digThroughPendingManual = false;
        }

        internal void UpdateDigging(double dtMs, Rectangle wa, float groundY)
        {
            _posY = groundY;

            if (_digThroughScreen)
            {
                UpdateDigThrough(dtMs, wa);
                return;
            }

            _digDustTimerMs -= dtMs;
            if (_digDustTimerMs <= 0)
            {
                _digDustTimerMs = 280.0;
                SetSquash(1.12f, 0.88f);
                SpawnRunDust();
                SpawnSparks(3, _facingRight ? 0.72f : 0.28f, 0.82f);
            }

            _stateTimerMs -= dtMs;
            if (_stateTimerMs <= 0)
            {
                if (_rng.Next(100) < 50)
                {
                    float pScale = PhysicsScale;
                    TreasureKind kind = (TreasureKind)_rng.Next(0, 3);
                    float tx = _posX + _atlas.ScaledWidth * (_facingRight ? 0.72f : 0.28f);
                    float ty = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.62f;
                    TreasureProp treasure = SpawnTreasure(kind, tx, ty);
                    treasure.IsCarried = true;
                    _carriedTreasure = treasure;
                    PositionCarriedTreasure();
                    SpawnEmotion(ParticleKind.HappyStar);
                    EnterState(PetState.CarryingTreasure);
                    return;
                }

                if (_crumbs.Count < 4)
                {
                    float pScale = PhysicsScale;
                    float dir = _facingRight ? 1f : -1f;
                    float crumbX = Clamp(_posX + _atlas.ScaledWidth * (_facingRight ? 0.78f : 0.22f), wa.Left + 24f, wa.Right - 24f);
                    float crumbY = _posY + _atlas.ScaledHeight - 16f * pScale;
                    CrumbProp crumb = new CrumbProp(crumbX, crumbY, dir * _rng.Next(45, 95) * pScale, -_rng.Next(110, 165) * pScale, pScale);
                    if (!_pausedForFullscreen) crumb.Show();
                    _crumbs.Add(crumb);
                }
                SpawnEmotion(ParticleKind.IdeaBulb);
                EnterState(PetState.Idle);
            }
        }

        private void UpdateDigThrough(double dtMs, Rectangle wa)
        {
            if (_digThroughPhase == DigThroughPhase.PreDig)
            {
                _digDustTimerMs -= dtMs;
                if (_digDustTimerMs <= 0)
                {
                    _digDustTimerMs = 220.0;
                    SetSquash(1.14f, 0.86f);
                    SpawnRunDust();
                    SpawnSparks(4, _facingRight ? 0.72f : 0.28f, 0.84f);
                }

                _stateTimerMs -= dtMs;
                if (_stateTimerMs <= 0)
                {
                    _digThroughPhase = DigThroughPhase.Sinking;
                    _digThroughPhaseTotalMs = 1450.0;
                    _stateTimerMs = 1450.0;
                    _digBurrowProgress = 0f;
                    _digDustTimerMs = 140.0;
                    SpawnEmotion(ParticleKind.Exclamation);
                    SpawnRunDust();
                    SpawnSparks(5, 0.50f, 0.86f);
                }
            }
            else if (_digThroughPhase == DigThroughPhase.Sinking)
            {
                _stateTimerMs -= dtMs;
                float linearT = Clamp((float)(1.0 - _stateTimerMs / Math.Max(1.0, _digThroughPhaseTotalMs)), 0f, 1f);
                _digBurrowProgress = ComputeDigBurrowProgress(linearT);

                _digDustTimerMs -= dtMs;
                if (_digDustTimerMs <= 0)
                {
                    _digDustTimerMs = 190.0;
                    SetSquash(1.10f, 0.90f);
                    SpawnRunDust();
                    SpawnSparks(4, 0.50f, 0.88f);
                }

                if (_stateTimerMs <= 0)
                {
                    _digThroughPhase = DigThroughPhase.Underground;
                    _digThroughPhaseTotalMs = 340.0;
                    _stateTimerMs = 340.0;
                    _digBurrowProgress = 1f;
                    SpawnRunDust();
                }
            }
            else if (_digThroughPhase == DigThroughPhase.Underground)
            {
                _stateTimerMs -= dtMs;
                if (_stateTimerMs <= 0)
                {
                    float pScale = PhysicsScale;
                    PointF dropPos = ComputeDigThroughDropPosition(
                        _posX, wa, _atlas.ScaledWidth, _atlas.ScaledHeight, _rng.Next(-22, 23) * pScale);
                    _posX = dropPos.X;
                    _posY = dropPos.Y;
                    _perchedWindow = IntPtr.Zero;
                    EnterState(PetState.Falling);
                    _velX = (_facingRight ? 1f : -1f) * 28f * pScale;
                    _velY = 95f * pScale;
                    _frameIndex = 2;
                    SpawnEmotion(ParticleKind.Exclamation);
                    SpawnSparks(5, 0.50f, 0.45f);
                }
            }
        }

        private bool TryGoDrinkWater()
        {
            if (_waterBowl == null || _waterBowl.IsDisposed || _waterBowl.WaterLevel <= 0) return false;
            if (_forcedSleep || _sleepingFromAfk || _pausedForFullscreen || _perchedWindow != IntPtr.Zero) return false;
            if (_state == PetState.Dragging || _state == PetState.Falling || _state == PetState.Drinking) return false;

            ReleaseCarriedToy();
            ReleaseBedOccupancy();
            _drinkCooldownMs = 45000.0;
            SpawnEmotion(ParticleKind.IdeaBulb);
            EnterState(PetState.Drinking);
            return true;
        }

        internal void OnEnterDrinkingState()
        {
            _drinkingArrived = false;
            _drinkSipsRemaining = 3;
            _drinkSipTimerMs = 420.0;
        }

        internal void UpdateDrinking(float dt, double dtMs, Rectangle wa, float groundY)
        {
            if (_waterBowl == null || _waterBowl.IsDisposed || _waterBowl.WaterLevel <= 0)
            {
                EnterState(PetState.Idle);
                return;
            }

            float pScale = PhysicsScale;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = _waterBowl.CenterX - petCenterX;

            if (!_drinkingArrived)
            {
                float drinkOffset = Math.Max(22f * pScale, _atlas.ScaledWidth * 0.34f);
                if (IsWithinHorizontalReach(_waterBowl.CenterX, drinkOffset, wa))
                {
                    _drinkingArrived = true;
                    _posY = groundY;
                    _facingRight = diffX >= 0;
                    _posX = Clamp(_waterBowl.CenterX - (_facingRight ? _atlas.ScaledWidth * 0.76f : _atlas.ScaledWidth * 0.24f), wa.Left, wa.Right - _atlas.ScaledWidth);
                    _drinkSipTimerMs = 420.0;
                }
                else
                {
                    _facingRight = diffX > 0;
                    float speed = 135f * pScale;
                    MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
                }
                return;
            }

            _posY = groundY;
            _drinkSipTimerMs -= dtMs;
            if (_drinkSipTimerMs <= 0)
            {
                _drinkSipTimerMs = 520.0;
                _drinkSipsRemaining--;
                SetSquash(1.08f, 0.92f);
                SpawnWaterSplashes(4);
                _waterBowl.TakeSip();

                if (_drinkSipsRemaining <= 0 || _waterBowl.WaterLevel <= 0)
                {
                    _needs.OnDrankWater();
                    SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Heart : ParticleKind.HappyStar);
                    EnterState(PetState.Idle);
                }
            }
        }

        internal void OnEnterCarryingTreasureState()
        {
            _stateTimerMs = 9000.0;
        }

        internal void UpdateCarryingTreasure(float dt, double dtMs, Rectangle wa, float groundY)
        {
            if (_carriedTreasure == null || _carriedTreasure.IsDisposed || !_carriedTreasure.IsCarried)
            {
                EnterState(PetState.Idle);
                return;
            }

            float pScale = PhysicsScale;
            float targetX;
            if (_bed != null && !_bed.IsDisposed)
            {
                targetX = _bed.CenterX;
            }
            else
            {
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float leftSpot = wa.Left + Math.Max(42f, _atlas.ScaledWidth * 0.6f);
                float rightSpot = wa.Right - Math.Max(42f, _atlas.ScaledWidth * 0.6f);
                targetX = (Math.Abs(petCenterX - leftSpot) <= Math.Abs(petCenterX - rightSpot)) ? leftSpot : rightSpot;
            }

            float diffX = targetX - (_posX + _atlas.ScaledWidth * 0.5f);
            _stateTimerMs -= dtMs;
            if (IsWithinHorizontalReach(targetX, 18f * pScale, wa) || _stateTimerMs <= 0)
            {
                _posY = groundY;
                _carriedTreasure.DropAt((_facingRight ? 26f : -26f) * pScale, -65f * pScale);
                _carriedTreasure = null;
                SpawnEmotion(ParticleKind.HappyStar);
                SpawnHearts(1);
                EnterState(PetState.Idle);
                return;
            }

            _facingRight = diffX > 0;
            float speed = 132f * pScale;
            MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
            PositionCarriedTreasure();
        }

        internal void OnEnterSniffingState()
        {
            _sniffingArrived = _sniffInPlace;
            _stateTimerMs = _sniffInPlace ? 2400.0 : 2800.0;
            _snortTimerMs = 220.0;
        }

        internal void UpdateSniffing(float dt, double dtMs, Rectangle wa, float groundY)
        {
            float pScale = PhysicsScale;
            if (!_sniffingArrived)
            {
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float diffX = _sniffTargetX - petCenterX;
                if (Math.Abs(diffX) <= 16f * pScale)
                {
                    _sniffingArrived = true;
                    _posY = groundY;
                    _facingRight = (_sniffTargetX > wa.Left + wa.Width * 0.5f);
                    SpawnEmotion(ParticleKind.Question);
                    SpawnSnoutPuff(true);
                }
                else
                {
                    _facingRight = diffX > 0;
                    float speed = 165f * pScale;
                    _posX = Clamp(_posX + (_facingRight ? speed : -speed) * dt, wa.Left, wa.Right - _atlas.ScaledWidth);
                    _posY = groundY;
                }
                return;
            }

            _posY = groundY;
            _snortTimerMs -= dtMs;
            if (_snortTimerMs <= 0)
            {
                _snortTimerMs = 520.0;
                SetSquash(1.06f, 0.94f);
                SpawnSnoutPuff(true);
            }

            _stateTimerMs -= dtMs;
            if (_stateTimerMs <= 0)
            {
                SpawnEmotion(ParticleKind.HappyStar);
                EnterState(PetState.Idle);
            }
        }

        private void UpdateAltPassThrough()
        {
            bool want = (Control.ModifierKeys & Keys.Alt) != 0 && !_isDragging && !_mouseDown;
            if (want == _altPassThroughActive) return;
            _altPassThroughActive = want;
            byte alpha = want ? (byte)110 : (byte)255;

            if (IsHandleCreated) NativeMethods.SetClickThrough(Handle, want);
            ApplyPropPassThrough(_bed, want, alpha);
            ApplyPropPassThrough(_foodBowl, want, alpha);
            ApplyPropPassThrough(_waterBowl, want, alpha);
            ApplyPropPassThrough(_umbrella, want, alpha);
            for (int i = 0; i < _toys.Count; i++) ApplyPropPassThrough(_toys[i], want, alpha);
            for (int i = 0; i < _balloons.Count; i++) ApplyPropPassThrough(_balloons[i], want, alpha);
            RenderCurrentFrame(true);
        }

        private static void ApplyPropPassThrough(LayeredPropForm prop, bool clickThrough, byte alpha)
        {
            if (prop == null || prop.IsDisposed) return;
            if (prop.IsHandleCreated) NativeMethods.SetClickThrough(prop.Handle, clickThrough);
            prop.Alpha = alpha;
        }

        internal static float ComputeWindDriftPxPerSec(double windSpeedKmh, float physicsScale)
        {
            if (double.IsNaN(windSpeedKmh) || double.IsInfinity(windSpeedKmh) || windSpeedKmh < 6.0)
            {
                return 0f;
            }
            float scale = physicsScale < 0.5f ? 0.5f : physicsScale;
            float drift = (float)((windSpeedKmh - 6.0) * 1.1) * scale;
            float maxDrift = 42f * scale;
            return drift > maxDrift ? maxDrift : drift;
        }

        private float GetCurrentWindDriftPxPerSec()
        {
            if (!_autoWeather) return 0f;
            WeatherSnapshot snap = _weatherService.LatestSnapshot;
            if (snap == null || !snap.IsValid) return 0f;
            return ComputeWindDriftPxPerSec(snap.WindSpeedKmh, PhysicsScale);
        }

        internal static float ComputeCursorNapTargetX(int cursorX, Rectangle wa, int spriteWidth, float pScale)
        {
            float scale = pScale < 0.5f ? 0.5f : pScale;
            float offset = 58f * scale;
            float halfW = spriteWidth * 0.5f;
            float rightCandidate = cursorX + offset - halfW;
            float leftCandidate = cursorX - offset - halfW;
            float targetX;
            if (rightCandidate + spriteWidth <= wa.Right - 4f)
            {
                targetX = rightCandidate;
            }
            else if (leftCandidate >= wa.Left + 4f)
            {
                targetX = leftCandidate;
            }
            else
            {
                targetX = cursorX - halfW;
            }
            return Clamp(targetX, wa.Left, wa.Right - spriteWidth);
        }

        private void UpdateCursorNap(float dt, double dtMs, Rectangle wa)
        {
            if (_pausedForFullscreen || _temporarilyHidden || _isDragging || _mouseDown)
            {
                _stationaryCursorMs = 0;
                return;
            }

            Point cur = Cursor.Position;
            if (_stationaryCursorPos != Point.Empty && Math.Abs(cur.X - _stationaryCursorPos.X) <= 6 && Math.Abs(cur.Y - _stationaryCursorPos.Y) <= 6)
            {
                _stationaryCursorMs += dtMs;
            }
            else
            {
                _stationaryCursorPos = cur;
                _stationaryCursorMs = 0;
            }

            float pScale = PhysicsScale;
            if (_sleepingNearCursor)
            {
                if (_state != PetState.Sleep)
                {
                    _sleepingNearCursor = false;
                    return;
                }
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float wakeDist = 180f * pScale;
                if (Math.Abs(cur.X - petCenterX) > wakeDist)
                {
                    _sleepingNearCursor = false;
                    EnterState(PetState.Yawn);
                    SpawnHearts(1);
                }
                return;
            }

            if (_cursorNapPending)
            {
                if (_forcedSleep || _sleepingFromAfk || _perchedWindow != IntPtr.Zero || _chaseCursor || _laserActive || _state != PetState.Walk)
                {
                    _cursorNapPending = false;
                    return;
                }
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float targetCenterX = _cursorNapTargetX + _atlas.ScaledWidth * 0.5f;
                float deltaX;
                if (_lifecycle.StepCursorNap(dt, petCenterX, targetCenterX, pScale, out deltaX))
                {
                    _cursorNapPending = false;
                    _sleepingNearCursor = true;
                    _isSleepingInBed = false;
                    EnterState(PetState.Sleep);
                }
                else
                {
                    _facingRight = deltaX >= 0f;
                    MoveHorizontallyAcrossMonitors(deltaX, wa);
                }
                return;
            }

            if (_stationaryCursorMs >= 65000.0 && _autonomousLife && !_reducedMotion && !_forcedSleep &&
                !_sleepingFromAfk && !_sleepingFromNight && !_chaseCursor && !_laserActive &&
                _perchedWindow == IntPtr.Zero && (_state == PetState.Idle || _state == PetState.Sit) &&
                wa.Contains(cur) && cur.Y >= wa.Top + wa.Height / 2)
            {
                _cursorNapTargetX = ComputeCursorNapTargetX(cur.X, wa, _atlas.ScaledWidth, pScale);
                _cursorNapPending = true;
                _stationaryCursorMs = 0;
                ReleaseBedOccupancy();
                EnterState(PetState.Walk);
            }
        }

        private void UpdateDesktopEventReactions(double dtMs, Rectangle wa)
        {
            if (_typingReactionCooldownMs > 0) _typingReactionCooldownMs -= dtMs;
            if (_minimizeJumpCooldownMs > 0) _minimizeJumpCooldownMs -= dtMs;
            if (_recycleDigCooldownMs > 0) _recycleDigCooldownMs -= dtMs;

            if (_pausedForFullscreen)
            {
                return;
            }

            BreakReminderKind breakReminder = _breakReminders
                ? _desktopMonitor.UpdateBreakReminder(dtMs, NativeMethods.GetIdleTimeMs(), DateTime.Now.Hour)
                : BreakReminderKind.None;

            bool fastTyping = false;
            bool windowMinimized = false;
            bool recycleEmptied = false;
            bool newDesktopFile = false;
            if (_desktopReactions)
            {
                fastTyping = _desktopMonitor.PollFastTyping(dtMs);
                windowMinimized = _desktopMonitor.PollWindowMinimized(dtMs);
                recycleEmptied = _desktopMonitor.PollRecycleBinEmptied(dtMs);
                newDesktopFile = _desktopMonitor.PollNewDesktopFile(dtMs);
            }
            else
            {
                _pendingUsbSniff = false;
                _pendingFileDropSniff = false;
            }

            if (breakReminder == BreakReminderKind.LateNightSleepy &&
                !_forcedSleep && !_sleepingFromAfk && !_chaseCursor && !_laserActive &&
                _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Peeking)
            {
                if ((_state == PetState.Sleep && _isSleepingInBed) || _state == PetState.GoingToBed)
                {
                    SpawnSleepBubble(false);
                    SpawnZzz();
                    return;
                }

                if (_bed != null && !_bed.IsDisposed)
                {
                    _sleepingFromNight = false;
                    if (_perchedWindow != IntPtr.Zero)
                    {
                        _pendingGoToBedAfterFall = true;
                        DetachFromWindow(true);
                        if (_state != PetState.Falling)
                        {
                            _pendingGoToBedAfterFall = false;
                            EnterState(PetState.GoingToBed);
                        }
                    }
                    else
                    {
                        EnterState(PetState.GoingToBed);
                    }
                    SpawnSleepBubble(false);
                    SpawnZzz();
                    return;
                }

                _sleepingFromNight = false;
                ReleaseBedOccupancy();
                if (_perchedWindow != IntPtr.Zero)
                {
                    DetachFromWindow(false);
                    _posY = GetGroundY(wa);
                }
                float margin = Math.Max(24f, _atlas.ScaledWidth * 0.55f);
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                Rectangle fgRect;
                if (WindowSurfaceTracker.TryGetWindowBounds(NativeMethods.GetForegroundWindow(), out fgRect))
                {
                    float leftSpot = Clamp(fgRect.Left + margin, wa.Left + margin, wa.Right - margin);
                    float rightSpot = Clamp(fgRect.Right - margin, wa.Left + margin, wa.Right - margin);
                    _typingRestTargetX = (Math.Abs(leftSpot - petCenterX) <= Math.Abs(rightSpot - petCenterX)) ? leftSpot : rightSpot;
                }
                else
                {
                    _typingRestTargetX = Clamp(petCenterX, wa.Left + margin, wa.Right - margin);
                }
                SpawnSleepBubble(false);
                SpawnZzz();
                EnterState(PetState.TypingRest);
                return;
            }

            if (_forcedSleep || _sleepingFromAfk || _sleepingFromNight || _chaseCursor || _laserActive)
            {
                _pendingUsbSniff = false;
                _pendingFileDropSniff = false;
                return;
            }

            bool isCalmGroundState = (_perchedWindow == IntPtr.Zero &&
                (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Sit || _state == PetState.Play || _state == PetState.RainShelter));

            if (breakReminder == BreakReminderKind.PomodoroBall && isCalmGroundState)
            {
                if (_toys.Count == 0)
                {
                    SpawnToy(ToyKind.Ball, true);
                }
                else
                {
                    EnterState(PetState.CuriousCursor);
                }
                SpawnEmotion(ParticleKind.IdeaBulb);
                SpawnHearts(1);
                return;
            }

            if (_autonomousLife && isCalmGroundState && _recycleDigCooldownMs <= 0)
            {
                _autoDigTimerMs -= dtMs;
                if (_autoDigTimerMs <= 0)
                {
                    _autoDigTimerMs = _rng.Next(720000, 1080000);
                    _recycleDigCooldownMs = 10000.0;
                    EnterState(PetState.Digging);
                    return;
                }
            }

            if (!_desktopReactions)
            {
                return;
            }

            if (_pendingFileDropSniff && _sniffCooldownMs <= 0 && _perchedWindow == IntPtr.Zero &&
                _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Eating && _state != PetState.Drinking)
            {
                _pendingFileDropSniff = false;
                _sniffCooldownMs = 6000.0;
                _sniffInPlace = true;
                SpawnEmotion(ParticleKind.Question);
                SpawnSparks(5, _facingRight ? 0.72f : 0.28f, 0.55f);
                EnterState(PetState.Sniffing);
                return;
            }
            _pendingFileDropSniff = false;

            if ((_pendingUsbSniff || newDesktopFile) && _sniffCooldownMs <= 0 && isCalmGroundState)
            {
                _pendingUsbSniff = false;
                _sniffCooldownMs = 15000.0;
                _sniffInPlace = false;
                float margin = Math.Max(28f, _atlas.ScaledWidth * 0.55f);
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float leftEdge = wa.Left + margin;
                float rightEdge = wa.Right - margin;
                _sniffTargetX = (Math.Abs(petCenterX - leftEdge) <= Math.Abs(petCenterX - rightEdge)) ? leftEdge : rightEdge;
                SpawnEmotion(ParticleKind.Exclamation);
                EnterState(PetState.Sniffing);
                return;
            }
            _pendingUsbSniff = false;

            if (recycleEmptied && _recycleDigCooldownMs <= 0 && _perchedWindow == IntPtr.Zero &&
                (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Sit || _state == PetState.Play || _state == PetState.RainShelter))
            {
                _recycleDigCooldownMs = 10000.0;
                EnterState(PetState.Digging);
                return;
            }

            if (windowMinimized && _minimizeJumpCooldownMs <= 0 &&
                (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Run || _state == PetState.Sit ||
                 _state == PetState.Play || _state == PetState.RainShelter || _state == PetState.TypingRest))
            {
                _minimizeJumpCooldownMs = 4000.0;
                float pScale = PhysicsScale;
                SetSquash(0.84f, 1.22f);
                SpawnEmotion(ParticleKind.Exclamation);
                SpawnSparks(4, 0.50f, 0.35f);
                EnterState(PetState.Jump);
                _jumpWindupMs = 0;
                _velX = (_facingRight ? 1f : -1f) * 40f * pScale;
                _velY = -260f * pScale;
                return;
            }

            if (fastTyping && _typingReactionCooldownMs <= 0 && _perchedWindow == IntPtr.Zero &&
                (_state == PetState.Idle || _state == PetState.Walk || _state == PetState.Sit || _state == PetState.Play))
            {
                _typingReactionCooldownMs = 60000.0;
                if (_needs.Energy < 50f && _bed != null && !_bed.IsDisposed)
                {
                    EnterState(PetState.GoingToBed);
                }
                else
                {
                    float margin = Math.Max(24f, _atlas.ScaledWidth * 0.55f);
                    float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                    Rectangle fgRect;
                    if (WindowSurfaceTracker.TryGetWindowBounds(NativeMethods.GetForegroundWindow(), out fgRect))
                    {
                        float leftSpot = Clamp(fgRect.Left + margin, wa.Left + margin, wa.Right - margin);
                        float rightSpot = Clamp(fgRect.Right - margin, wa.Left + margin, wa.Right - margin);
                        _typingRestTargetX = (Math.Abs(leftSpot - petCenterX) <= Math.Abs(rightSpot - petCenterX)) ? leftSpot : rightSpot;
                    }
                    else
                    {
                        _typingRestTargetX = Clamp(petCenterX, wa.Left + margin, wa.Right - margin);
                    }
                    EnterState(PetState.TypingRest);
                }
            }
        }
    }
}
