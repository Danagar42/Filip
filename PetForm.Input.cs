using System;
using System.Drawing;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed partial class PetForm
    {
        private void OnPetMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                if ((Control.ModifierKeys & Keys.Shift) != 0)
                {
                    if (_menu != null)
                    {
                        NativeMethods.SetForegroundWindow(Handle);
                        _menu.Show(Cursor.Position);
                    }
                    return;
                }
                // Zero-UI on desktop: plain right-click gives a natural cute reaction
                HandlePetRightClickReaction();
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                if (_state == PetState.Digging && _digThroughScreen && _digBurrowProgress > 0.65f)
                {
                    return;
                }
                _sleepingFromAfk = false;
                MarkUserNightInteraction();
                _mouseDown = true;
                _isDragging = false;
                _mouseDownScreen = Cursor.Position;
                _dragOffset = new Point(
                    _mouseDownScreen.X - (int)Math.Round(_posX),
                    _mouseDownScreen.Y - (int)Math.Round(_posY));
                Capture = true;
            }
        }

        private void HandlePetRightClickReaction()
        {
            if (_state == PetState.Dragging || _state == PetState.Falling) return;

            if (_state == PetState.Peeking)
            {
                HandlePetClick();
                return;
            }

            if (_state == PetState.WindowHideSeek)
            {
                PopOutFromWindowHideSeek();
                return;
            }

            if (_state == PetState.TugOfWar)
            {
                SpawnHearts(1);
                return;
            }

            if (_forcedSleep && (_state == PetState.Sleep || _state == PetState.GoingToBed))
            {
                SpawnZzz();
                return;
            }

            if (_state == PetState.Digging && _digThroughScreen)
            {
                if (_digBurrowProgress <= 0.65f) SpawnHearts(1);
                return;
            }

            if (_state == PetState.Eating || _state == PetState.CleaningCrumbs || _state == PetState.Fetching ||
                _state == PetState.Drinking || _state == PetState.CarryingTreasure ||
                _state == PetState.LaserChase || _state == PetState.ButterflyHunt)
            {
                SpawnHearts(1);
                return;
            }

            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            ReleaseBedOccupancy();
            SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Heart : ParticleKind.MusicNote);
            EnterState(_rng.Next(2) == 0 ? PetState.Sit : PetState.Jump);
        }

        private void OnPetMouseMove(object sender, MouseEventArgs e)
        {
            Point cur = Cursor.Position;

            if (!_mouseDown)
            {
                return;
            }

            if (!_isDragging)
            {
                int dx = cur.X - _mouseDownScreen.X;
                int dy = cur.Y - _mouseDownScreen.Y;
                if (dx * dx + dy * dy >= 36)
                {
                    _isDragging = true;
                    _rapidClickCount = 0;
                    _pendingGoToBedAfterFall = false;
                    MarkUserNightInteraction();
                    SetForcedSleep(false);
                    ReleaseCarriedToy();
                    ReleaseTugRope();
                    if (_laserActive || _laserMenuRequested) DeactivateLaserMode();
                    ReleaseBedOccupancy();
                    ReleaseFoodBowlOccupancy();
                    _perchedWindow = IntPtr.Zero;
                    _perchedRect = Rectangle.Empty;
                    if (_state == PetState.Sleep || _state == PetState.Eating)
                    {
                        SpawnEmotion(ParticleKind.Grumpy);
                    }
                    EnterState(PetState.Dragging);
                    _frameIndex = 2;
                    ClearParticlesOfKind(ParticleKind.SleepBubble);
                    _dizzyPendingAfterDrag = false;
                    _dragShakeLastX = cur.X;
                    _dragShakeLastDir = 0;
                    _dragShakeReversals = 0;
                    _dragShakeLastTime = DateTime.UtcNow;
                }
            }

            if (_isDragging)
            {
                float newX = cur.X - _dragOffset.X;
                float newY = cur.Y - _dragOffset.Y;

                Rectangle virt = SystemInformation.VirtualScreen;
                newX = Clamp(newX, virt.Left, virt.Right - _atlas.ScaledWidth);
                newY = Clamp(newY, virt.Top, virt.Bottom - _atlas.ScaledHeight);

                if (Math.Abs(newX - _posX) > 1.5f)
                {
                    _facingRight = newX > _posX;
                }

                DetectDragShake(cur.X);

                _posX = newX;
                _posY = newY;
                CheckMonitorDpiChange();
                RenderCurrentFrame(false);
            }
        }

        private void DetectDragShake(int cursorX)
        {
            DateTime now = DateTime.UtcNow;
            if ((now - _dragShakeLastTime).TotalMilliseconds > 1300)
            {
                _dragShakeReversals = 0;
                _dragShakeLastDir = 0;
            }

            if (_dragShakeLastX == int.MinValue)
            {
                _dragShakeLastX = cursorX;
                return;
            }

            int dx = cursorX - _dragShakeLastX;
            if (Math.Abs(dx) >= 18)
            {
                int dir = dx > 0 ? 1 : -1;
                if (_dragShakeLastDir != 0 && dir != _dragShakeLastDir)
                {
                    _dragShakeReversals++;
                    _dragShakeLastTime = now;
                    if (_dragShakeReversals >= 4 && !_dizzyPendingAfterDrag)
                    {
                        _dizzyPendingAfterDrag = true;
                        SpawnSweatDrop();
                        SpawnDizzyStars(1800f);
                    }
                }
                _dragShakeLastDir = dir;
                _dragShakeLastX = cursorX;
            }
        }

        private void UpdateHoverPetting(double dtMs)
        {
            if (_mouseDown || _isDragging || _forcedSleep || _pausedForFullscreen ||
                _state == PetState.Dragging || _state == PetState.Falling || _state == PetState.Jump || _state == PetState.Peeking)
            {
                _isCursorNearPet = false;
                _petRubCount = 0;
                _petTravelPx = 0f;
                _lastPetCursorPos = Point.Empty;
                return;
            }

            float pScale = PhysicsScale;
            float padX = 18f * pScale;
            float padY = 12f * pScale;
            float left = _posX - padX;
            float right = _posX + _atlas.ScaledWidth + padX;
            float top = _posY + _atlas.TopPadding - padY;
            float bottom = _posY + _atlas.ScaledHeight + padY;

            Point cur = Cursor.Position;
            bool inside = cur.X >= left && cur.X <= right && cur.Y >= top && cur.Y <= bottom;
            _isCursorNearPet = inside;

            if (!inside)
            {
                _petOutsideMs += dtMs;
                if (_petOutsideMs > 700.0)
                {
                    _petRubCount = 0;
                    _lastPetDir = 0;
                    _petTravelPx = 0f;
                    _lastPetCursorPos = Point.Empty;
                }
                return;
            }

            _petOutsideMs = 0;
            if (_lastPetCursorPos == Point.Empty)
            {
                _lastPetCursorPos = cur;
                _lastPetCursorX = cur.X;
                return;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - _lastPetRubTime).TotalMilliseconds > 1500)
            {
                _petRubCount = 0;
                _lastPetDir = 0;
                _petTravelPx = 0f;
            }

            int dx = cur.X - _lastPetCursorPos.X;
            int dy = cur.Y - _lastPetCursorPos.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist >= 2f)
            {
                _petTravelPx += dist;
                _lastPetRubTime = now;
                _lastPetCursorPos = cur;

                if (Math.Abs(cur.X - _lastPetCursorX) >= 6)
                {
                    int dir = (cur.X - _lastPetCursorX) > 0 ? 1 : -1;
                    if (_lastPetDir != 0 && dir != _lastPetDir)
                    {
                        _petRubCount++;
                    }
                    _lastPetDir = dir;
                    _lastPetCursorX = cur.X;
                }
            }

            if ((_petRubCount >= 2 || _petTravelPx >= 85f * pScale) && (now - _lastPetRewardTime).TotalMilliseconds > 1100)
            {
                _petRubCount = 0;
                _petTravelPx = 0f;
                _lastPetRewardTime = now;
                _sleepingFromAfk = false;
                MarkUserNightInteraction();
                _stubbornTimerMs = 0;
                _settings.PetsCount++;
                _needs.OnSocialInteraction(28f + _settings.GetBondLevel() * 12f);
                ReleaseBedOccupancy();
                SetSquash(1.14f, 0.86f);
                SpawnHearts(_rng.Next(2, 4));
                SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.HappyStar : ParticleKind.MusicNote);
                SpawnSparks(3, 0.50f, 0.24f);
                if (_rng.Next(100) < 55)
                {
                    SpawnSnoutPuff(true);
                }
                if (_state != PetState.Eating && _state != PetState.CleaningCrumbs && _state != PetState.GoingToBed &&
                    _state != PetState.Fetching && _state != PetState.Drinking && _state != PetState.CarryingTreasure &&
                    _state != PetState.LaserChase && _state != PetState.ButterflyHunt)
                {
                    int roll = _rng.Next(100);
                    EnterState(roll < 35 ? PetState.BellyRoll : (roll < 70 ? PetState.Play : PetState.Sit));
                }
            }
        }

        private void OnPetMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !_mouseDown) return;

            _mouseDown = false;
            Capture = false;

            if (_isDragging)
            {
                FinishPetDrag();
            }
            else
            {
                HandlePetClick();
            }
        }

        private void OnPetMouseCaptureChanged(object sender, EventArgs e)
        {
            if (!Capture && _mouseDown)
            {
                _mouseDown = false;
                if (_isDragging)
                {
                    FinishPetDrag();
                }
            }
        }

        private void FinishPetDrag()
        {
            _isDragging = false;
            CheckMonitorDpiChange();

            Rectangle wa = GetWorkArea();
            float groundY = GetGroundY(wa);

            if (_bed != null && !_bed.IsDisposed && _bed.Visible)
            {
                float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
                float petBottomY = _posY + _atlas.ScaledHeight;
                if (Math.Abs(petCenterX - _bed.CenterX) <= _bed.PropWidth * 0.65f &&
                    petBottomY >= _bed.PosY - 30f * PhysicsScale)
                {
                    SetForcedSleep(true);
                    EnterBedSleep();
                    return;
                }
            }

            if (_sitOnWindows && TryLandOnWindow(groundY, true))
            {
                if (_dizzyPendingAfterDrag)
                {
                    EnterDizzyState();
                }
                else if ((_needs.Energy < 32f || _justAteTimerMs > 0) && _rng.Next(100) < 42)
                {
                    _stubbornTimerMs = 4500.0;
                    SpawnEmotion(ParticleKind.Grumpy);
                    EnterState(PetState.Sit);
                }
                else
                {
                    EnterState(PetState.Idle);
                }
                return;
            }

            if (_posY < groundY - 2f)
            {
                _state = PetState.Falling;
                _velX = 0f;
                _velY = 0f;
                _frameIndex = 2;
            }
            else
            {
                _posX = Clamp(_posX, wa.Left, wa.Right - _atlas.ScaledWidth);
                _posY = groundY;
                if (_dizzyPendingAfterDrag)
                {
                    EnterDizzyState();
                }
                else if ((_needs.Energy < 32f || _justAteTimerMs > 0) && _rng.Next(100) < 42)
                {
                    _stubbornTimerMs = 4500.0;
                    SpawnEmotion(ParticleKind.Grumpy);
                    EnterState(PetState.Sit);
                }
                else
                {
                    EnterState(PetState.Idle);
                }
            }
        }

        private void HandlePetClick()
        {
            if (_state == PetState.WindowHideSeek)
            {
                PopOutFromWindowHideSeek();
                return;
            }

            if (_state == PetState.Peeking)
            {
                float pScale = PhysicsScale;
                _posX = _peekFromLeft ? (_peekMonitorWa.Left + 10f) : (_peekMonitorWa.Right - _atlas.ScaledWidth - 10f);
                _facingRight = _peekFromLeft;
                _state = PetState.Falling;
                _velX = (_peekFromLeft ? 120f : -120f) * pScale;
                _velY = -170f * pScale;
                _frameIndex = 2;
                SpawnEmotion(ParticleKind.Exclamation);
                SpawnHearts(1);
                return;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - _lastClickUtc).TotalMilliseconds <= RapidClickWindowMs)
            {
                _rapidClickCount++;
            }
            else
            {
                _rapidClickCount = 1;
            }
            _lastClickUtc = now;

            if (_forcedSleep && (_state == PetState.Sleep || _state == PetState.GoingToBed))
            {
                if (_rapidClickCount >= 2)
                {
                    _rapidClickCount = 0;
                    WakeUpFromQuietSleep();
                }
                else
                {
                    SpawnZzz();
                }
                return;
            }

            if (_rapidClickCount >= RapidClicksToSleep)
            {
                _rapidClickCount = 0;
                SendToBedQuietly();
                return;
            }

            if (_rapidClickCount == 1)
            {
                ReleaseBedOccupancy();
                float bodyH = Math.Max(1f, _atlas.SpriteBodyHeight);
                float relY = Clamp((_mouseDownScreen.Y - _posY - _atlas.TopPadding) / bodyH, 0f, 1f);
                float rawRelX = Clamp((_mouseDownScreen.X - _posX) / Math.Max(1f, _atlas.ScaledWidth), 0f, 1f);
                float forwardRelX = _facingRight ? rawRelX : (1f - rawRelX);

                if (forwardRelX >= 0.58f && relY >= 0.24f && relY <= 0.58f)
                {
                    // Nose boop -> funny sneeze!
                    _settings.PetsCount++;
                    _needs.OnSocialInteraction(12f);
                    SetSquash(1.16f, 0.84f);
                    SpawnSnoutPuff(true);
                    SpawnEmotion(ParticleKind.Exclamation);
                    if (_state == PetState.Sleep || _state == PetState.GoingToBed)
                    {
                        EnterState(PetState.Sit);
                    }
                }
                else if (relY < 0.28f)
                {
                    // Ear poke -> curious head turn or happy ear scratch
                    _settings.PetsCount++;
                    _needs.OnSocialInteraction(10f);
                    SetSquash(0.92f, 1.08f);
                    _facingRight = !_facingRight;
                    SpawnEmotion(ParticleKind.Question);
                    if (_rng.Next(100) < 35 && _state != PetState.Fetching && _state != PetState.Eating && _state != PetState.LaserChase)
                    {
                        EnterState(PetState.EarScratch);
                    }
                    else if (_state == PetState.Sleep || _state == PetState.GoingToBed)
                    {
                        EnterState(PetState.Sit);
                    }
                }
                else
                {
                    // Back / belly rub -> belly roll, hearts & happy grunt
                    _settings.PetsCount++;
                    _needs.OnSocialInteraction(15f);
                    SetSquash(1.14f, 0.86f);
                    SpawnHearts(2);
                    SpawnEmotion(ParticleKind.MusicNote);
                    if (_rng.Next(100) < 60) SpawnSnoutPuff(true);
                    if (_state != PetState.Jump && _state != PetState.Fetching && _state != PetState.Eating &&
                        _state != PetState.CleaningCrumbs && _state != PetState.Drinking &&
                        _state != PetState.CarryingTreasure && _state != PetState.LaserChase)
                    {
                        EnterState(_rng.Next(100) < 55 ? PetState.BellyRoll : (_rng.Next(2) == 0 ? PetState.Play : PetState.Sit));
                    }
                }
            }
            else if (_rapidClickCount == 3 || _rapidClickCount == 4)
            {
                SpawnZzz();
                if (_state != PetState.Jump && _state != PetState.Fetching && _state != PetState.Eating &&
                    _state != PetState.CleaningCrumbs && _state != PetState.Drinking &&
                    _state != PetState.CarryingTreasure && _state != PetState.LaserChase)
                {
                    EnterState(PetState.Sit);
                }
            }
            else
            {
                if (_state != PetState.Play && _state != PetState.Jump && _state != PetState.Fetching &&
                    _state != PetState.Eating && _state != PetState.CleaningCrumbs && _state != PetState.Drinking &&
                    _state != PetState.CarryingTreasure && _state != PetState.LaserChase)
                {
                    EnterState(PetState.Play);
                }
            }
        }
    }
}
