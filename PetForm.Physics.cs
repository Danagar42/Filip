using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed partial class PetForm
    {
        internal enum WindowShakeOutcome
        {
            None,
            Cling,
            FallOff
        }

        internal static WindowShakeOutcome EvaluateWindowShake(int dx, int dy, double dtMs, float pScale, ref int lastDir, ref int reversals, ref double windowMs)
        {
            float scale = pScale < 0.5f ? 0.5f : pScale;
            if (dy >= (int)Math.Round(90f * scale))
            {
                lastDir = 0;
                reversals = 0;
                windowMs = 0;
                return WindowShakeOutcome.FallOff;
            }

            windowMs += dtMs;
            if (windowMs > 1200.0)
            {
                lastDir = 0;
                reversals = 0;
                windowMs = 0;
            }

            int minDx = (int)Math.Round(10f * scale);
            if (Math.Abs(dx) >= minDx)
            {
                int dir = dx > 0 ? 1 : -1;
                if (lastDir != 0 && dir != lastDir)
                {
                    reversals++;
                    windowMs = 0;
                }
                lastDir = dir;
            }

            if (reversals >= 5)
            {
                lastDir = 0;
                reversals = 0;
                windowMs = 0;
                return WindowShakeOutcome.FallOff;
            }
            if (reversals >= 2)
            {
                return WindowShakeOutcome.Cling;
            }
            return WindowShakeOutcome.None;
        }

        private void DetachFromWindow(bool startFallingIfAirborne)
        {
            _perchedWindow = IntPtr.Zero;
            _perchedRect = Rectangle.Empty;
            _winShakeLastDir = 0;
            _winShakeReversals = 0;
            _winShakeTimerMs = 0;

            if (startFallingIfAirborne)
            {
                Rectangle wa = GetWorkArea();
                if (_posY < GetGroundY(wa) - 4f)
                {
                    EnterFallingState(0f, 0f, 2);
                }
            }
        }

        private void EnterFallingState(float velX, float velY, int frameIndex)
        {
            EnterState(PetState.Falling);
            _velX = velX;
            _velY = velY;
            _frameIndex = frameIndex;
        }

        internal void UpdateFalling(float dt, Rectangle wa, float groundY)
        {
            float pScale = PhysicsScale;
            float gravity = 980f * pScale;
            float prevBottom = _posY + _atlas.ScaledHeight;

            _velY += gravity * dt;
            _posX += _velX * dt;
            _posY += _velY * dt;
            _velX *= (float)Math.Pow(0.25, dt);
            _posX = Clamp(_posX, wa.Left, wa.Right - _atlas.ScaledWidth);

            if (!_pendingGoToBedAfterFall && _sitOnWindows && _velY > 0 && TryLandOnWindowSweep(prevBottom, _posY + _atlas.ScaledHeight, IntPtr.Zero))
            {
                float impact = Math.Abs(_velY) / Math.Max(0.5f, pScale);
                _velX = 0f;
                _velY = 0f;
                SpawnLandingDust(impact > 520f ? 1.45f : 1.0f);
                if (_dizzyPendingAfterDrag || impact > 640f)
                {
                    EnterDizzyState();
                }
                else
                {
                    EnterState(PetState.Idle);
                }
                return;
            }

            if (_posY >= groundY)
            {
                float impact = Math.Abs(_velY) / Math.Max(0.5f, pScale);
                _posY = groundY;
                _velX = 0f;
                _velY = 0f;
                _perchedWindow = IntPtr.Zero;
                EnsurePetOnTopOfProps();
                SetSquash(1.18f, 0.82f);
                SpawnLandingDust(impact > 520f ? 1.5f : 1.0f);
                if (_pendingGoToBedAfterFall)
                {
                    _pendingGoToBedAfterFall = false;
                    _dizzyPendingAfterDrag = false;
                    StartGoingToBedOrSleepNow();
                }
                else if (_dizzyPendingAfterDrag || impact > 640f)
                {
                    EnterDizzyState();
                }
                else
                {
                    EnterState(PetState.Idle);
                }
            }
            else
            {
                _frameIndex = (_velY < 200f * pScale) ? 2 : 3;
            }
        }

        private bool TryLandOnWindow(float taskbarGroundY, bool allowSmallSnap)
        {
            float feetY = _posY + _atlas.ScaledHeight;
            float centerX = _posX + _atlas.ScaledWidth * 0.5f;
            float snapTol = allowSmallSnap ? 24f * PhysicsScale : 10f;

            List<WindowSurface> surfaces = WindowSurfaceTracker.GetTopLevelSurfaces();
            for (int i = 0; i < surfaces.Count; i++)
            {
                Rectangle r = surfaces[i].Bounds;
                if (r.Top >= taskbarGroundY + _atlas.ScaledHeight - 20) continue;
                if (centerX < r.Left + 12 || centerX > r.Right - 12) continue;

                if (Math.Abs(feetY - r.Top) <= snapTol)
                {
                    if (WindowSurfaceTracker.IsPointOccludedAboveWindow(surfaces[i].Handle, (int)centerX, r.Top + 4))
                    {
                        continue;
                    }
                    _perchedWindow = surfaces[i].Handle;
                    _perchedRect = r;
                    _occlusionCheckTimerMs = 0;
                    _posY = r.Top - _atlas.ScaledHeight;
                    _posX = Clamp(_posX, r.Left, r.Right - _atlas.ScaledWidth);
                    return true;
                }
            }
            return false;
        }

        private bool TryLandOnWindowSweep(float prevFeetY, float currFeetY, IntPtr ignoreWindow)
        {
            float centerX = _posX + _atlas.ScaledWidth * 0.5f;
            List<WindowSurface> surfaces = WindowSurfaceTracker.GetTopLevelSurfaces();
            for (int i = 0; i < surfaces.Count; i++)
            {
                if (ignoreWindow != IntPtr.Zero && surfaces[i].Handle == ignoreWindow) continue;
                Rectangle r = surfaces[i].Bounds;
                if (centerX < r.Left + 16 || centerX > r.Right - 16) continue;
                if (prevFeetY <= r.Top + 8f && currFeetY >= r.Top)
                {
                    if (WindowSurfaceTracker.IsPointOccludedAboveWindow(surfaces[i].Handle, (int)centerX, r.Top + 4))
                    {
                        continue;
                    }
                    _perchedWindow = surfaces[i].Handle;
                    _perchedRect = r;
                    _occlusionCheckTimerMs = 0;
                    _posY = r.Top - _atlas.ScaledHeight;
                    _posX = Clamp(_posX, r.Left, r.Right - _atlas.ScaledWidth);
                    return true;
                }
            }
            return false;
        }

        internal static bool TryComputeBallisticJump(float startX, float startY, float targetX, float targetY, float pScale, out float outVelX, out float outVelY)
        {
            outVelX = 0f;
            outVelY = 0f;

            float g = 1150f * pScale;
            float clearance = 42f * pScale;
            float apexY = Math.Min(startY, targetY) - clearance;
            float hUp = startY - apexY;
            float hDown = targetY - apexY;
            if (hUp <= 1f || hDown <= 1f) return false;

            float vy = -(float)Math.Sqrt(2.0 * g * hUp);
            if (Math.Abs(vy) > 780f * pScale) return false;

            float tUp = -vy / g;
            float tDown = (float)Math.Sqrt(2.0 * hDown / g);
            float tTotal = tUp + tDown;
            if (tTotal <= 0.1f) return false;

            float vx = (targetX - startX) / tTotal;
            if (Math.Abs(vx) > 330f * pScale) return false;

            outVelX = vx;
            outVelY = vy;
            return true;
        }

        private bool TryAutonomousJumpToWindow(Rectangle wa, float groundY)
        {
            if (!_sitOnWindows || _perchedWindow != IntPtr.Zero || _windowJumpCooldownMs > 0)
            {
                return false;
            }

            float pScale = PhysicsScale;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float taskbarY = groundY + _atlas.ScaledHeight;

            List<WindowSurface> surfaces = WindowSurfaceTracker.GetTopLevelSurfaces();
            float bestScore = float.MaxValue;
            float bestTargetX = 0f;
            float bestTargetY = 0f;
            bool found = false;

            for (int i = 0; i < surfaces.Count; i++)
            {
                Rectangle r = surfaces[i].Bounds;
                if (r.Width < _atlas.ScaledWidth + 24) continue;

                float heightAboveTaskbar = taskbarY - r.Top;
                if (heightAboveTaskbar < 36f * pScale || heightAboveTaskbar > 240f * pScale) continue;

                float minLandX = r.Left + _atlas.ScaledWidth * 0.55f;
                float maxLandX = r.Right - _atlas.ScaledWidth * 0.55f;
                if (maxLandX <= minLandX) continue;

                float targetCenterX = Clamp(petCenterX, minLandX, maxLandX);
                float dx = Math.Abs(targetCenterX - petCenterX);
                if (dx > 185f * pScale) continue;

                if (WindowSurfaceTracker.IsPointOccludedAboveWindow(surfaces[i].Handle, (int)Math.Round(targetCenterX), r.Top + 4))
                {
                    continue;
                }

                float score = dx + heightAboveTaskbar * 0.6f;
                if (score < bestScore)
                {
                    float candidatePosX = targetCenterX - _atlas.ScaledWidth * 0.5f;
                    float candidatePosY = r.Top - _atlas.ScaledHeight;
                    float vx, vy;
                    if (TryComputeBallisticJump(_posX, _posY, candidatePosX, candidatePosY, pScale, out vx, out vy))
                    {
                        bestScore = score;
                        bestTargetX = candidatePosX;
                        bestTargetY = candidatePosY;
                        found = true;
                    }
                }
            }

            if (!found) return false;

            float launchVx, launchVy;
            if (!TryComputeBallisticJump(_posX, _posY, bestTargetX, bestTargetY, pScale, out launchVx, out launchVy))
            {
                return false;
            }

            _facingRight = bestTargetX >= _posX;
            _hasPlannedJump = true;
            _plannedJumpVelX = launchVx;
            _plannedJumpVelY = launchVy;
            _jumpIgnoreWindow = IntPtr.Zero;
            _windowJumpCooldownMs = _rng.Next(35000, 60000);
            EnterState(PetState.Jump);
            return true;
        }

        private bool TryHopToAdjacentWindow(bool headingRight)
        {
            if (!_sitOnWindows || _perchedWindow == IntPtr.Zero || _windowJumpCooldownMs > 0)
            {
                return false;
            }

            float pScale = PhysicsScale;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;

            List<WindowSurface> surfaces = WindowSurfaceTracker.GetTopLevelSurfaces();
            float bestDist = float.MaxValue;
            float bestVx = 0f;
            float bestVy = 0f;
            bool found = false;

            for (int i = 0; i < surfaces.Count; i++)
            {
                if (surfaces[i].Handle == _perchedWindow) continue;
                Rectangle r = surfaces[i].Bounds;
                if (r.Width < _atlas.ScaledWidth + 16) continue;

                float dy = r.Top - _perchedRect.Top;
                if (dy < -140f * pScale || dy > 320f * pScale) continue;

                float minLandX = r.Left + _atlas.ScaledWidth * 0.55f;
                float maxLandX = r.Right - _atlas.ScaledWidth * 0.55f;
                if (maxLandX <= minLandX) continue;

                float targetCenterX = headingRight ? minLandX : maxLandX;
                float dx = headingRight ? (targetCenterX - petCenterX) : (petCenterX - targetCenterX);
                if (dx < 20f * pScale || dx > 240f * pScale) continue;

                if (WindowSurfaceTracker.IsPointOccludedAboveWindow(surfaces[i].Handle, (int)Math.Round(targetCenterX), r.Top + 4))
                {
                    continue;
                }

                float targetPosX = targetCenterX - _atlas.ScaledWidth * 0.5f;
                float targetPosY = r.Top - _atlas.ScaledHeight;
                float vx, vy;
                if (TryComputeBallisticJump(_posX, _posY, targetPosX, targetPosY, pScale, out vx, out vy))
                {
                    if (dx < bestDist)
                    {
                        bestDist = dx;
                        bestVx = vx;
                        bestVy = vy;
                        found = true;
                    }
                }
            }

            if (!found) return false;

            _jumpIgnoreWindow = _perchedWindow;
            _perchedWindow = IntPtr.Zero;
            _perchedRect = Rectangle.Empty;
            _facingRight = headingRight;
            _hasPlannedJump = true;
            _plannedJumpVelX = bestVx;
            _plannedJumpVelY = bestVy;
            _windowJumpCooldownMs = 6500.0;
            EnterState(PetState.Jump);
            return true;
        }

        private bool ValidatePerchedWindow(double dtMs, out float left, out float right, out float groundY)
        {
            left = 0;
            right = 0;
            groundY = 0;

            Rectangle newRect;
            if (!WindowSurfaceTracker.TryGetWindowBounds(_perchedWindow, out newRect))
            {
                return false;
            }

            if (!WindowSurfaceTracker.IsWindowTopUsableForPerch(newRect))
            {
                return false;
            }

            if (_winClingCooldownMs > 0) _winClingCooldownMs -= dtMs;
            int dx = newRect.Left - _perchedRect.Left;
            int dy = newRect.Top - _perchedRect.Top;
            if (dx != 0 || dy != 0)
            {
                _posX += dx;
                _posY += dy;
            }

            WindowShakeOutcome shake = EvaluateWindowShake(dx, dy, dtMs, PhysicsScale, ref _winShakeLastDir, ref _winShakeReversals, ref _winShakeTimerMs);
            if (shake == WindowShakeOutcome.FallOff)
            {
                _dizzyPendingAfterDrag = true;
                return false;
            }
            if (shake == WindowShakeOutcome.Cling && _winClingCooldownMs <= 0)
            {
                _winClingCooldownMs = 600.0;
                SetSquash(1.20f, 0.78f);
                SpawnSweatDrop();
                SpawnEmotion(ParticleKind.Exclamation);
            }

            _perchedRect = newRect;

            _occlusionCheckTimerMs += dtMs;
            if (_occlusionCheckTimerMs >= 220.0)
            {
                _occlusionCheckTimerMs = 0;
                int centerX = (int)Math.Round(_posX + _atlas.ScaledWidth * 0.5f);
                if (WindowSurfaceTracker.IsPointOccludedAboveWindow(_perchedWindow, centerX, newRect.Top + 4))
                {
                    return false;
                }
            }

            left = newRect.Left;
            right = newRect.Right;
            groundY = newRect.Top - _atlas.ScaledHeight;
            return true;
        }

        private bool IsWithinHorizontalReach(float targetX, float normalReach, Rectangle wa)
        {
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float diffX = targetX - petCenterX;
            if (Math.Abs(diffX) <= normalReach)
            {
                return true;
            }

            float edgeReach = _atlas.ScaledWidth * 0.65f + 20f * PhysicsScale;
            if (diffX < 0 && !HasAdjacentScreen(wa, true) && _posX <= wa.Left + 2f && Math.Abs(diffX) <= edgeReach)
            {
                return true;
            }
            if (diffX > 0 && !HasAdjacentScreen(wa, false) && _posX >= wa.Right - _atlas.ScaledWidth - 2f && Math.Abs(diffX) <= edgeReach)
            {
                return true;
            }

            return false;
        }

        private void MoveHorizontallyAcrossMonitors(float deltaX, Rectangle wa)
        {
            MoveHorizontallyAcrossMonitors(deltaX, wa, true);
        }

        private void MoveHorizontallyAcrossMonitors(float deltaX, Rectangle wa, bool updateGroundY)
        {
            _posX += deltaX;
            if (!HasAdjacentScreen(wa, true) && _posX < wa.Left)
            {
                _posX = wa.Left;
                if (_velX < 0) _velX = 0;
            }
            if (!HasAdjacentScreen(wa, false) && _posX > wa.Right - _atlas.ScaledWidth)
            {
                _posX = wa.Right - _atlas.ScaledWidth;
                if (_velX > 0) _velX = 0;
            }
            CheckMonitorDpiChange();
            if (updateGroundY)
            {
                _posY = GetGroundY(GetWorkArea());
            }
        }

        internal static bool TryWrapHorizontal(float posX, int spriteWidth, float minScreenLeft, float maxScreenRight, bool movingRight, out float wrappedPosX)
        {
            if (movingRight && posX >= maxScreenRight)
            {
                wrappedPosX = minScreenLeft - spriteWidth + 1f;
                return true;
            }
            if (!movingRight && posX <= minScreenLeft - spriteWidth)
            {
                wrappedPosX = maxScreenRight - 1f;
                return true;
            }
            wrappedPosX = posX;
            return false;
        }

        private void GetHorizontalWrapBounds(Rectangle currentWa, out float minLeft, out float maxRight)
        {
            minLeft = currentWa.Left;
            maxRight = currentWa.Right;

            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                Rectangle wa = screens[i].WorkingArea;
                bool verticalOverlap = wa.Bottom > currentWa.Top && wa.Top < currentWa.Bottom;
                if (!verticalOverlap) continue;
                if (wa.Left < minLeft) minLeft = wa.Left;
                if (wa.Right > maxRight) maxRight = wa.Right;
            }
        }

        private bool IsPartiallyOffScreen(Rectangle wa)
        {
            return _posX < wa.Left + 2f || _posX > wa.Right - _atlas.ScaledWidth - 2f;
        }

        private bool MoveHorizontallyWithWrap(float deltaX, Rectangle wa, bool updateGroundY)
        {
            _posX += deltaX;
            float minLeft;
            float maxRight;
            GetHorizontalWrapBounds(wa, out minLeft, out maxRight);

            float wrappedX;
            bool wrapped = TryWrapHorizontal(_posX, _atlas.ScaledWidth, minLeft, maxRight, deltaX >= 0f, out wrappedX);
            if (wrapped)
            {
                _posX = wrappedX;
            }

            CheckMonitorDpiChange();
            if (updateGroundY)
            {
                _posY = GetGroundY(GetWorkArea());
            }
            return wrapped;
        }
    }
}
