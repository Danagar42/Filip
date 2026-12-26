using System;
using System.Drawing;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed partial class PetForm
    {
        private void StartStartupGreeting(Rectangle primaryWa)
        {
            float pScale = PhysicsScale;
            _greetingWa = primaryWa;

            Point cur = Cursor.Position;
            float minX = primaryWa.Left + 28f;
            float maxX = Math.Max(minX, primaryWa.Right - _atlas.ScaledWidth - 28f);
            float defaultTargetX = primaryWa.Left + (primaryWa.Width - _atlas.ScaledWidth) * 0.55f;

            if (primaryWa.Contains(cur))
            {
                _greetingTargetX = Clamp(cur.X - _atlas.ScaledWidth * 0.5f, minX, maxX);
            }
            else
            {
                _greetingTargetX = Clamp(defaultTargetX, minX, maxX);
            }

            float targetCenterX = _greetingTargetX + _atlas.ScaledWidth * 0.5f;
            float distFromLeft = targetCenterX - primaryWa.Left;
            float distFromRight = primaryWa.Right - targetCenterX;
            float minRunDist = 180f * pScale;

            bool enterFromLeft;
            if (distFromLeft >= minRunDist && distFromRight >= minRunDist)
            {
                enterFromLeft = distFromLeft <= distFromRight;
            }
            else if (distFromRight >= minRunDist)
            {
                enterFromLeft = false;
            }
            else
            {
                enterFromLeft = true;
            }

            _posX = enterFromLeft ? (primaryWa.Left - _atlas.ScaledWidth + 4f) : (primaryWa.Right - 4f);
            _posY = GetGroundY(primaryWa);
            _facingRight = enterFromLeft;
            EnterState(PetState.Greeting);
        }

        private void StartPeeking(Rectangle targetWa)
        {
            ReleaseCarriedToy();
            ReleaseBedOccupancy();
            _perchedWindow = IntPtr.Zero;
            _perchedRect = Rectangle.Empty;

            _peekMonitorWa = targetWa;
            _peekFromLeft = (_rng.Next(2) == 0);
            _facingRight = _peekFromLeft;
            _peekPhase = PeekPhase.SlidingIn;
            _peekProgress = 0f;
            _peekHoldTimerMs = _rng.Next(2600, 3800);
            _peekCooldownMs = IsNightHours() ? _rng.Next(300000, 480000) : _rng.Next(210000, 360000);

            _posX = _peekFromLeft ? targetWa.Left : (targetWa.Right - _atlas.ScaledWidth);
            _posY = targetWa.Top + (float)(targetWa.Height * (0.24 + _rng.NextDouble() * 0.36)) - _atlas.ScaledHeight * 0.5f;
            _posY = Clamp(_posY, targetWa.Top + 12f, targetWa.Bottom - _atlas.ScaledHeight - 12f);

            CheckMonitorDpiChange();
            _posX = _peekFromLeft ? _peekMonitorWa.Left : (_peekMonitorWa.Right - _atlas.ScaledWidth);

            EnterState(PetState.Peeking);
            NativeMethods.BringToTopWithoutActivate(Handle);
            RenderCurrentFrame(true);
        }

        private void ExitPeekToTaskbar()
        {
            Rectangle wa = _peekMonitorWa.IsEmpty ? GetWorkArea() : _peekMonitorWa;
            _posX = _peekFromLeft ? wa.Left : (wa.Right - _atlas.ScaledWidth);
            _posY = GetGroundY(wa);
            _facingRight = _peekFromLeft;
            _particles.Clear();
            EnterState(PetState.Walk);
            RenderCurrentFrame(true);
        }

        internal void UpdateWaitingForFood(float dt, double dtMs, Rectangle wa, float groundY)
        {
            if (_foodBowl == null || _foodBowl.IsDisposed)
            {
                EnterState(PetState.Idle);
                return;
            }

            if (_foodBowl.FoodLevel > 0)
            {
                EnterState(PetState.Eating);
                return;
            }

            float pScale = PhysicsScale;
            float bowlCenterX = _foodBowl.CenterX;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = bowlCenterX - petCenterX;
            float standOffset = _atlas.ScaledWidth * 0.42f;

            if (!IsWithinHorizontalReach(bowlCenterX, standOffset, wa))
            {
                _facingRight = diffX > 0;
                float walkSpeed = 95f * pScale;
                MoveHorizontallyAcrossMonitors((_facingRight ? walkSpeed : -walkSpeed) * dt, wa);
            }
            else
            {
                _posY = groundY;
                _facingRight = diffX >= 0;

                _waitFoodEmotionTimerMs -= dtMs;
                if (_waitFoodEmotionTimerMs <= 0)
                {
                    _waitFoodEmotionTimerMs = 9500.0;
                    SpawnEmotion(_needs.Hunger >= 70f ? ParticleKind.MeatIcon : ParticleKind.BoneIcon);
                }

                _waitForFoodTimerMs -= dtMs;
                if (_waitForFoodTimerMs <= 0)
                {
                    // Nobody refilled it manually within ~40s -> refill automatically so Filip eats & cleans up
                    _foodBowl.Refill();
                }
            }
        }

        internal void UpdateCuriousCursor(float dt, double dtMs, Rectangle wa, float groundY)
        {
            float pScale = PhysicsScale;
            Point cursor = Cursor.Position;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = cursor.X - petCenterX;

            if (!_curiousArrived)
            {
                float stopDist = 56f * pScale;
                bool blockedLeft = diffX < 0 && !HasAdjacentScreen(wa, true) && _posX <= wa.Left + 2f;
                bool blockedRight = diffX > 0 && !HasAdjacentScreen(wa, false) && _posX >= wa.Right - _atlas.ScaledWidth - 2f;

                if (Math.Abs(diffX) > stopDist && !blockedLeft && !blockedRight)
                {
                    _facingRight = diffX > 0;
                    float speed = 135f * pScale;
                    MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
                }
                else
                {
                    _posY = groundY;
                    _facingRight = diffX >= 0;
                    _curiousArrived = true;
                    _curiousHoldTimerMs = _rng.Next(2800, 4200);
                    _needs.OnSocialInteraction(14f);
                    SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Heart : ParticleKind.HappyStar);
                }

                _stateTimerMs -= dtMs;
                if (_stateTimerMs <= 0)
                {
                    EnterState(PetState.Idle);
                }
            }
            else
            {
                _posY = groundY;
                _facingRight = diffX >= 0;
                _curiousHoldTimerMs -= dtMs;
                if (_curiousHoldTimerMs <= 0)
                {
                    int roll = _rng.Next(100);
                    ToyProp nearbyToy = FindIdleToy();
                    if (nearbyToy != null && roll < 38)
                    {
                        StartFetch(nearbyToy);
                    }
                    else if (roll < 70)
                    {
                        SpawnEmotion(ParticleKind.MusicNote);
                        SpawnHearts(1);
                        EnterState(PetState.Play);
                    }
                    else
                    {
                        EnterState(_rng.Next(2) == 0 ? PetState.Walk : PetState.Idle);
                    }
                }
            }
        }

        internal void UpdateGreeting(float dt, double dtMs)
        {
            Rectangle wa = _greetingWa.IsEmpty ? Screen.PrimaryScreen.WorkingArea : _greetingWa;
            float groundY = GetGroundY(wa);
            float pScale = PhysicsScale;
            Point cursor = Cursor.Position;

            if (!_greetingArrived)
            {
                if (wa.Contains(cursor))
                {
                    float minX = wa.Left + 28f;
                    float maxX = Math.Max(minX, wa.Right - _atlas.ScaledWidth - 28f);
                    _greetingTargetX = Clamp(cursor.X - _atlas.ScaledWidth * 0.5f, minX, maxX);
                }

                float diffX = _greetingTargetX - _posX;
                float stopDist = 52f * pScale;
                bool insideScreen = _posX >= wa.Left + 8f && _posX <= wa.Right - _atlas.ScaledWidth - 8f;

                _stateTimerMs -= dtMs;
                if ((!insideScreen || Math.Abs(diffX) > stopDist) && _stateTimerMs > 0)
                {
                    _facingRight = diffX >= 0f;
                    float runSpeed = 205f * pScale;
                    _posX += (_facingRight ? runSpeed : -runSpeed) * dt;
                    _posY = groundY;
                }
                else
                {
                    _posX = Clamp(_posX, wa.Left + 8f, wa.Right - _atlas.ScaledWidth - 8f);
                    _posY = groundY;
                    _facingRight = cursor.X >= (_posX + _atlas.ScaledWidth * 0.5f);
                    _greetingArrived = true;
                    float bond = _settings.GetBondLevel();
                    _greetingHoldTimerMs = _isLongReunion ? 3600.0 : 2600.0;
                    _needs.OnSocialInteraction(_isLongReunion ? 32f : 16f);
                    SetSquash(1.15f, 0.85f);
                    SpawnHearts((_isLongReunion ? 4 : 2) + (bond >= 0.4f ? 1 : 0));
                    SpawnEmotion(ParticleKind.HappyStar);
                    if (_isLongReunion)
                    {
                        _isLongReunion = false;
                        SpawnSparks(5, 0.5f, 0.35f);
                        if (_autonomousLife && _toys.Count == 0)
                        {
                            SpawnToy(_rng.Next(2) == 0 ? ToyKind.Ball : ToyKind.Bone, true);
                        }
                    }
                    else if (bond >= 0.75f)
                    {
                        SpawnSparks(4, 0.5f, 0.35f);
                    }
                }
            }
            else
            {
                _posY = groundY;
                _facingRight = cursor.X >= (_posX + _atlas.ScaledWidth * 0.5f);
                _greetingHoldTimerMs -= dtMs;
                if (_greetingHoldTimerMs <= 0)
                {
                    if (PetNeeds.GetDayPeriod(DateTime.Now.Hour) == DayPeriod.Morning)
                    {
                        EnterState(PetState.Stretch);
                    }
                    else
                    {
                        EnterState(PetState.Idle);
                    }
                }
            }
        }

        private ToyProp FindPendingFetchToy()
        {
            for (int i = 0; i < _toys.Count; i++)
            {
                ToyProp t = _toys[i];
                if (t != null && !t.IsDisposed && t.PendingFetch && !t.IsDragging && !t.IsCarried)
                {
                    return t;
                }
            }
            return null;
        }

        private ToyProp FindIdleToy()
        {
            int validCount = 0;
            ToyProp chosen = null;
            for (int i = 0; i < _toys.Count; i++)
            {
                ToyProp t = _toys[i];
                if (t != null && !t.IsDisposed && !t.IsDragging && !t.IsCarried && !t.PendingFetch)
                {
                    validCount++;
                    if (_rng.Next(validCount) == 0)
                    {
                        chosen = t;
                    }
                }
            }
            return chosen;
        }

        private bool TryTriggerAutonomousPeek(double dtMs)
        {
            if (!_peekEnabled || _forcedSleep || _sleepingFromAfk || _sleepingFromNight || _chaseCursor || _perchedWindow != IntPtr.Zero)
            {
                return false;
            }
            if (_state != PetState.Idle && _state != PetState.Walk && _state != PetState.Sit)
            {
                return false;
            }
            if (_balloons.Count > 0 || _crumbs.Count > 0)
            {
                return false;
            }

            _peekCooldownMs -= dtMs;
            if (_peekCooldownMs > 0 || _autonomousGlobalCooldownMs > 0)
            {
                return false;
            }

            Rectangle maxWa;
            if (WindowSurfaceTracker.IsForegroundWindowMaximized(out maxWa))
            {
                _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                StartPeeking(maxWa);
                return true;
            }

            // Occasionally surprise-peek from the monitor edge even when no window is maximized
            if (_rng.Next(100) < 35)
            {
                _autonomousGlobalCooldownMs = _rng.Next(65000, 105000);
                StartPeeking(GetWorkArea());
                return true;
            }

            _peekCooldownMs = 45000.0;
            return false;
        }

        internal void UpdatePeeking(float dt, double dtMs)
        {
            if (_peekPhase == PeekPhase.SlidingIn)
            {
                _peekProgress += dt / 0.42f;
                if (_peekProgress >= 1f)
                {
                    _peekProgress = 1f;
                    _peekPhase = PeekPhase.Holding;
                    SpawnPeekEmotion(_rng.Next(2) == 0 ? ParticleKind.Question : ParticleKind.Heart);
                }
            }
            else if (_peekPhase == PeekPhase.Holding)
            {
                _peekHoldTimerMs -= dtMs;
                if (_peekHoldTimerMs <= 0)
                {
                    _peekPhase = PeekPhase.SlidingOut;
                }
            }
            else
            {
                _peekProgress -= dt / 0.36f;
                if (_peekProgress <= 0f)
                {
                    _peekProgress = 0f;
                    ExitPeekToTaskbar();
                }
            }
        }

        internal void UpdateFetching(float dt, Rectangle wa, float groundY)
        {
            if (_fetchTarget == null || _fetchTarget.IsDisposed || !_toys.Contains(_fetchTarget))
            {
                _fetchTarget = null;
                SpawnEmotion(ParticleKind.Question);
                EnterState(PetState.Idle);
                return;
            }

            if (_fetchTarget.IsDragging)
            {
                _fetchTarget.IsCarried = false;
                _fetchTarget = null;
                EnterState(PetState.Sit);
                return;
            }

            float pScale = PhysicsScale;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;

            if (_fetchPhase == FetchPhase.ChasingToy)
            {
                float diffX = _fetchTarget.CenterX - petCenterX;
                if (!IsWithinHorizontalReach(_fetchTarget.CenterX, Math.Max(28f * pScale, _atlas.ScaledWidth * 0.36f), wa))
                {
                    _facingRight = diffX > 0;
                    float speed = 195f * pScale;
                    MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
                }
                else
                {
                    _posY = groundY;
                    _facingRight = diffX >= 0;
                    float toyBottom = _fetchTarget.PosY + _fetchTarget.PropHeight;
                    float petBottom = _posY + _atlas.ScaledHeight;
                    if (toyBottom >= petBottom - 54f * pScale)
                    {
                        if (_toySelfPlayBounces > 0)
                        {
                            _toySelfPlayBounces--;
                            float kickDir = _facingRight ? 1f : -1f;
                            // Bounce away from screen edges so the toy flies across the taskbar
                            if (_fetchTarget.PosX < wa.Left + 140f * pScale) kickDir = 1f;
                            else if (_fetchTarget.PosX > wa.Right - 180f * pScale) kickDir = -1f;

                            _facingRight = kickDir > 0f;
                            _fetchTarget.PendingFetch = false;
                            _fetchTarget.Kick(kickDir * _rng.Next(135, 225) * pScale, -_rng.Next(200, 275) * pScale);
                            _toyKickCooldownMs = 900.0;
                            SetSquash(1.16f, 0.84f);
                            _needs.OnSocialInteraction(8f);
                            SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.HappyStar : ParticleKind.MusicNote);
                            SpawnSparks(5, _facingRight ? 0.78f : 0.22f, 0.65f);

                            if (_toySelfPlayBounces == 0 && _rng.Next(100) < 45)
                            {
                                _fetchTarget = null;
                                EnterState(PetState.Play);
                            }
                            return;
                        }

                        _fetchTarget.IsCarried = true;
                        _fetchTarget.PendingFetch = false;
                        _fetchTarget.VelX = 0f;
                        _fetchTarget.VelY = 0f;
                        _fetchPhase = FetchPhase.ReturningToCursor;
                        SpawnEmotion(ParticleKind.MusicNote);
                        SpawnSparks(4, _facingRight ? 0.78f : 0.22f, 0.56f);
                        PositionCarriedToy();
                        NativeMethods.BringToTopWithoutActivate(_fetchTarget.Handle);
                    }
                }
            }
            else
            {
                Point cursor = Cursor.Position;
                float diffX = cursor.X - petCenterX;
                float dropDistance = 58f * pScale;
                bool blockedLeft = diffX < 0 && !HasAdjacentScreen(wa, true) && _posX <= wa.Left + 2f;
                bool blockedRight = diffX > 0 && !HasAdjacentScreen(wa, false) && _posX >= wa.Right - _atlas.ScaledWidth - 2f;

                if (Math.Abs(diffX) > dropDistance && !blockedLeft && !blockedRight)
                {
                    _facingRight = diffX > 0;
                    float speed = 155f * pScale;
                    MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
                    PositionCarriedToy();
                }
                else
                {
                    _posY = groundY;
                    _facingRight = diffX >= 0;
                    ToyProp delivered = _fetchTarget;
                    _fetchTarget = null;
                    delivered.IsCarried = false;
                    delivered.PendingFetch = false;
                    delivered.Kick((_facingRight ? 1f : -1f) * 65f * pScale, -110f * pScale);
                    _toyKickCooldownMs = 1800.0;
                    _settings.ToysPlayed++;
                    _needs.OnSocialInteraction(20f);
                    SpawnHearts(1);
                    SpawnEmotion(ParticleKind.HappyStar);
                    EnterState(PetState.Sit);
                }
            }
        }

        private void PositionCarriedToy()
        {
            if (_fetchTarget == null || _fetchTarget.IsDisposed) return;
            float pScale = PhysicsScale;
            float mouthX = _facingRight
                ? (_posX + _atlas.ScaledWidth * 0.84f - _fetchTarget.PropWidth * 0.5f)
                : (_posX + _atlas.ScaledWidth * 0.16f - _fetchTarget.PropWidth * 0.5f);
            float bob = (_frameIndex == 1 || _frameIndex == 3) ? (-2f * pScale) : (1f * pScale);
            float mouthY = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.48f - _fetchTarget.PropHeight * 0.5f + bob;
            _fetchTarget.PosX = mouthX;
            _fetchTarget.PosY = mouthY;
            _fetchTarget.Render(false);
        }

        private void UpdateChaseCursor(float dt, Rectangle wa)
        {
            float pScale = PhysicsScale;
            Point cursor = Cursor.Position;

            if (_lastChaseCursorPos != Point.Empty && _chaseQuestionCooldownMs <= 0)
            {
                int jumpDist = Math.Abs(cursor.X - _lastChaseCursorPos.X) + Math.Abs(cursor.Y - _lastChaseCursorPos.Y);
                if (jumpDist > (int)(520 * pScale))
                {
                    SpawnEmotion(ParticleKind.Question);
                    _chaseQuestionCooldownMs = 4500.0;
                }
            }
            _lastChaseCursorPos = cursor;

            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = cursor.X - petCenterX;
            float absDiff = Math.Abs(diffX);

            float targetVelX = 0f;
            float maxRunSpeed = 200f * pScale;
            float walkSpeed = 88f * pScale;

            if (absDiff > 55f * pScale)
            {
                targetVelX = Math.Sign(diffX) * maxRunSpeed;
            }
            else if (absDiff > 16f * pScale)
            {
                float t = (absDiff - 16f * pScale) / (39f * pScale);
                targetVelX = Math.Sign(diffX) * (walkSpeed * (0.45f + 0.55f * t));
            }
            else
            {
                targetVelX = 0f;
            }

            float accel = (Math.Abs(targetVelX) > Math.Abs(_velX)) ? (420f * pScale) : (560f * pScale);
            _velX = MoveTowards(_velX, targetVelX, accel * dt);

            float speedAbs = Math.Abs(_velX);
            if (speedAbs > 10f * pScale)
            {
                _facingRight = _velX > 0f;
            }

            if (speedAbs > 125f * pScale || (_state == PetState.Run && speedAbs > 100f * pScale))
            {
                if (_state != PetState.Run)
                {
                    EnterState(PetState.Run);
                }
            }
            else if (speedAbs > 12f * pScale)
            {
                if (_state != PetState.Walk)
                {
                    float savedVelX = _velX;
                    EnterState(PetState.Walk);
                    _velX = savedVelX;
                }
            }
            else
            {
                if (_state != PetState.Play && _state != PetState.Sit)
                {
                    float savedVelX = _velX;
                    EnterState((_rng.Next(2) == 0) ? PetState.Play : PetState.Sit);
                    _velX = savedVelX;
                }
            }

            MoveHorizontallyAcrossMonitors(_velX * dt, wa);
        }

        internal static int ComputeEatingCrumbCount(float hungerBeforeBite, Random rng, out float spreadMult, out int maxCrumbs)
        {
            if (rng == null) rng = new Random();
            if (hungerBeforeBite >= 80f)
            {
                maxCrumbs = 20;
                spreadMult = 1.70f;
                return rng.Next(4, 7);
            }
            if (hungerBeforeBite >= 55f)
            {
                maxCrumbs = 15;
                spreadMult = 1.35f;
                return rng.Next(2, 5);
            }
            maxCrumbs = 10;
            spreadMult = 1.0f;
            return rng.Next(1, 3);
        }

        internal void UpdateEating(float dt, double dtMs, Rectangle wa, float groundY)
        {
            if (_foodBowl == null || _foodBowl.IsDisposed || _foodBowl.FoodLevel <= 0)
            {
                if (HasGroundedCrumb())
                {
                    EnterState(PetState.CleaningCrumbs);
                }
                else
                {
                    FinishMealAndNap();
                }
                return;
            }

            float pScale = PhysicsScale;
            float bowlCenterX = _foodBowl.CenterX;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = bowlCenterX - petCenterX;
            float eatOffset = _atlas.ScaledWidth * 0.34f;

            if (!IsWithinHorizontalReach(bowlCenterX, eatOffset, wa))
            {
                _facingRight = diffX > 0;
                float runSpeed = 165f * pScale;
                MoveHorizontallyAcrossMonitors((_facingRight ? runSpeed : -runSpeed) * dt, wa);
                _eatBiteTimerMs = 450.0;
            }
            else
            {
                _posY = groundY;
                _facingRight = diffX >= 0;
                if (!_isEatingAtBowl)
                {
                    _isEatingAtBowl = true;
                    _posX = Clamp(bowlCenterX - (_facingRight ? _atlas.ScaledWidth * 0.72f : _atlas.ScaledWidth * 0.28f), wa.Left, wa.Right - _atlas.ScaledWidth);
                    if (_foodBowl.Visible)
                    {
                        _foodBowl.Hide();
                    }
                }
                _eatBiteTimerMs -= dtMs;
                if (_eatBiteTimerMs <= 0)
                {
                    _eatBiteTimerMs = 680.0;
                    if (_foodBowl.TakeBite())
                    {
                        float hungerBeforeBite = _needs.Hunger;
                        _needs.OnFedBite();
                        float spreadMult;
                        int maxCrumbs;
                        int crumbCount = ComputeEatingCrumbCount(hungerBeforeBite, _rng, out spreadMult, out maxCrumbs);
                        for (int i = 0; i < crumbCount; i++)
                        {
                            if (_crumbs.Count >= maxCrumbs) break;
                            float dir = (bowlCenterX < wa.Left + 120f * pScale) ? 1f : ((bowlCenterX > wa.Right - 120f * pScale) ? -1f : ((_rng.Next(2) == 0) ? -1f : 1f));
                            float vx = dir * _rng.Next(75, 195) * pScale * spreadMult;
                            float vy = Math.Max(-420f * pScale, -_rng.Next(180, 290) * pScale * spreadMult);
                            CrumbProp crumb = new CrumbProp(bowlCenterX, _foodBowl.PosY + 4f, vx, vy, pScale);
                            if (!_pausedForFullscreen) crumb.Show();
                            _crumbs.Add(crumb);
                        }
                    }

                    if (_foodBowl.FoodLevel <= 0)
                    {
                        SpawnHearts(1);
                        if (_crumbs.Count > 0)
                        {
                            EnterState(PetState.CleaningCrumbs);
                        }
                        else
                        {
                            FinishMealAndNap();
                        }
                    }
                }
            }
        }

        private void FinishMealAndNap()
        {
            _needs.OnMealFinished();
            _justAteTimerMs = 22000.0;
            SpawnHearts(2);
            SpawnEmotion(ParticleKind.HappyStar);
            // Cozy post-meal nap only when actually tired (or rare light nap when moderately rested)
            int napChance = _needs.Energy < 65f ? 55 : (_needs.Energy <= 82f ? 15 : 0);
            if (_bed != null && !_bed.IsDisposed && napChance > 0 && _rng.Next(100) < napChance)
            {
                EnterState(PetState.GoingToBed);
            }
            else
            {
                EnterState(PetState.Sit);
            }
        }

        private bool HasGroundedCrumb()
        {
            for (int i = 0; i < _crumbs.Count; i++)
            {
                if (_crumbs[i].OnGround) return true;
            }
            return false;
        }

        internal void UpdateCleaningCrumbs(float dt, double dtMs, Rectangle wa, float groundY)
        {
            if (_crumbs.Count == 0)
            {
                FinishMealAndNap();
                return;
            }

            CrumbProp target = null;
            float bestDist = float.MaxValue;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;

            for (int i = 0; i < _crumbs.Count; i++)
            {
                if (!_crumbs[i].OnGround) continue;
                float d = Math.Abs(_crumbs[i].CenterX - petCenterX);
                if (d < bestDist)
                {
                    bestDist = d;
                    target = _crumbs[i];
                }
            }

            if (target == null)
            {
                _posY = groundY;
                return;
            }

            float pScale = PhysicsScale;
            float diffX = target.CenterX - petCenterX;
            if (!IsWithinHorizontalReach(target.CenterX, Math.Max(26f * pScale, _atlas.ScaledWidth * 0.36f), wa))
            {
                _facingRight = diffX > 0;
                float walkSpeed = 95f * pScale;
                MoveHorizontallyAcrossMonitors((_facingRight ? walkSpeed : -walkSpeed) * dt, wa);
                _eatBiteTimerMs = 300.0;
            }
            else
            {
                _posY = groundY;
                _facingRight = diffX >= 0;
                _eatBiteTimerMs -= dtMs;
                if (_eatBiteTimerMs <= 0)
                {
                    _crumbs.Remove(target);
                    target.Close();
                    target.Dispose();
                    _needs.OnCrumbEaten();
                    _eatBiteTimerMs = 280.0;

                    if (_crumbs.Count == 0)
                    {
                        FinishMealAndNap();
                    }
                }
            }
        }

        private bool TryPlayBalloonVolleyball(float dt, Rectangle wa, float groundY)
        {
            if (_balloons.Count == 0 || _balloonBoopCooldownMs > 0) return false;

            BalloonProp target = null;
            float lowestY = float.MinValue;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;

            for (int i = 0; i < _balloons.Count; i++)
            {
                BalloonProp b = _balloons[i];
                if (b.IsDragging || b.IsFloatingAway) continue;
                float distX = Math.Abs(b.CenterX - petCenterX);
                if (distX > 360f * PhysicsScale) continue;
                if (b.PosY + b.PropHeight > groundY - 120f * PhysicsScale && b.PosY > lowestY)
                {
                    lowestY = b.PosY;
                    target = b;
                }
            }

            if (target == null)
            {
                _balloonNoticeShown = false;
                return false;
            }

            if (!_balloonNoticeShown)
            {
                _balloonNoticeShown = true;
                SpawnEmotion(ParticleKind.Exclamation);
            }

            ReleaseBedOccupancy();
            float pScale = PhysicsScale;
            float diffX = target.CenterX - petCenterX;
            _posY = groundY;

            if (!IsWithinHorizontalReach(target.CenterX, 26f * pScale, wa))
            {
                _facingRight = diffX > 0;
                if (_state != PetState.Run)
                {
                    EnterState(PetState.Run);
                }
                float speed = 185f * pScale;
                _posX += (_facingRight ? speed : -speed) * dt;
                _posX = Clamp(_posX, wa.Left, wa.Right - _atlas.ScaledWidth);
            }
            else if (target.PosY + target.PropHeight >= _posY + _atlas.TopPadding - 35f * pScale)
            {
                _facingRight = diffX >= 0;
                EnterState(PetState.Jump);
                _jumpWindupMs = 45.0;
                target.BoopUp((float)_rng.Next(-130, 131) * pScale, -290f * pScale);
                ConsumeAutonomousBalloonBoop(target);
                _balloonBoopCooldownMs = 650.0;
                _needs.OnSocialInteraction(10f);
                SpawnHearts(1);
                SpawnSparks(5, 0.52f, 0.22f);
            }
            else
            {
                _facingRight = diffX >= 0;
                if (_state != PetState.Sit)
                {
                    EnterState(PetState.Sit);
                }
            }

            return true;
        }

        private void UpdateLaserInput(double dtMs)
        {
            bool canUseLaser = !_forcedSleep && !_pausedForFullscreen &&
                _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Peeking;

            if (_laserMenuRequested && canUseLaser)
            {
                if (!_laserActive)
                {
                    ActivateLaserMode();
                }
                else if (_laserDot != null && !_laserDot.IsDisposed)
                {
                    if (!_laserDot.Visible) _laserDot.Show();
                    _laserDot.MoveToCursor(Cursor.Position);
                    if (_state != PetState.LaserChase && _perchedWindow == IntPtr.Zero)
                    {
                        EnterState(PetState.LaserChase);
                    }
                }
            }
            else if (_laserActive)
            {
                DeactivateLaserMode();
            }
        }

        private void ActivateLaserMode()
        {
            _laserActive = true;
            _sleepingFromAfk = false;
            _chaseCursor = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;
            ReleaseCarriedToy();
            ReleaseBedOccupancy();

            float pScale = PhysicsScale;
            if (_laserDot == null || _laserDot.IsDisposed)
            {
                _laserDot = new LaserDotProp(pScale);
            }
            _laserDot.MoveToCursor(Cursor.Position);
            if (!_pausedForFullscreen) _laserDot.Show();
            EnsurePetOnTopOfProps();
            NativeMethods.BringToTopWithoutActivate(_laserDot.Handle);
            RegisterLaserEscHotkey();

            SpawnEmotion(ParticleKind.Exclamation);

            if (_perchedWindow != IntPtr.Zero)
            {
                DetachFromWindow(true);
                return;
            }

            EnterState(PetState.LaserChase);
        }

        private void DeactivateLaserMode()
        {
            UnregisterLaserEscHotkey();
            _laserActive = false;
            _laserMenuRequested = false;
            if (_laserMenuItem != null && _laserMenuItem.Checked)
            {
                _laserMenuItem.Checked = false;
            }
            if (_laserDot != null && !_laserDot.IsDisposed)
            {
                _laserDot.Hide();
            }

            if (_state == PetState.LaserChase)
            {
                Rectangle wa = GetWorkArea();
                float groundY = GetGroundY(wa);
                if (_posY < groundY - 2f)
                {
                    EnterState(PetState.Falling);
                    _frameIndex = 2;
                }
                else
                {
                    _posY = groundY;
                    if (_needs.HeatExertion >= 0.35f && TryGoDrinkWater())
                    {
                        return;
                    }
                    SpawnEmotion(ParticleKind.Question);
                    EnterState(PetState.Sit);
                }
            }
        }

        internal void UpdateLaserChase(float dt, double dtMs, Rectangle wa, float groundY)
        {
            if (!_laserActive)
            {
                EnterState(PetState.Idle);
                return;
            }

            float pScale = PhysicsScale;
            Point cursor = Cursor.Position;
            if (_laserDot != null && !_laserDot.IsDisposed)
            {
                _laserDot.MoveToCursor(cursor);
            }

            if (_laserPounceCooldownMs > 0) _laserPounceCooldownMs -= dtMs;

            if (_laserPhase == LaserPhase.Pouncing)
            {
                if (_jumpWindupMs > 0)
                {
                    _jumpWindupMs -= dtMs;
                    _posY = groundY;
                    _frameIndex = 0;
                    if (_jumpWindupMs <= 0)
                    {
                        float dir = _facingRight ? 1f : -1f;
                        _velX = dir * 265f * pScale;
                        _velY = -395f * pScale;
                        _frameIndex = 1;
                        SpawnRunDust();
                    }
                    return;
                }

                float gravity = 1150f * pScale;
                _velY += gravity * dt;
                _posX += _velX * dt;
                _posY += _velY * dt;

                Rectangle virt = SystemInformation.VirtualScreen;
                if (_posX < virt.Left)
                {
                    _posX = virt.Left;
                    _velX = Math.Abs(_velX) * 0.4f;
                    _facingRight = true;
                }
                else if (_posX > virt.Right - _atlas.ScaledWidth)
                {
                    _posX = virt.Right - _atlas.ScaledWidth;
                    _velX = -Math.Abs(_velX) * 0.4f;
                    _facingRight = false;
                }

                if (_velY < -140f * pScale) _frameIndex = 1;
                else if (_velY < 140f * pScale) _frameIndex = 2;
                else _frameIndex = 3;

                Rectangle curWa = GetWorkArea();
                float curGroundY = GetGroundY(curWa);
                if (_posY >= curGroundY)
                {
                    _posY = curGroundY;
                    _velX = 0f;
                    _velY = 0f;
                    _laserPhase = LaserPhase.Missed;
                    _laserMissSlideVelX = (_facingRight ? 1f : -1f) * 115f * pScale;
                    _laserMissTimerMs = _rng.Next(480, 740);
                    _frameIndex = 0;
                    _frameTimerMs = 0;
                    SpawnLandingDust(1.35f);
                    SpawnSparks(4, _facingRight ? 0.72f : 0.28f, 0.78f);
                    SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Question : ParticleKind.SweatDrop);
                }
                return;
            }

            if (_laserPhase == LaserPhase.Missed)
            {
                if (Math.Abs(_laserMissSlideVelX) > 4f)
                {
                    MoveHorizontallyAcrossMonitors(_laserMissSlideVelX * dt, wa);
                    _laserMissSlideVelX *= (float)Math.Exp(-6.5 * dt);
                }
                else
                {
                    _posY = groundY;
                }

                _laserMissTimerMs -= dtMs;
                if (_laserMissTimerMs <= 0)
                {
                    _laserPhase = LaserPhase.Chasing;
                    _laserPounceCooldownMs = _rng.Next(550, 950);
                    _frameIndex = 0;
                    _frameTimerMs = 0;
                }
                return;
            }

            // Chasing phase
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = cursor.X - petCenterX;
            float absDiff = Math.Abs(diffX);
            bool dotIsElevated = cursor.Y < groundY - 12f * pScale;
            float pounceRange = dotIsElevated ? (160f * pScale) : (120f * pScale);

            if (absDiff > 12f * pScale)
            {
                _facingRight = diffX > 0;
            }

            if (_laserPounceCooldownMs <= 0 && absDiff <= pounceRange && absDiff >= 24f * pScale)
            {
                _laserPhase = LaserPhase.Pouncing;
                _jumpWindupMs = 55.0;
                _velX = 0f;
                _velY = 0f;
                _frameIndex = 0;
                return;
            }

            if (absDiff > 18f * pScale)
            {
                float speed = 225f * pScale;
                _velX = (_facingRight ? speed : -speed);
                MoveHorizontallyAcrossMonitors(_velX * dt, wa);
            }
            else
            {
                _velX = 0f;
                _posY = groundY;
                if (_laserPounceCooldownMs <= 0)
                {
                    _laserPhase = LaserPhase.Pouncing;
                    _jumpWindupMs = 45.0;
                    _frameIndex = 0;
                }
            }
        }

        internal void UpdateZoomies(float dt, double dtMs, Rectangle wa, float groundY)
        {
            float pScale = PhysicsScale;

            // Mid-zoomies mini-hop physics
            if (_posY < groundY || _velY < 0f)
            {
                _velY += 1150f * pScale * dt;
                _posY += _velY * dt;
                MoveHorizontallyWithWrap(_velX * dt, wa, false);
                float currentGroundY = GetGroundY(GetWorkArea());
                if (_posY >= currentGroundY)
                {
                    _posY = currentGroundY;
                    _velY = 0f;
                    SetSquash(1.18f, 0.82f);
                    SpawnLandingDust(1.1f);
                }
            }
            else
            {
                _posY = groundY;
                float speed = 268f * pScale;
                _velX = (_facingRight ? speed : -speed);
                MoveHorizontallyWithWrap(_velX * dt, wa, true);

                _zoomiesFlipTimerMs -= dtMs;
                if (_zoomiesFlipTimerMs <= 0)
                {
                    _zoomiesFlipTimerMs = _rng.Next(2000, 3600);
                    if (_rng.Next(100) < 45)
                    {
                        _facingRight = !_facingRight;
                        SetSquash(1.15f, 0.85f);
                        SpawnSparks(3, 0.5f, 0.78f);
                        SpawnRunDust();
                    }
                }

                _zoomiesJumpTimerMs -= dtMs;
                if (_zoomiesJumpTimerMs <= 0)
                {
                    _zoomiesJumpTimerMs = _rng.Next(1400, 2400);
                    _velY = -280f * pScale;
                    _velX = (_facingRight ? 210f : -210f) * pScale;
                    SetSquash(0.86f, 1.16f);
                }
            }

            _needs.HeatExertion = Math.Min(1.05f, _needs.HeatExertion + 0.16f * dt);
            _stateTimerMs -= dtMs;
            if (_stateTimerMs <= 0)
            {
                Rectangle currentWa = GetWorkArea();
                if (IsPartiallyOffScreen(currentWa))
                {
                    return;
                }
                _posY = GetGroundY(currentWa);
                _velX = 0f;
                _velY = 0f;
                _needs.HeatExertion = Math.Max(_needs.HeatExertion, 0.75f);
                if (!TryGoDrinkWater())
                {
                    EnterState(PetState.Panting);
                }
            }
        }

        internal void UpdateButterflyHunt(float dt, double dtMs, Rectangle wa, float groundY)
        {
            ButterflyProp target = null;
            for (int i = 0; i < _butterflies.Count; i++)
            {
                ButterflyProp bf = _butterflies[i];
                if (bf != null && !bf.IsDisposed && !bf.IsFlyingAway)
                {
                    target = bf;
                    break;
                }
            }

            if (target == null)
            {
                if (_posY < groundY)
                {
                    EnterState(PetState.Falling);
                    _frameIndex = 2;
                }
                else
                {
                    EnterState(PetState.Idle);
                }
                return;
            }

            float pScale = PhysicsScale;
            if (_butterflyJumpCooldownMs > 0) _butterflyJumpCooldownMs -= dtMs;
            if (_butterflyCatchCooldownMs > 0) _butterflyCatchCooldownMs -= dtMs;

            if (_posY < groundY || _velY < 0f)
            {
                _velY += 1100f * pScale * dt;
                _posX = Clamp(_posX + _velX * dt, wa.Left, wa.Right - _atlas.ScaledWidth);
                _posY += _velY * dt;

                float headX = _posX + _atlas.ScaledWidth * 0.5f;
                float headY = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.3f;
                float dxB = target.CenterX - headX;
                float dyB = target.CenterY - headY;
                if (_butterflyCatchCooldownMs <= 0 && dxB * dxB + dyB * dyB <= (42f * pScale) * (42f * pScale))
                {
                    _butterflyCatchCooldownMs = 500.0;
                    target.ScareUp((_facingRight ? 1f : -1f) * (target.IsFirefly ? 110f : 145f) * pScale);
                    SpawnSparks(target.IsFirefly ? 5 : 4, 0.5f, 0.25f);
                    SpawnEmotion(target.IsFirefly && _rng.Next(2) == 0 ? ParticleKind.Heart : ParticleKind.HappyStar);
                    _butterflyCatches++;
                    if (_butterflyCatches >= 3)
                    {
                        target.IsFlyingAway = true;
                        SpawnHearts(1);
                    }
                }

                if (_posY >= groundY)
                {
                    _posY = groundY;
                    _velX = 0f;
                    _velY = 0f;
                    SetSquash(1.16f, 0.84f);
                    SpawnLandingDust(1.0f);
                }
                return;
            }

            _posY = groundY;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = target.CenterX - petCenterX;
            float stopTol = (target.IsFirefly ? 22f : 10f) * pScale;
            if (Math.Abs(diffX) > stopTol)
            {
                _facingRight = diffX > 0;
                float speed = (target.IsFirefly ? 105f : 175f) * pScale;
                MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
            }

            float heightAboveFeet = (groundY + _atlas.ScaledHeight) - target.CenterY;
            if (_butterflyJumpCooldownMs <= 0 && Math.Abs(diffX) < 85f * pScale && heightAboveFeet < 185f * pScale)
            {
                _butterflyJumpCooldownMs = target.IsFirefly ? 2400.0 : 1500.0;
                _velY = (target.IsFirefly ? -320f : -410f) * pScale;
                _velX = target.IsFirefly
                    ? Clamp(diffX * 1.1f, -135f * pScale, 135f * pScale)
                    : Clamp(diffX * 1.4f, -180f * pScale, 180f * pScale);
                SetSquash(0.84f, 1.18f);
                SpawnRunDust();
            }
        }

        internal static bool IsTugVictory(double tugDurationMs)
        {
            return tugDurationMs >= 400.0;
        }

        internal static bool TryPickWindowHideSpot(Rectangle winRect, Rectangle workArea, int spriteWidth, out bool peekRightEdge, out float hidePosX)
        {
            peekRightEdge = true;
            hidePosX = 0f;

            if (winRect.Width >= (int)(workArea.Width * 0.92) && winRect.Height >= (int)(workArea.Height * 0.90))
            {
                return false;
            }

            int minRoom = Math.Max(42, (int)Math.Round(spriteWidth * 0.65f));
            int rightRoom = workArea.Right - winRect.Right;
            int leftRoom = winRect.Left - workArea.Left;

            bool canRight = rightRoom >= minRoom;
            bool canLeft = leftRoom >= minRoom;
            if (!canRight && !canLeft)
            {
                return false;
            }

            if (canRight && (!canLeft || rightRoom >= leftRoom))
            {
                peekRightEdge = true;
                hidePosX = winRect.Right;
                return true;
            }

            peekRightEdge = false;
            hidePosX = winRect.Left - spriteWidth;
            return true;
        }

        private void ReleaseTugRope()
        {
            if (_tugRope != null)
            {
                if (!_tugRope.IsDisposed)
                {
                    _tugRope.GrabStarted -= OnTugRopeGrabbed;
                    _tugRope.GrabReleased -= OnTugRopeReleased;
                    _tugRope.RightClicked -= OnTugRopeRightClicked;
                    _tugRope.PropInteracted -= EnsurePetOnTopOfProps;
                    _tugRope.Close();
                    _tugRope.Dispose();
                }
                _tugRope = null;
            }
        }

        private void GetTugMouthPosition(out float mouthX, out float mouthY)
        {
            float pScale = PhysicsScale;
            mouthX = _posX + _atlas.ScaledWidth * (_facingRight ? 0.79f : 0.21f);
            float bob = (_tugPhase == TugPhase.ApproachingCursor && (_frameIndex == 1 || _frameIndex == 3))
                ? (-1.5f * pScale)
                : 0f;
            mouthY = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.60f + bob;
        }

        private void PositionTugRope(float endOffsetX, float endOffsetY, float tension01, bool isInviting)
        {
            if (_tugRope == null || _tugRope.IsDisposed) return;

            float pScale = PhysicsScale;
            float mouthX;
            float mouthY;
            GetTugMouthPosition(out mouthX, out mouthY);
            float defaultDir = _facingRight ? 1f : -1f;
            float endX = mouthX + defaultDir * 44f * pScale + endOffsetX;
            float endY = mouthY + 10f * pScale + endOffsetY;

            _tugRope.UpdateEndpoints(mouthX, mouthY, endX, endY, tension01, _tugTensionPhase, isInviting);
        }

        private void StartTugOfWar(bool isAutonomous)
        {
            if (_forcedSleep || _pausedForFullscreen) return;
            if (!isAutonomous)
            {
                MarkUserNightInteraction();
            }

            _chaseCursor = false;
            _sleepingFromAfk = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;
            if (_laserActive || _laserMenuRequested) DeactivateLaserMode();
            ReleaseCarriedToy();
            ReleaseBedOccupancy();
            ReleaseTugRope();

            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }
            else if (_state == PetState.WindowHideSeek)
            {
                ExitWindowHideSeekToTaskbar();
            }

            if (_perchedWindow != IntPtr.Zero)
            {
                DetachFromWindow(true);
            }

            float pScale = PhysicsScale;
            _tugRope = new TugRopeProp(_posX, _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.5f, pScale);
            _tugRope.GrabStarted += OnTugRopeGrabbed;
            _tugRope.GrabReleased += OnTugRopeReleased;
            _tugRope.RightClicked += OnTugRopeRightClicked;
            _tugRope.PropInteracted += EnsurePetOnTopOfProps;
            if (!_pausedForFullscreen)
            {
                _tugRope.Show();
            }

            EnterState(PetState.TugOfWar);
            PositionTugRope(0f, 0f, 0f, false);
            EnsurePetOnTopOfProps();
            SpawnEmotion(ParticleKind.IdeaBulb);
        }

        internal void OnEnterTugOfWarState()
        {
            _tugPhase = TugPhase.ApproachingCursor;
            _tugTimerMs = 4500.0;
            _tugInviteHintTimerMs = 800.0;
            _tugDurationMs = 0;
            _tugDustTimerMs = 150.0;
            _tugPuffTimerMs = 450.0;
            _tugTensionPhase = 0f;
        }

        internal void OnExitTugOfWarState()
        {
            ReleaseTugRope();
        }

        private void OnTugRopeGrabbed()
        {
            if (_state != PetState.TugOfWar) return;
            _tugPhase = TugPhase.Tugging;
            _tugDurationMs = 0;
            _tugDustTimerMs = 80.0;
            _tugPuffTimerMs = 220.0;
            _tugTensionPhase = 0f;
            SetSquash(1.12f, 0.88f);
            SpawnEmotion(ParticleKind.Exclamation);
            SpawnRunDust();
        }

        private void OnTugRopeReleased()
        {
            if (_state != PetState.TugOfWar || _tugPhase != TugPhase.Tugging) return;

            float pScale = PhysicsScale;
            if (IsTugVictory(_tugDurationMs))
            {
                _tugPhase = TugPhase.VictoryHop;
                _tugTimerMs = 950.0;
                _velX = (_facingRight ? -1f : 1f) * 115f * pScale;
                _velY = -265f * pScale;
                SetSquash(0.84f, 1.22f);
                SpawnHearts(3);
                SpawnSparks(6, 0.5f, 0.38f);
                SpawnEmotion(ParticleKind.HappyStar);
                _settings.ToysPlayed++;
                _needs.OnSocialInteraction(18f);
                ReleaseTugRope();
            }
            else
            {
                _tugPhase = TugPhase.Inviting;
                _tugTimerMs = 12000.0;
                _tugInviteHintTimerMs = 1200.0;
            }
        }

        private void OnTugRopeRightClicked(LayeredPropForm prop)
        {
            if (_state == PetState.TugOfWar)
            {
                SpawnHearts(1);
                EnterState(PetState.Idle);
            }
        }

        internal void UpdateTugOfWar(float dt, double dtMs, Rectangle wa, float groundY)
        {
            if (_tugPhase != TugPhase.VictoryHop && (_tugRope == null || _tugRope.IsDisposed))
            {
                EnterState(PetState.Idle);
                return;
            }

            float pScale = PhysicsScale;
            Point cursor = Cursor.Position;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;

            if (_tugPhase == TugPhase.ApproachingCursor)
            {
                float targetX = wa.Contains(cursor) ? cursor.X : (wa.Left + wa.Width * 0.5f);
                float diffX = targetX - petCenterX;
                float stopDist = 72f * pScale;
                bool blockedLeft = diffX < 0 && !HasAdjacentScreen(wa, true) && _posX <= wa.Left + 2f;
                bool blockedRight = diffX > 0 && !HasAdjacentScreen(wa, false) && _posX >= wa.Right - _atlas.ScaledWidth - 2f;

                _tugTimerMs -= dtMs;
                if (Math.Abs(diffX) > stopDist && !blockedLeft && !blockedRight && _tugTimerMs > 0)
                {
                    _facingRight = diffX > 0;
                    float speed = 155f * pScale;
                    MoveHorizontallyAcrossMonitors((_facingRight ? speed : -speed) * dt, wa);
                    _tugTensionPhase += dt * 4f;
                    PositionTugRope(0f, (float)Math.Sin(_tugTimerMs * 0.02) * 3.0f * pScale, 0.1f, false);
                }
                else
                {
                    _posY = groundY;
                    _facingRight = diffX >= 0;
                    _tugPhase = TugPhase.Inviting;
                    _tugTimerMs = 16000.0;
                    _tugInviteHintTimerMs = 200.0;
                    SetSquash(1.12f, 0.88f);
                    PositionTugRope(0f, 0f, 0f, true);
                }
                return;
            }

            if (_tugPhase == TugPhase.Inviting)
            {
                _posY = groundY;
                _facingRight = (cursor.X >= petCenterX);
                _tugTimerMs -= dtMs;
                _tugInviteHintTimerMs -= dtMs;

                _tugTensionPhase += dt * 3.2f;
                float bob = (float)Math.Sin(_tugTimerMs * 0.012) * 4.5f * pScale;
                PositionTugRope((_facingRight ? 4f : -4f) * pScale, bob, 0.05f, true);

                if (_tugInviteHintTimerMs <= 0)
                {
                    _tugInviteHintTimerMs = 3200.0;
                    SetSquash(1.08f, 0.92f);
                    SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Exclamation : ParticleKind.MusicNote);
                    if (_showThoughtBubbles)
                    {
                        SpawnThoughtBubble(PetDesire.Play);
                    }
                }

                if (_tugTimerMs <= 0)
                {
                    SpawnEmotion(ParticleKind.Question);
                    EnterState(PetState.Idle);
                }
                return;
            }

            if (_tugPhase == TugPhase.Tugging)
            {
                if (!_tugRope.IsUserGrabbing)
                {
                    OnTugRopeReleased();
                    return;
                }

                _posY = groundY;
                _tugDurationMs += dtMs;
                _tugTensionPhase += dt * 13f;

                float rawDx = cursor.X - petCenterX;
                if (Math.Abs(rawDx) > 8f * pScale)
                {
                    _facingRight = rawDx > 0;
                }

                float mouthX;
                float mouthY;
                GetTugMouthPosition(out mouthX, out mouthY);

                float maxReach = 92f * pScale;
                float curDx = cursor.X - mouthX;
                float curDy = cursor.Y - mouthY;
                float curDist = (float)Math.Sqrt(curDx * curDx + curDy * curDy);
                float clampedDist = Math.Min(maxReach, curDist);
                float tension01 = Clamp(curDist / maxReach, 0f, 1f);
                float endX = (curDist > 1f) ? (mouthX + (curDx / curDist) * clampedDist) : (mouthX + (_facingRight ? 40f : -40f) * pScale);
                float endY = (curDist > 1f) ? (mouthY + (curDy / curDist) * clampedDist) : mouthY;

                float slideSpeed = Clamp(rawDx * 1.15f, -95f * pScale, 95f * pScale);
                if (Math.Abs(rawDx) > 28f * pScale)
                {
                    MoveHorizontallyAcrossMonitors((slideSpeed - (_facingRight ? 26f : -26f) * pScale * (float)Math.Abs(Math.Sin(_tugTensionPhase * 0.6))) * dt, wa);
                }

                SetSquash(1.09f + 0.05f * (float)Math.Sin(_tugTensionPhase), 0.91f - 0.04f * (float)Math.Sin(_tugTensionPhase));
                _tugRope.UpdateEndpoints(mouthX, mouthY, endX, endY, tension01, _tugTensionPhase, false);

                _needs.Energy = Math.Max(0f, _needs.Energy - 1.1f * dt);
                _needs.HeatExertion = Math.Min(1.08f, _needs.HeatExertion + 0.12f * dt);
                _needs.OnSocialInteraction(2.2f * dt);

                _tugDustTimerMs -= dtMs;
                if (_tugDustTimerMs <= 0)
                {
                    _tugDustTimerMs = 170.0;
                    SpawnRunDust();
                    SpawnSparks(2, _facingRight ? 0.72f : 0.28f, 0.58f);
                }

                _tugPuffTimerMs -= dtMs;
                if (_tugPuffTimerMs <= 0)
                {
                    _tugPuffTimerMs = 480.0;
                    SpawnSnoutPuff(true);
                }
                return;
            }

            // VictoryHop
            if (_posY < groundY || _velY < 0f)
            {
                float hopX = _posX;
                float hopY = _posY;
                float hopVx = _velX;
                float hopVy = _velY;
                bool landed = PetLifecycleController.StepVictoryHopPhysics(dt, pScale, groundY, ref hopX, ref hopY, ref hopVx, ref hopVy);
                float dxHop = hopX - _posX;
                _posY = hopY;
                _velX = hopVx;
                _velY = hopVy;
                MoveHorizontallyAcrossMonitors(dxHop, wa, false);
                float curGround = GetGroundY(GetWorkArea());
                if (landed || _posY >= curGround)
                {
                    _posY = curGround;
                    _velX = 0f;
                    _velY = 0f;
                    SetSquash(1.18f, 0.82f);
                    SpawnLandingDust(1.1f);
                }
                return;
            }

            _posY = groundY;
            _tugTimerMs -= dtMs;
            if (_tugTimerMs <= 0)
            {
                if (_needs.HeatExertion >= 0.95f)
                {
                    EnterState(PetState.Panting);
                }
                else
                {
                    EnterState(PetState.Idle);
                }
            }
        }

        private bool TryStartWindowHideSeek()
        {
            if (!_peekEnabled || _forcedSleep || _sleepingFromAfk || _pausedForFullscreen) return false;
            if (_state == PetState.Dragging || _state == PetState.Falling) return false;

            Rectangle wa = GetWorkArea();
            var surfaces = WindowSurfaceTracker.GetTopLevelSurfaces();
            for (int i = 0; i < surfaces.Count; i++)
            {
                Rectangle winRect = surfaces[i].Bounds;
                if (winRect.Height < _atlas.ScaledHeight + 24) continue;
                if (winRect.Right <= wa.Left + 20 || winRect.Left >= wa.Right - 20) continue;

                bool peekRightEdge;
                float hideX;
                if (!TryPickWindowHideSpot(winRect, wa, _atlas.ScaledWidth, out peekRightEdge, out hideX))
                {
                    continue;
                }

                float relY = 0.25f + (float)_rng.NextDouble() * 0.45f;
                float hideY = Clamp(winRect.Top + (winRect.Height - _atlas.ScaledHeight) * relY,
                    wa.Top + 12f,
                    wa.Bottom - _atlas.ScaledHeight - 12f);

                int checkX = peekRightEdge ? (winRect.Right - 4) : (winRect.Left + 4);
                int checkY = (int)Math.Round(hideY + _atlas.ScaledHeight * 0.5f);
                if (WindowSurfaceTracker.IsPointOccludedAboveWindow(surfaces[i].Handle, checkX, checkY))
                {
                    continue;
                }

                ReleaseCarriedToy();
                ReleaseBedOccupancy();
                ReleaseTugRope();
                _perchedWindow = IntPtr.Zero;
                _perchedRect = Rectangle.Empty;

                _hideWindowHandle = surfaces[i].Handle;
                _hideWindowRect = winRect;
                _hideOnRightEdge = peekRightEdge;
                _hideRelY = relY;
                _facingRight = peekRightEdge;
                _hidePhase = HideSeekPhase.SlidingOut;
                _hideProgress = 0f;
                _hideHoldTimerMs = _rng.Next(4500, 7500);
                _hideHintTimerMs = 1600.0;

                _posX = hideX;
                _posY = hideY;
                EnterState(PetState.WindowHideSeek);
                NativeMethods.BringToTopWithoutActivate(Handle);
                RenderCurrentFrame(true);
                return true;
            }

            return false;
        }

        private void TriggerManualHideSeek()
        {
            _chaseCursor = false;
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            SetForcedSleep(false);
            _pendingGoToBedAfterFall = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;

            if (_state == PetState.Dragging || _state == PetState.Falling) return;

            if (!TryStartWindowHideSeek())
            {
                TriggerManualPeek();
            }
        }

        private void ExitWindowHideSeekToTaskbar()
        {
            Rectangle wa = GetWorkArea();
            _posX = Clamp(_posX, wa.Left + 8f, wa.Right - _atlas.ScaledWidth - 8f);
            _posY = GetGroundY(wa);
            _hideWindowHandle = IntPtr.Zero;
            _particles.Clear();
            EnterState(PetState.Walk);
            RenderCurrentFrame(true);
        }

        private void PopOutFromWindowHideSeek()
        {
            if (_state != PetState.WindowHideSeek) return;

            float pScale = PhysicsScale;
            float dir = _hideOnRightEdge ? 1f : -1f;
            _facingRight = _hideOnRightEdge;
            _hideWindowHandle = IntPtr.Zero;
            EnterFallingState(dir * 135f * pScale, -200f * pScale, 2);
            SetSquash(0.84f, 1.22f);
            SpawnEmotion(ParticleKind.Exclamation);
            SpawnHearts(2);
            SpawnSparks(6, 0.5f, 0.45f);
            _settings.ToysPlayed++;
            _needs.OnSocialInteraction(16f);
        }

        internal void UpdateWindowHideSeek(float dt, double dtMs)
        {
            Rectangle winRect;
            if (!WindowSurfaceTracker.TryGetWindowBounds(_hideWindowHandle, out winRect))
            {
                ExitWindowHideSeekToTaskbar();
                return;
            }

            Rectangle wa = Screen.FromPoint(new Point(winRect.Left + winRect.Width / 2, winRect.Top + winRect.Height / 2)).WorkingArea;
            if (winRect.Width >= (int)(wa.Width * 0.92) && winRect.Height >= (int)(wa.Height * 0.90))
            {
                ExitWindowHideSeekToTaskbar();
                return;
            }

            _hideWindowRect = winRect;
            _posX = _hideOnRightEdge ? winRect.Right : (winRect.Left - _atlas.ScaledWidth);
            _posY = Clamp(winRect.Top + (winRect.Height - _atlas.ScaledHeight) * _hideRelY,
                wa.Top + 12f,
                wa.Bottom - _atlas.ScaledHeight - 12f);

            if (_hidePhase == HideSeekPhase.SlidingOut)
            {
                _hideProgress += dt / 0.40f;
                if (_hideProgress >= 1f)
                {
                    _hideProgress = 1f;
                    _hidePhase = HideSeekPhase.Hiding;
                    SpawnEmotion(ParticleKind.Question);
                }
                return;
            }

            if (_hidePhase == HideSeekPhase.Hiding)
            {
                Point cur = Cursor.Position;
                float visibleCenterX = _hideOnRightEdge
                    ? (_posX + _atlas.ScaledWidth * 0.25f)
                    : (_posX + _atlas.ScaledWidth * 0.75f);
                float visibleCenterY = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.45f;
                float dx = cur.X - visibleCenterX;
                float dy = cur.Y - visibleCenterY;
                float detectRadius = 58f * PhysicsScale;
                if (dx * dx + dy * dy <= detectRadius * detectRadius)
                {
                    PopOutFromWindowHideSeek();
                    return;
                }

                _hideHintTimerMs -= dtMs;
                if (_hideHintTimerMs <= 0)
                {
                    _hideHintTimerMs = 2400.0;
                    SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.MusicNote : ParticleKind.Question);
                }

                _hideHoldTimerMs -= dtMs;
                if (_hideHoldTimerMs <= 0)
                {
                    _hidePhase = HideSeekPhase.Retreating;
                }
                return;
            }

            // Retreating
            _hideProgress -= dt / 0.34f;
            if (_hideProgress <= 0f)
            {
                _hideProgress = 0f;
                ExitWindowHideSeekToTaskbar();
            }
        }
    }
}
