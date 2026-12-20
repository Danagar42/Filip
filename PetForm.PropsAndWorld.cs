using System;
using System.Drawing;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed partial class PetForm
    {
        internal static float ResolvePropX(float savedRelX, int legacySavedX, Rectangle wa, int propWidth, float fallbackX)
        {
            float maxSpan = Math.Max(0f, wa.Width - propWidth);
            if (savedRelX >= 0f && savedRelX <= 1f)
            {
                return wa.Left + savedRelX * maxSpan;
            }
            if (legacySavedX != int.MinValue)
            {
                return Clamp((float)legacySavedX, wa.Left, wa.Right - propWidth);
            }
            return Clamp(fallbackX, wa.Left, wa.Right - propWidth);
        }

        private static float ComputePropRelX(float posX, Rectangle wa, int propWidth)
        {
            float span = Math.Max(1f, wa.Width - propWidth);
            return Clamp((posX - wa.Left) / span, 0f, 1f);
        }

        private void ToggleBed(bool show, bool saveSettings)
        {
            if (saveSettings)
            {
                _settings.ShowBed = show;
                _settings.Save();
            }

            if (show)
            {
                if (_bed == null || _bed.IsDisposed)
                {
                    Rectangle wa = GetWorkArea();
                    Rectangle targetWa = (_settings.SavedBedX != int.MinValue && _settings.SavedBedRelX < 0f)
                        ? Screen.FromPoint(new Point(_settings.SavedBedX, wa.Bottom - 20)).WorkingArea
                        : wa;
                    float fallbackBedX = targetWa.Right - _atlas.SleepScaledWidth - 36f;
                    float bedX = ResolvePropX(_settings.SavedBedRelX, _settings.SavedBedX, targetWa, _atlas.SleepScaledWidth, fallbackBedX);

                    _bed = new BedProp(bedX, targetWa, _atlas.SleepScaledWidth);
                    _bed.BedClicked += OnBedClicked;
                    _bed.BedMoved += OnBedMoved;
                    _bed.PropInteracted += EnsurePetOnTopOfProps;
                    if (!_pausedForFullscreen)
                    {
                        _bed.Show();
                        EnsurePetOnTopOfProps();
                    }
                }
            }
            else
            {
                ReleaseBedOccupancy();
                if (_bed != null && !_bed.IsDisposed)
                {
                    _bed.BedClicked -= OnBedClicked;
                    _bed.BedMoved -= OnBedMoved;
                    _bed.PropInteracted -= EnsurePetOnTopOfProps;
                    _bed.Close();
                    _bed.Dispose();
                }
                _bed = null;
                if (_state == PetState.GoingToBed)
                {
                    EnterState(_forcedSleep ? PetState.Sleep : PetState.Idle);
                }
            }
        }

        private void OnBedClicked()
        {
            if (_forcedSleep && (_state == PetState.Sleep || _state == PetState.GoingToBed))
            {
                WakeUpFromQuietSleep();
            }
            else
            {
                SendToBedQuietly();
            }
        }

        private void OnBedMoved()
        {
            if (_bed == null || _bed.IsDisposed) return;
            Rectangle wa = Screen.FromPoint(new Point((int)Math.Round(_bed.CenterX), (int)Math.Round(_bed.CenterY))).WorkingArea;
            _settings.SavedBedX = (int)Math.Round(_bed.PosX);
            _settings.SavedBedRelX = ComputePropRelX(_bed.PosX, wa, _bed.PropWidth);
            _settings.Save();
        }

        private bool _updatingUmbrellaMenu = false;

        private void ToggleUmbrella(bool show, bool isAutoRain)
        {
            if (show)
            {
                if (_umbrella == null || _umbrella.IsDisposed)
                {
                    Rectangle wa = GetWorkArea();
                    float umbX = wa.Left + (wa.Width - 130f * PhysicsScale) * 0.65f;
                    if (_bed != null && !_bed.IsDisposed && Math.Abs(umbX - _bed.PosX) < 160f * PhysicsScale)
                    {
                        umbX = wa.Left + (wa.Width - 130f * PhysicsScale) * 0.35f;
                    }
                    _umbrella = new UmbrellaProp(umbX, wa, PhysicsScale);
                    _umbrella.IsAutoRain = isAutoRain;
                    _umbrella.UmbrellaClicked += OnUmbrellaClicked;
                    _umbrella.UmbrellaMoved += OnUmbrellaMoved;
                    _umbrella.PropInteracted += EnsurePetOnTopOfProps;
                    if (!_pausedForFullscreen)
                    {
                        _umbrella.Show();
                        EnsurePetOnTopOfProps();
                    }
                }
                else if (!isAutoRain)
                {
                    _umbrella.IsAutoRain = false;
                }
            }
            else
            {
                if (_umbrella != null && !_umbrella.IsDisposed)
                {
                    _umbrella.UmbrellaClicked -= OnUmbrellaClicked;
                    _umbrella.UmbrellaMoved -= OnUmbrellaMoved;
                    _umbrella.PropInteracted -= EnsurePetOnTopOfProps;
                    _umbrella.Close();
                    _umbrella.Dispose();
                }
                _umbrella = null;
                if (_state == PetState.RainShelter && !(_isRaining && _autoWeather))
                {
                    EnterState(PetState.Idle);
                }
            }

            if (_umbrellaMenuItem != null && _umbrellaMenuItem.Checked != show)
            {
                _updatingUmbrellaMenu = true;
                try
                {
                    _umbrellaMenuItem.Checked = show;
                }
                finally
                {
                    _updatingUmbrellaMenu = false;
                }
            }
        }

        private void OnUmbrellaClicked()
        {
            if (_umbrella == null || _umbrella.IsDisposed) return;
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            if (_forcedSleep || _state == PetState.Dragging || _state == PetState.Falling) return;

            ReleaseCarriedToy();
            ReleaseBedOccupancy();
            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }
            if (_perchedWindow != IntPtr.Zero)
            {
                DetachFromWindow(true);
                return;
            }

            _rainShelterTargetX = _umbrella.CenterX;
            SpawnEmotion(_rng.Next(2) == 0 ? ParticleKind.Heart : ParticleKind.IdeaBulb);
            EnterState(PetState.RainShelter);
        }

        private void OnUmbrellaMoved()
        {
            if (_umbrella == null || _umbrella.IsDisposed) return;
            if (_state == PetState.RainShelter)
            {
                _rainShelterTargetX = _umbrella.CenterX;
                _rainShelterArrived = false;
            }
        }

        private void SpawnBalloon(bool isAutonomous)
        {
            if (_balloons.Count >= 4)
            {
                BalloonProp oldest = _balloons[0];
                _balloons.RemoveAt(0);
                oldest.Close();
                oldest.Dispose();
            }

            Color[] palette = new Color[]
            {
                Color.FromArgb(255, 255, 86, 114),
                Color.FromArgb(255, 76, 186, 255),
                Color.FromArgb(255, 255, 212, 68),
                Color.FromArgb(255, 118, 232, 162),
                Color.FromArgb(255, 206, 130, 255)
            };

            Rectangle wa = GetWorkArea();
            float spawnX = Clamp(_posX + _rng.Next(-160, 161), wa.Left + 48, wa.Right - 90);
            float spawnY = isAutonomous ? (wa.Top + 12f) : Math.Max(wa.Top + 40, _posY - 180f * PhysicsScale);
            BalloonProp balloon = new BalloonProp(spawnX, spawnY, palette[_rng.Next(palette.Length)], PhysicsScale);
            balloon.IsAutonomous = isAutonomous;
            balloon.AutonomousBoopsLeft = isAutonomous ? _rng.Next(3, 6) : 0;
            if (isAutonomous)
            {
                balloon.VelY = 25f * PhysicsScale;
            }
            if (!_pausedForFullscreen) balloon.Show();
            _balloons.Add(balloon);
            _balloonNoticeShown = false;
        }

        private void SpawnToy(ToyKind kind, bool isAutonomous)
        {
            if (!isAutonomous)
            {
                MarkUserNightInteraction();
            }
            if (_toys.Count >= 5)
            {
                ToyProp oldest = _toys[0];
                if (ReferenceEquals(oldest, _fetchTarget))
                {
                    ReleaseCarriedToy();
                }
                _toys.RemoveAt(0);
                oldest.ToyThrown -= OnToyThrown;
                oldest.ToyGrabbed -= OnToyGrabbed;
                oldest.Close();
                oldest.Dispose();
            }

            Rectangle wa = GetWorkArea();
            float dir = (_rng.Next(2) == 0) ? -1f : 1f;
            float spawnX = Clamp(_posX + dir * _rng.Next(120, 220), wa.Left + 30, wa.Right - 60);
            float spawnY = isAutonomous
                ? Math.Max(wa.Top + 60, wa.Bottom - 120f * PhysicsScale)
                : Math.Max(wa.Top + 50, wa.Bottom - 220f * PhysicsScale);

            ToyProp toy = new ToyProp(spawnX, spawnY, kind, PhysicsScale);
            toy.IsAutonomous = isAutonomous;
            toy.ToyThrown += OnToyThrown;
            toy.ToyGrabbed += OnToyGrabbed;
            toy.Kick(dir * _rng.Next(100, 185) * PhysicsScale, -165f * PhysicsScale);
            toy.PendingFetch = true;
            if (!_pausedForFullscreen) toy.Show();
            _toys.Add(toy);

            OnToyThrown(toy);
        }

        private void OnToyThrown(ToyProp toy)
        {
            if (_forcedSleep || _pausedForFullscreen || toy == null || toy.IsDisposed) return;

            _sleepingFromAfk = false;
            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }

            if (_perchedWindow != IntPtr.Zero)
            {
                SpawnEmotion(ParticleKind.Exclamation);
                DetachFromWindow(true);
                return;
            }

            if (_state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Eating && _state != PetState.CleaningCrumbs)
            {
                StartFetch(toy);
            }
        }

        private void OnToyGrabbed(ToyProp toy)
        {
            if (ReferenceEquals(_fetchTarget, toy))
            {
                _fetchTarget = null;
                if (_state == PetState.Fetching)
                {
                    SpawnEmotion(ParticleKind.Grumpy);
                    EnterState(PetState.Sit);
                }
            }
        }

        private void StartFetch(ToyProp toy, int selfPlayBounces = 0)
        {
            if (toy == null || toy.IsDisposed) return;
            ReleaseCarriedToy();
            ReleaseBedOccupancy();
            _chaseCursor = false;
            if (_chaseMenuItem != null) _chaseMenuItem.Checked = false;

            _fetchTarget = toy;
            _fetchPhase = FetchPhase.ChasingToy;
            _toySelfPlayBounces = Math.Max(0, selfPlayBounces);
            SpawnEmotion(selfPlayBounces > 0 ? ParticleKind.IdeaBulb : ParticleKind.Exclamation);
            EnterState(PetState.Fetching);
        }

        private void ToggleFoodBowl(bool show, bool saveSettings)
        {
            if (saveSettings)
            {
                _settings.ShowFoodBowl = show;
                _settings.Save();
            }

            if (show)
            {
                if (_foodBowl == null || _foodBowl.IsDisposed)
                {
                    Rectangle wa = GetWorkArea();
                    Rectangle targetWa = (_settings.SavedBowlX != int.MinValue && _settings.SavedBowlRelX < 0f)
                        ? Screen.FromPoint(new Point(_settings.SavedBowlX, wa.Bottom - 20)).WorkingArea
                        : wa;
                    float bowlX = ResolvePropX(_settings.SavedBowlRelX, _settings.SavedBowlX, targetWa, 48, targetWa.Left + 110f);

                    _foodBowl = new FoodBowlProp(bowlX, targetWa, PhysicsScale);
                    _foodBowl.BowlRefilled += OnBowlRefilled;
                    _foodBowl.MouseUp += OnBowlMouseUp;
                    _foodBowl.PropInteracted += EnsurePetOnTopOfProps;
                    _emptyBowlReminderMs = 45000.0;
                    if (!_pausedForFullscreen)
                    {
                        _foodBowl.Show();
                        EnsurePetOnTopOfProps();
                    }
                }
            }
            else
            {
                _isEatingAtBowl = false;
                if (_foodBowl != null && !_foodBowl.IsDisposed)
                {
                    _foodBowl.BowlRefilled -= OnBowlRefilled;
                    _foodBowl.MouseUp -= OnBowlMouseUp;
                    _foodBowl.PropInteracted -= EnsurePetOnTopOfProps;
                    _foodBowl.Close();
                    _foodBowl.Dispose();
                }
                _foodBowl = null;
                if (_state == PetState.Eating || _state == PetState.WaitingForFood)
                {
                    EnterState(PetState.Idle);
                }
            }
        }

        private void OnBowlMouseUp(object sender, MouseEventArgs e)
        {
            if (_foodBowl == null || _foodBowl.IsDisposed) return;
            Rectangle wa = Screen.FromPoint(new Point((int)Math.Round(_foodBowl.CenterX), (int)Math.Round(_foodBowl.CenterY))).WorkingArea;
            _settings.SavedBowlX = (int)Math.Round(_foodBowl.PosX);
            _settings.SavedBowlRelX = ComputePropRelX(_foodBowl.PosX, wa, _foodBowl.PropWidth);
            _settings.Save();
        }

        private void OnBowlRefilled()
        {
            _settings.MealsFed++;
            UserRoutineTracker.RecordLunchActivity(DateTime.Now, _settings);
            _emptyBowlReminderMs = 90000.0;
            _autoHungerTimerMs = _rng.Next(2100000, 2700000); // 35-45 min until next hunger cycle

            if (_forcedSleep) return;
            _sleepingFromAfk = false;
            MarkUserNightInteraction();
            ReleaseCarriedToy();
            if (_state == PetState.Peeking)
            {
                ExitPeekToTaskbar();
            }
            if (_state != PetState.Dragging && _state != PetState.Falling)
            {
                ReleaseBedOccupancy();
                SpawnEmotion(ParticleKind.Exclamation);
                DetachFromWindow(true);
                if (_state != PetState.Falling)
                {
                    EnterState(PetState.Eating);
                }
            }
        }

        private void ToggleWaterBowl(bool show, bool saveSettings)
        {
            if (saveSettings)
            {
                _settings.ShowWaterBowl = show;
                _settings.Save();
            }

            if (show)
            {
                if (_waterBowl == null || _waterBowl.IsDisposed)
                {
                    Rectangle wa = GetWorkArea();
                    Rectangle targetWa = (_settings.SavedWaterBowlX != int.MinValue && _settings.SavedWaterBowlRelX < 0f)
                        ? Screen.FromPoint(new Point(_settings.SavedWaterBowlX, wa.Bottom - 20)).WorkingArea
                        : wa;
                    float bowlX = ResolvePropX(_settings.SavedWaterBowlRelX, _settings.SavedWaterBowlX, targetWa, 48, targetWa.Left + 178f);

                    _waterBowl = new WaterBowlProp(bowlX, targetWa, PhysicsScale);
                    _waterBowl.BowlRefilled += OnWaterBowlRefilled;
                    _waterBowl.MouseUp += OnWaterBowlMouseUp;
                    _waterBowl.PropInteracted += EnsurePetOnTopOfProps;
                    if (!_pausedForFullscreen)
                    {
                        _waterBowl.Show();
                        EnsurePetOnTopOfProps();
                    }
                }
            }
            else
            {
                if (_waterBowl != null && !_waterBowl.IsDisposed)
                {
                    _waterBowl.BowlRefilled -= OnWaterBowlRefilled;
                    _waterBowl.MouseUp -= OnWaterBowlMouseUp;
                    _waterBowl.PropInteracted -= EnsurePetOnTopOfProps;
                    _waterBowl.Close();
                    _waterBowl.Dispose();
                }
                _waterBowl = null;
                if (_state == PetState.Drinking)
                {
                    EnterState(PetState.Idle);
                }
            }
        }

        private void OnWaterBowlMouseUp(object sender, MouseEventArgs e)
        {
            if (_waterBowl == null || _waterBowl.IsDisposed) return;
            Rectangle wa = Screen.FromPoint(new Point((int)Math.Round(_waterBowl.CenterX), (int)Math.Round(_waterBowl.CenterY))).WorkingArea;
            _settings.SavedWaterBowlX = (int)Math.Round(_waterBowl.PosX);
            _settings.SavedWaterBowlRelX = ComputePropRelX(_waterBowl.PosX, wa, _waterBowl.PropWidth);
            _settings.Save();
        }

        private void OnWaterBowlRefilled()
        {
            if (_forcedSleep || _pausedForFullscreen) return;
            if (_needs.HeatExertion >= 0.40f || _state == PetState.Panting || _needs.HotDayMode)
            {
                _sleepingFromAfk = false;
                MarkUserNightInteraction();
                if (_state == PetState.Peeking) ExitPeekToTaskbar();
                if (_state != PetState.Dragging && _state != PetState.Falling)
                {
                    ReleaseCarriedToy();
                    ReleaseBedOccupancy();
                    DetachFromWindow(true);
                    if (_state != PetState.Falling)
                    {
                        EnterState(PetState.Drinking);
                    }
                }
            }
        }

        private TreasureProp SpawnTreasure(TreasureKind kind, float x, float y)
        {
            if (_treasures.Count >= 3)
            {
                TreasureProp oldest = _treasures[0];
                if (ReferenceEquals(oldest, _carriedTreasure))
                {
                    ReleaseCarriedTreasure();
                }
                _treasures.RemoveAt(0);
                if (oldest != null && !oldest.IsDisposed)
                {
                    oldest.PropInteracted -= EnsurePetOnTopOfProps;
                    oldest.Close();
                    oldest.Dispose();
                }
            }

            TreasureProp t = new TreasureProp(kind, x, y, PhysicsScale);
            t.PropInteracted += EnsurePetOnTopOfProps;
            if (!_pausedForFullscreen) t.Show();
            _treasures.Add(t);
            EnsurePetOnTopOfProps();
            return t;
        }

        private void PositionCarriedTreasure()
        {
            if (_carriedTreasure == null || _carriedTreasure.IsDisposed || !_carriedTreasure.IsCarried) return;
            float mouthX = _facingRight ? (_posX + _atlas.ScaledWidth * 0.72f) : (_posX + _atlas.ScaledWidth * 0.28f);
            float mouthY = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.62f;
            _carriedTreasure.PosX = mouthX - _carriedTreasure.PropWidth * 0.5f;
            _carriedTreasure.PosY = mouthY - _carriedTreasure.PropHeight * 0.5f;
            _carriedTreasure.Render(true);
        }

        private void ClearAllToys()
        {
            ReleaseCarriedToy();
            ReleaseCarriedTreasure();

            for (int i = 0; i < _balloons.Count; i++)
            {
                _balloons[i].Close();
                _balloons[i].Dispose();
            }
            _balloons.Clear();

            for (int i = 0; i < _toys.Count; i++)
            {
                _toys[i].ToyThrown -= OnToyThrown;
                _toys[i].ToyGrabbed -= OnToyGrabbed;
                _toys[i].Close();
                _toys[i].Dispose();
            }
            _toys.Clear();

            for (int i = 0; i < _crumbs.Count; i++)
            {
                _crumbs[i].Close();
                _crumbs[i].Dispose();
            }
            _crumbs.Clear();

            for (int i = 0; i < _treasures.Count; i++)
            {
                _treasures[i].PropInteracted -= EnsurePetOnTopOfProps;
                _treasures[i].Close();
                _treasures[i].Dispose();
            }
            _treasures.Clear();

            for (int i = 0; i < _butterflies.Count; i++)
            {
                _butterflies[i].Close();
                _butterflies[i].Dispose();
            }
            _butterflies.Clear();

            for (int i = 0; i < _snowdrifts.Count; i++)
            {
                if (!_snowdrifts[i].IsDisposed) { _snowdrifts[i].Close(); _snowdrifts[i].Dispose(); }
            }
            _snowdrifts.Clear();

            for (int i = 0; i < _puddles.Count; i++)
            {
                if (!_puddles[i].IsDisposed) { _puddles[i].Close(); _puddles[i].Dispose(); }
            }
            _puddles.Clear();

            for (int i = 0; i < _autumnLeaves.Count; i++)
            {
                if (!_autumnLeaves[i].IsDisposed) { _autumnLeaves[i].Close(); _autumnLeaves[i].Dispose(); }
            }
            _autumnLeaves.Clear();

            if (_sunbeam != null && !_sunbeam.IsDisposed)
            {
                _sunbeam.Close();
                _sunbeam.Dispose();
                _sunbeam = null;
            }

            ReleaseTugRope();

            if (_state == PetState.CleaningCrumbs || _state == PetState.Fetching || _state == PetState.ButterflyHunt || _state == PetState.CarryingTreasure || _state == PetState.TugOfWar)
            {
                EnterState(PetState.Idle);
            }
        }

        private void CleanupAutonomousProps()
        {
            for (int i = _toys.Count - 1; i >= 0; i--)
            {
                ToyProp t = _toys[i];
                if (t == null || t.IsDisposed)
                {
                    _toys.RemoveAt(i);
                    continue;
                }
                if (t.IsAutonomous && !t.IsDragging && !t.IsCarried && !t.PendingFetch && !ReferenceEquals(t, _fetchTarget))
                {
                    if (t.UntouchedSeconds >= AutonomousToyIdleDespawnSec)
                    {
                        _toys.RemoveAt(i);
                        t.ToyThrown -= OnToyThrown;
                        t.ToyGrabbed -= OnToyGrabbed;
                        t.Close();
                        t.Dispose();
                    }
                    else if (t.UntouchedSeconds >= AutonomousToyIdleDespawnSec - AutonomousToyFadeOutSec)
                    {
                        float remaining = AutonomousToyIdleDespawnSec - t.UntouchedSeconds;
                        float frac = Clamp(remaining / AutonomousToyFadeOutSec, 0f, 1f);
                        t.Alpha = (byte)Math.Round(255f * frac);
                    }
                    else if (t.Alpha != 255)
                    {
                        t.Alpha = 255;
                    }
                }
                else if (t.Alpha != 255)
                {
                    t.Alpha = 255;
                }
            }

            for (int i = _balloons.Count - 1; i >= 0; i--)
            {
                BalloonProp b = _balloons[i];
                if (b == null || b.IsDisposed)
                {
                    _balloons.RemoveAt(i);
                    continue;
                }
                if (b.IsAutonomous)
                {
                    if (!b.IsFloatingAway && !b.IsDragging && b.UntouchedSeconds >= AutonomousBalloonIdleDespawnSec)
                    {
                        b.IsFloatingAway = true;
                    }
                    if (b.IsFloatingAway && b.IsOffscreenTop())
                    {
                        _balloons.RemoveAt(i);
                        b.Close();
                        b.Dispose();
                    }
                }
            }

            for (int i = _butterflies.Count - 1; i >= 0; i--)
            {
                ButterflyProp bf = _butterflies[i];
                if (bf == null || bf.IsDisposed)
                {
                    _butterflies.RemoveAt(i);
                    continue;
                }
                if (bf.IsFlyingAway && bf.IsOffscreenTop())
                {
                    _butterflies.RemoveAt(i);
                    bf.Close();
                    bf.Dispose();
                }
            }

            for (int i = _treasures.Count - 1; i >= 0; i--)
            {
                TreasureProp tr = _treasures[i];
                if (tr == null || tr.IsDisposed)
                {
                    _treasures.RemoveAt(i);
                    continue;
                }
                if (!tr.IsCarried && !tr.IsDragging)
                {
                    if (tr.UntouchedSeconds >= TreasureProp.MaxIdleSeconds)
                    {
                        _treasures.RemoveAt(i);
                        tr.PropInteracted -= EnsurePetOnTopOfProps;
                        tr.Close();
                        tr.Dispose();
                    }
                    else if (tr.UntouchedSeconds >= TreasureProp.MaxIdleSeconds - 2.0f)
                    {
                        float frac = Clamp((TreasureProp.MaxIdleSeconds - tr.UntouchedSeconds) / 2.0f, 0f, 1f);
                        tr.Alpha = (byte)Math.Round(255f * frac);
                    }
                    else if (tr.Alpha != 255)
                    {
                        tr.Alpha = 255;
                    }
                }
            }
        }

        internal static bool ShouldSpawnFireflyForHour(int hour)
        {
            DayPeriod period = PetNeeds.GetDayPeriod(hour);
            return period == DayPeriod.Evening || period == DayPeriod.Night;
        }

        private void SpawnFirefly(bool isAutonomous)
        {
            SpawnButterfly(isAutonomous, true);
        }

        private void SpawnButterfly(bool isAutonomous, bool isFirefly = false)
        {
            int maxCount = isFirefly ? 3 : 2;
            if (_butterflies.Count >= maxCount)
            {
                ButterflyProp oldest = _butterflies[0];
                _butterflies.RemoveAt(0);
                oldest.Close();
                oldest.Dispose();
            }

            Color[] wingPalette = new Color[]
            {
                Color.FromArgb(255, 255, 162, 52),
                Color.FromArgb(255, 112, 206, 255),
                Color.FromArgb(255, 255, 128, 186),
                Color.FromArgb(255, 255, 224, 86)
            };

            Color propColor = isFirefly
                ? Color.FromArgb(255, 255, 224, 96)
                : wingPalette[_rng.Next(wingPalette.Length)];

            Rectangle wa = GetWorkArea();
            float spawnX = Clamp(_posX + _rng.Next(-180, 181), wa.Left + 48, wa.Right - 64);
            float spawnY = Math.Max(wa.Top + 40, wa.Bottom - 160f * PhysicsScale);
            ButterflyProp bf = new ButterflyProp(spawnX, spawnY, propColor, PhysicsScale, isFirefly);
            if (!_pausedForFullscreen) bf.Show();
            _butterflies.Add(bf);

            if (isFirefly && isAutonomous && _butterflies.Count < 2 && _rng.Next(100) < 45)
            {
                float companionX = Clamp(spawnX + _rng.Next(-120, 121), wa.Left + 48, wa.Right - 64);
                float companionY = Math.Max(wa.Top + 40, spawnY + _rng.Next(-45, 35));
                ButterflyProp companion = new ButterflyProp(companionX, companionY, propColor, PhysicsScale, true);
                if (!_pausedForFullscreen) companion.Show();
                _butterflies.Add(companion);
            }

            EnsurePetOnTopOfProps();

            if (!_forcedSleep && !_pausedForFullscreen && _perchedWindow == IntPtr.Zero &&
                _state != PetState.Dragging && _state != PetState.Falling && _state != PetState.Eating)
            {
                ReleaseBedOccupancy();
                SpawnEmotion(isFirefly ? ParticleKind.HappyStar : ParticleKind.Exclamation);
                EnterState(PetState.ButterflyHunt);
            }
        }

        private void SpawnSunbeam()
        {
            if (_sunbeam != null && !_sunbeam.IsDisposed)
            {
                _sunbeam.Close();
                _sunbeam.Dispose();
                _sunbeam = null;
            }
            Rectangle wa = GetWorkArea();
            float x = wa.Left + 60f + (float)_rng.NextDouble() * Math.Max(100f, wa.Width - 220f);
            _sunbeam = new SunbeamProp(x, wa, PhysicsScale);
            if (!_pausedForFullscreen) _sunbeam.Show();
            EnsurePetOnTopOfProps();
        }

        private void UpdateProps(float dt)
        {
            float pScale = PhysicsScale;
            Rectangle wa = GetWorkArea();
            float groundY = GetGroundY(wa);

            float windDrift = GetCurrentWindDriftPxPerSec();
            for (int i = 0; i < _balloons.Count; i++)
            {
                _balloons[i].StepPhysics(dt, pScale, windDrift);
            }
            for (int i = 0; i < _toys.Count; i++)
            {
                _toys[i].StepPhysics(dt, pScale);
            }
            for (int i = 0; i < _crumbs.Count; i++)
            {
                _crumbs[i].StepPhysics(dt, pScale);
            }
            for (int i = 0; i < _treasures.Count; i++)
            {
                _treasures[i].StepPhysics(dt, pScale);
            }
            for (int i = 0; i < _butterflies.Count; i++)
            {
                _butterflies[i].StepPhysics(dt, pScale, groundY + _atlas.ScaledHeight);
            }
            if (_sunbeam != null && !_sunbeam.IsDisposed)
            {
                if (!_sunbeam.StepFade(dt))
                {
                    _sunbeam.Close();
                    _sunbeam.Dispose();
                    _sunbeam = null;
                }
            }
        }

        private bool IsActivelyRunningOnGround()
        {
            if (_state == PetState.Run || _state == PetState.Fetching || _state == PetState.Zoomies)
            {
                return true;
            }
            if (_state == PetState.ButterflyHunt && _posY >= GetGroundY(GetWorkArea()) - 4f)
            {
                return true;
            }
            if (_state == PetState.LaserChase && _laserPhase == LaserPhase.Chasing && Math.Abs(_velX) > 40f * PhysicsScale)
            {
                return true;
            }
            if (_state == PetState.Greeting && !_greetingArrived)
            {
                return true;
            }
            if (_state == PetState.GoingToBed && _forcedSleep)
            {
                return true;
            }
            if (_state == PetState.Eating && _foodBowl != null && !_foodBowl.IsDisposed)
            {
                float dist = Math.Abs(_foodBowl.CenterX - (_posX + _atlas.ScaledWidth * 0.5f));
                return dist > _atlas.ScaledWidth * 0.36f;
            }
            if (_state == PetState.Drinking && !_drinkingArrived)
            {
                return true;
            }
            if (_state == PetState.CarryingTreasure || (_state == PetState.Sniffing && !_sniffingArrived))
            {
                return true;
            }
            return false;
        }

        private void UpdateParticles(float dt, double dtMs)
        {
            if (_state == PetState.Sleep && _sleepCircleTimerMs <= 0)
            {
                _sleepZzzTimerMs -= dtMs;
                if (_sleepZzzTimerMs <= 0)
                {
                    _sleepZzzTimerMs = 980.0;
                    SpawnZzz();
                }

                _sleepBubbleTimerMs -= dtMs;
                if (_sleepBubbleTimerMs <= 0)
                {
                    bool willPop = (_rng.Next(100) < 40);
                    SpawnSleepBubble(willPop);
                    _sleepBubbleTimerMs = willPop ? _rng.Next(2900, 3900) : _rng.Next(2700, 3500);
                }

                _sleepDreamTimerMs -= dtMs;
                if (_sleepDreamTimerMs <= 0)
                {
                    _sleepDreamTimerMs = _rng.Next(6500, 11500);
                    SpawnDreamBubble();
                    _sleepTwitchTimerMs = 360.0;
                }

                if (!_forcedSleep)
                {
                    _snoreSoundTimerMs -= dtMs;
                    if (_snoreSoundTimerMs <= 0)
                    {
                        _snoreSoundTimerMs = _rng.Next(2500, 3900);
                        SpawnSnoutPuff(false);
                    }
                }
            }
            else if (_state != PetState.Sleep)
            {
                if (_state == PetState.Play)
                {
                    _playMusicTimerMs -= dtMs;
                    if (_playMusicTimerMs <= 0)
                    {
                        _playMusicTimerMs = 1500.0;
                        SpawnEmotion(ParticleKind.MusicNote);
                    }
                }
                else if (_state == PetState.Panting)
                {
                    _pantBreathTimerMs -= dtMs;
                    if (_pantBreathTimerMs <= 0)
                    {
                        _pantBreathTimerMs = 520.0;
                        SpawnSnoutPuff(false);
                    }

                    _pantSweatTimerMs -= dtMs;
                    if (_pantSweatTimerMs <= 0)
                    {
                        _pantSweatTimerMs = _rng.Next(850, 1300);
                        SpawnSweatDrop();
                    }
                }

                if (IsActivelyRunningOnGround())
                {
                    _runDustTimerMs -= dtMs;
                    if (_runDustTimerMs <= 0)
                    {
                        _runDustTimerMs = (_state == PetState.Zoomies) ? _rng.Next(75, 115) : _rng.Next(125, 185);
                        SpawnRunDust();
                    }

                    if (_state == PetState.Run || _state == PetState.Zoomies)
                    {
                        _pawPrintTimerMs -= dtMs;
                        if (_pawPrintTimerMs <= 0)
                        {
                            _pawPrintTimerMs = (_state == PetState.Zoomies) ? 115.0 : 175.0;
                            SpawnPawPrint();
                        }
                    }
                }

                // Brachycephalic snorting / snuffling during curious or active sniffing moments
                bool canSnort = (_state == PetState.Walk || _state == PetState.CuriousCursor || _state == PetState.Eating || _state == PetState.CleaningCrumbs || _state == PetState.WaitingForFood);
                if (canSnort && !_forcedSleep)
                {
                    _snortTimerMs -= dtMs;
                    if (_snortTimerMs <= 0)
                    {
                        _snortTimerMs = _rng.Next(6500, 13500);
                        SpawnSnoutPuff(true);
                    }
                }
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                FloatingParticle p = _particles[i];
                p.AgeMs += (float)dtMs;
                if (p.AgeMs >= p.LifetimeMs)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                if (p.Kind == ParticleKind.SleepBubble)
                {
                    if (_state != PetState.Sleep)
                    {
                        _particles.RemoveAt(i);
                        continue;
                    }
                    p.X = p.OrbitCenterX + (_facingRight ? 1f : -1f) * (float)Math.Sin(p.AgeMs * 0.003) * 1.5f * p.Scale;
                    p.Y = p.OrbitCenterY - (float)Math.Sin(p.AgeMs * 0.0025) * 1.5f * p.Scale;
                    continue;
                }

                if (p.Kind == ParticleKind.ThoughtBubble)
                {
                    PositionThoughtBubble(p);
                    continue;
                }

                if (p.Kind == ParticleKind.DizzyStar)
                {
                    p.Phase += p.OrbitSpeed * dt;
                    p.X = p.OrbitCenterX + (float)Math.Cos(p.Phase) * p.OrbitRadiusX;
                    p.Y = p.OrbitCenterY + (float)Math.Sin(p.Phase) * p.OrbitRadiusY;
                    continue;
                }

                if (p.Gravity != 0f)
                {
                    p.VelY += p.Gravity * dt;
                }
                if (p.Drag > 0f)
                {
                    float damp = (float)Math.Exp(-p.Drag * dt);
                    p.VelX *= damp;
                    p.VelY *= damp;
                }

                p.X += p.VelX * dt;
                p.Y += p.VelY * dt;
                if (p.Kind == ParticleKind.Zzz || p.Kind == ParticleKind.MusicNote)
                {
                    p.X += (float)Math.Sin(p.AgeMs * 0.005) * 14f * dt;
                }
            }
        }

        private void ConsumeAutonomousBalloonBoop(BalloonProp balloon)
        {
            if (balloon == null || !balloon.IsAutonomous) return;
            balloon.AutonomousBoopsLeft--;
            if (balloon.AutonomousBoopsLeft <= 0)
            {
                balloon.IsFloatingAway = true;
            }
        }

        private void CheckToyCollision()
        {
            if (_toys.Count == 0 || _toyKickCooldownMs > 0 || _perchedWindow != IntPtr.Zero) return;
            if (_state != PetState.Walk && _state != PetState.Run && _state != PetState.Play) return;

            float pScale = PhysicsScale;
            float petCenterX = _posX + _atlas.ScaledWidth * 0.5f;
            float petFeetY = _posY + _atlas.ScaledHeight;

            for (int i = 0; i < _toys.Count; i++)
            {
                ToyProp toy = _toys[i];
                if (toy.IsDragging || toy.IsCarried || toy.PendingFetch) continue;

                float dx = Math.Abs(toy.CenterX - petCenterX);
                float dy = Math.Abs((toy.PosY + toy.PropHeight) - petFeetY);
                if (dx < 34f * pScale && dy < 32f * pScale)
                {
                    float kickDir = _facingRight ? 1f : -1f;
                    toy.Kick(kickDir * _rng.Next(95, 165) * pScale, -_rng.Next(120, 180) * pScale);
                    _toyKickCooldownMs = 1400.0;
                    SpawnEmotion(ParticleKind.MusicNote);
                    SpawnSparks(4, _facingRight ? 0.78f : 0.22f, 0.75f);
                    break;
                }
            }
        }

        private void CheckMidAirBalloonBoop()
        {
            if (_balloons.Count == 0 || _balloonBoopCooldownMs > 0) return;

            float pScale = PhysicsScale;
            float headX = _posX + _atlas.ScaledWidth * 0.5f;
            float headY = _posY + _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.25f;

            for (int i = 0; i < _balloons.Count; i++)
            {
                BalloonProp b = _balloons[i];
                if (b.IsDragging || b.IsFloatingAway) continue;

                float dx = b.CenterX - headX;
                float dy = b.CenterY - headY;
                float hitDist = 42f * pScale;
                if (dx * dx + dy * dy <= hitDist * hitDist)
                {
                    b.BoopUp(dx * 3.2f + _rng.Next(-70, 71) * pScale, -300f * pScale);
                    ConsumeAutonomousBalloonBoop(b);
                    _balloonBoopCooldownMs = 550.0;
                    SpawnHearts(1);
                    SpawnSparks(5, 0.52f, 0.22f);
                    break;
                }
            }
        }
    }
}
