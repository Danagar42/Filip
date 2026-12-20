using System;
using System.Drawing;
using System.Windows.Forms;

namespace FrenchiePet
{
    internal sealed partial class PetForm
    {
        private void AdvanceAnimation(double dtMs)
        {
            if (_state == PetState.Jump || _state == PetState.Dragging || _state == PetState.Falling ||
                (_state == PetState.LaserChase && _laserPhase == LaserPhase.Pouncing))
            {
                return;
            }

            AnimationClipDef clip = _manifest.GetClip(GetCurrentClipKey());
            int frameCount = Math.Min(SpriteAtlas.Cols, Math.Max(1, clip.Frames));
            double frameDuration = clip.GetFrameDurationMs(_frameIndex);
            _frameTimerMs += dtMs;
            if (_frameTimerMs >= frameDuration)
            {
                _frameTimerMs -= frameDuration;
                if (!clip.Loop && _frameIndex >= frameCount - 1)
                {
                    if (_state == PetState.Stretch || _state == PetState.Yawn)
                    {
                        PickNextState();
                    }
                    else
                    {
                        _frameIndex = frameCount - 1;
                        _frameTimerMs = 0;
                    }
                    return;
                }
                _frameIndex = (_frameIndex + 1) % frameCount;
            }
        }

        private string GetCurrentClipKey()
        {
            switch (_state)
            {
                case PetState.Idle: return "Idle";
                case PetState.Peeking: return "Peeking";
                case PetState.Walk: return "Walk";
                case PetState.Run: return "Run";
                case PetState.Sit: return "Sit";
                case PetState.Sleep:
                    if (_sleepCircleTimerMs > 0) return "SleepCircling";
                    return _isSleepingInBed ? "Sleep" : "SleepFloor";
                case PetState.Jump: return "Jump";
                case PetState.Zoomies: return "Zoomies";
                case PetState.ButterflyHunt:
                    if (_posY < GetGroundY(GetWorkArea()) - 4f) return "Jump";
                    for (int i = 0; i < _butterflies.Count; i++)
                    {
                        if (_butterflies[i] != null && !_butterflies[i].IsDisposed && !_butterflies[i].IsFlyingAway && _butterflies[i].IsFirefly)
                        {
                            return "Walk";
                        }
                    }
                    return "ButterflyHunt";
                case PetState.Dragging: return "Dragging";
                case PetState.Falling: return "Falling";
                case PetState.Play: return "Play";
                case PetState.Stretch: return "Stretch";
                case PetState.Dizzy: return "Dizzy";
                case PetState.Panting: return "Panting";
                case PetState.GoingToBed:
                    return _forcedSleep ? "GoingToBedRun" : "GoingToBedWalk";
                case PetState.Fetching:
                    return (_fetchPhase == FetchPhase.ChasingToy) ? "FetchingChase" : "FetchingReturn";
                case PetState.WaitingForFood:
                    if (_foodBowl != null && !_foodBowl.IsDisposed)
                    {
                        float dist = Math.Abs(_foodBowl.CenterX - (_posX + _atlas.ScaledWidth * 0.5f));
                        return (dist > _atlas.ScaledWidth * 0.44f) ? "WaitingForFoodWalk" : "WaitingForFoodSit";
                    }
                    return "WaitingForFoodSit";
                case PetState.CuriousCursor:
                    return _curiousArrived ? "CuriousArrived" : "CuriousApproach";
                case PetState.Greeting:
                    return _greetingArrived ? "GreetingArrived" : "GreetingApproach";
                case PetState.LaserChase:
                    if (_laserPhase == LaserPhase.Pouncing) return "LaserPounce";
                    if (_laserPhase == LaserPhase.Missed) return "LaserMiss";
                    return "LaserChase";
                case PetState.Eating:
                    if (_foodBowl != null && !_foodBowl.IsDisposed)
                    {
                        float dist = Math.Abs(_foodBowl.CenterX - (_posX + _atlas.ScaledWidth * 0.5f));
                        return (dist > _atlas.ScaledWidth * 0.36f) ? "EatingApproach" : "EatingBite";
                    }
                    return "EatingBite";
                case PetState.CleaningCrumbs:
                    return (_eatBiteTimerMs < 290.0) ? "CleaningCrumbsBite" : "CleaningCrumbsWalk";
                case PetState.RainShelter:
                    return _rainShelterArrived ? "Sit" : "Walk";
                case PetState.TypingRest:
                    return _typingRestArrived ? "SleepFloor" : "Walk";
                case PetState.Digging:
                    return "Digging";
                case PetState.Drinking:
                    return _drinkingArrived ? "LickGround" : "EatingApproach";
                case PetState.CarryingTreasure:
                    return "FetchingReturn";
                case PetState.Sniffing:
                    return _sniffingArrived ? "Sniffing" : "Run";
                case PetState.TugOfWar:
                    if (_tugPhase == TugPhase.ApproachingCursor) return "FetchingReturn";
                    if (_tugPhase == TugPhase.Inviting) return "Play";
                    if (_tugPhase == TugPhase.Tugging) return "Digging";
                    return (_posY < GetGroundY(GetWorkArea()) - 4f) ? "Jump" : "Play";
                case PetState.WindowHideSeek:
                    return "Peeking";
                case PetState.Yawn:
                    return "Yawn";
                case PetState.EarScratch:
                    return "EarScratch";
                case PetState.BellyRoll:
                    return "BellyRoll";
                default:
                    return "Idle";
            }
        }

        private int GetAnimationRow()
        {
            return _manifest.GetClip(GetCurrentClipKey()).Row;
        }

        private void SpawnHearts(int count)
        {
            float pScale = PhysicsScale;
            for (int i = 0; i < count; i++)
            {
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.Heart;
                p.X = _atlas.ScaledWidth * 0.35f + (float)_rng.NextDouble() * (_atlas.ScaledWidth * 0.35f);
                p.Y = _atlas.TopPadding + 4f - i * 4f;
                p.VelX = (float)(_rng.Next(-22, 23)) * pScale;
                p.VelY = -(24f + _rng.Next(0, 14)) * pScale;
                p.AgeMs = 0f;
                p.LifetimeMs = 950f + _rng.Next(0, 300);
                p.Scale = pScale;
                _particles.Add(p);
            }
        }

        private void SpawnEmotion(ParticleKind kind)
        {
            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = kind;
            p.X = _facingRight ? (_atlas.ScaledWidth * 0.54f) : (_atlas.ScaledWidth * 0.24f);
            p.Y = _atlas.TopPadding - 4f;
            p.VelX = (kind == ParticleKind.MusicNote) ? ((_facingRight ? 12f : -12f) * pScale) : 0f;
            if (kind == ParticleKind.SadDrop)
            {
                p.VelY = 10f * pScale;
            }
            else if (kind == ParticleKind.Exclamation || kind == ParticleKind.Question || kind == ParticleKind.Grumpy || kind == ParticleKind.IdeaBulb)
            {
                p.VelY = -14f * pScale;
            }
            else
            {
                p.VelY = -20f * pScale;
            }
            p.AgeMs = 0f;
            p.LifetimeMs = (kind == ParticleKind.BoneIcon || kind == ParticleKind.MeatIcon || kind == ParticleKind.IdeaBulb) ? 1550f : 1150f;
            p.Scale = pScale;
            _particles.Add(p);
        }

        private void SpawnPeekEmotion(ParticleKind kind)
        {
            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = kind;
            p.X = _peekFromLeft ? (_atlas.ScaledWidth * 0.24f) : (_atlas.ScaledWidth * 0.56f);
            p.Y = _atlas.TopPadding - 4f;
            p.VelX = 0f;
            p.VelY = -12f * pScale;
            p.AgeMs = 0f;
            p.LifetimeMs = 1350f;
            p.Scale = pScale;
            _particles.Add(p);
        }

        private void SpawnZzz()
        {
            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = ParticleKind.Zzz;
            p.X = _facingRight ? (_atlas.ScaledWidth * 0.62f) : (_atlas.ScaledWidth * 0.22f);
            p.Y = _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.22f;
            p.VelX = (_facingRight ? 10f : -10f) * pScale;
            p.VelY = -18f * pScale;
            p.AgeMs = 0f;
            p.LifetimeMs = 1750f;
            p.Scale = pScale * 0.9f;
            _particles.Add(p);
        }

        private void ClearParticlesOfKind(ParticleKind kind)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                if (_particles[i].Kind == kind)
                {
                    _particles.RemoveAt(i);
                }
            }
        }

        private bool HasParticleOfKind(ParticleKind kind)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                if (_particles[i].Kind == kind)
                {
                    return true;
                }
            }
            return false;
        }

        private void PositionThoughtBubble(FloatingParticle p)
        {
            float pScale = PhysicsScale;
            int bpx = Math.Max(2, (int)Math.Round(1.8f * pScale));
            float bubbleW = 15 * bpx;
            float desiredX = _facingRight
                ? (_atlas.ScaledWidth * 0.56f)
                : (_atlas.ScaledWidth * 0.44f - bubbleW);
            p.FacingRight = _facingRight;
            p.X = Clamp(desiredX, 2f, Math.Max(2f, _atlas.ScaledWidth - bubbleW - 2f));
            p.Y = Math.Max(1f, 2f * pScale + (float)Math.Sin(p.AgeMs * 0.0045) * 1.8f * pScale);
        }

        private void SpawnThoughtBubble(PetDesire desire)
        {
            ClearParticlesOfKind(ParticleKind.ThoughtBubble);
            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = ParticleKind.ThoughtBubble;
            p.Phase = (float)(int)desire;
            p.AgeMs = 0f;
            p.LifetimeMs = 4200f;
            p.Scale = pScale;
            PositionThoughtBubble(p);
            _particles.Add(p);
            _activeThoughtDesire = desire;
        }

        private void SpawnSleepBubble(bool willPop)
        {
            // Keep at most one nose bubble at a time
            ClearParticlesOfKind(ParticleKind.SleepBubble);

            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = ParticleKind.SleepBubble;
            p.OrbitCenterX = _facingRight ? (_atlas.ScaledWidth * 0.72f) : (_atlas.ScaledWidth * 0.22f);
            p.OrbitCenterY = _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.64f;
            p.X = p.OrbitCenterX;
            p.Y = p.OrbitCenterY;
            p.Phase = willPop ? 1f : 0f;
            p.AgeMs = 0f;
            p.LifetimeMs = willPop ? (2300f + _rng.Next(0, 450)) : (2600f + _rng.Next(0, 500));
            p.Scale = pScale * 0.92f;
            _particles.Add(p);
        }

        private void SpawnRunDust()
        {
            float pScale = PhysicsScale;
            int count = _rng.Next(1, 3);
            for (int i = 0; i < count; i++)
            {
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.Dust;
                float backX = _facingRight ? (_atlas.ScaledWidth * 0.18f) : (_atlas.ScaledWidth * 0.74f);
                p.X = backX + (float)(_rng.Next(-6, 7)) * pScale;
                p.Y = _atlas.TopPadding + _atlas.SpriteBodyHeight - (8f + _rng.Next(0, 5)) * pScale;
                p.VelX = (_facingRight ? -1f : 1f) * (24f + _rng.Next(0, 22)) * pScale;
                p.VelY = -(14f + _rng.Next(0, 14)) * pScale;
                p.Drag = 3.2f;
                p.AgeMs = 0f;
                p.LifetimeMs = 360f + _rng.Next(0, 160);
                p.Scale = pScale * (0.78f + (float)_rng.NextDouble() * 0.28f);
                _particles.Add(p);
            }
        }

        private void SpawnLandingDust(float impactStrength)
        {
            float pScale = PhysicsScale;
            float strength = Clamp(impactStrength, 0.7f, 1.8f);
            int count = strength > 1.25f ? 6 : 4;
            float footY = _atlas.TopPadding + _atlas.SpriteBodyHeight - 7f * pScale;

            for (int i = 0; i < count; i++)
            {
                bool rightSide = (i % 2 == 0);
                float dir = rightSide ? 1f : -1f;
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.Dust;
                p.X = _atlas.ScaledWidth * (rightSide ? 0.54f : 0.36f) + dir * _rng.Next(0, 8) * pScale;
                p.Y = footY + (float)(_rng.Next(-3, 3)) * pScale;
                p.VelX = dir * (38f + _rng.Next(0, 34)) * strength * pScale;
                p.VelY = -(18f + _rng.Next(0, 22)) * strength * pScale;
                p.Drag = 4.2f;
                p.AgeMs = 0f;
                p.LifetimeMs = 420f + _rng.Next(0, 180);
                p.Scale = pScale * (0.85f + (float)_rng.NextDouble() * 0.30f);
                _particles.Add(p);
            }
        }

        private void SpawnDizzyStars(float durationMs)
        {
            ClearParticlesOfKind(ParticleKind.DizzyStar);

            float pScale = PhysicsScale;
            float cx = _facingRight ? (_atlas.ScaledWidth * 0.56f) : (_atlas.ScaledWidth * 0.44f);
            float cy = _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.08f;
            float rx = _atlas.ScaledWidth * 0.25f;
            float ry = 6.5f * pScale;

            for (int i = 0; i < 3; i++)
            {
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.DizzyStar;
                p.OrbitCenterX = cx;
                p.OrbitCenterY = cy;
                p.OrbitRadiusX = rx;
                p.OrbitRadiusY = ry;
                p.OrbitSpeed = 4.6f;
                p.Phase = (float)(i * (Math.PI * 2.0 / 3.0));
                p.X = cx + (float)Math.Cos(p.Phase) * rx;
                p.Y = cy + (float)Math.Sin(p.Phase) * ry;
                p.AgeMs = 0f;
                p.LifetimeMs = durationMs;
                p.Scale = pScale * 0.92f;
                _particles.Add(p);
            }
        }

        private void SpawnRainDrops(int count)
        {
            float pScale = PhysicsScale;
            float windDrift = GetCurrentWindDriftPxPerSec();
            for (int i = 0; i < count; i++)
            {
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.RainDrop;
                p.X = _atlas.ScaledWidth * (0.15f + (float)_rng.NextDouble() * 0.70f);
                p.Y = _atlas.TopPadding * 0.35f + (float)_rng.Next(-6, 6) * pScale;
                p.VelX = -18f * pScale + windDrift;
                p.VelY = (70f + _rng.Next(0, 35)) * pScale;
                p.Gravity = 240f * pScale;
                p.AgeMs = 0f;
                p.LifetimeMs = 560f + _rng.Next(0, 180);
                p.Scale = pScale * 0.9f;
                _particles.Add(p);
            }
        }

        private void SpawnSnowflakes(int count, bool burstFromBody)
        {
            float pScale = PhysicsScale;
            for (int i = 0; i < count; i++)
            {
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.Snowflake;
                p.Phase = (float)(_rng.NextDouble() * Math.PI * 2.0);
                if (burstFromBody)
                {
                    double angle = _rng.NextDouble() * Math.PI * 2.0;
                    float speed = (38f + _rng.Next(0, 44)) * pScale;
                    p.X = _atlas.ScaledWidth * (0.28f + (float)_rng.NextDouble() * 0.44f);
                    p.Y = _atlas.TopPadding + _atlas.SpriteBodyHeight * (0.22f + (float)_rng.NextDouble() * 0.45f);
                    p.VelX = (float)Math.Cos(angle) * speed;
                    p.VelY = (float)Math.Sin(angle) * speed - 18f * pScale;
                    p.Gravity = 65f * pScale;
                    p.Drag = 2.0f;
                    p.LifetimeMs = 520f + _rng.Next(0, 240);
                }
                else
                {
                    p.X = _atlas.ScaledWidth * (-0.05f + (float)_rng.NextDouble() * 1.10f);
                    p.Y = _atlas.TopPadding * 0.15f + (float)_rng.Next(-8, 6) * pScale;
                    p.VelX = (float)_rng.Next(-10, 11) * pScale + GetCurrentWindDriftPxPerSec() * 0.6f;
                    p.VelY = (24f + _rng.Next(0, 18)) * pScale;
                    p.Gravity = 6f * pScale;
                    p.LifetimeMs = 1550f + _rng.Next(0, 550);
                }
                p.Scale = pScale * (0.85f + (float)_rng.NextDouble() * 0.30f);
                p.AgeMs = 0f;
                _particles.Add(p);
            }
        }

        private void SpawnWaterSplashes(int count)
        {
            float pScale = PhysicsScale;
            float snoutX = _facingRight ? (_atlas.ScaledWidth * 0.72f) : (_atlas.ScaledWidth * 0.22f);
            float snoutY = _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.76f;
            for (int i = 0; i < count; i++)
            {
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.WaterSplash;
                p.X = snoutX + (float)_rng.Next(-4, 5) * pScale;
                p.Y = snoutY + (float)_rng.Next(-3, 3) * pScale;
                float dir = (_rng.Next(2) == 0 ? 1f : -1f);
                p.VelX = dir * (22f + _rng.Next(0, 32)) * pScale;
                p.VelY = -(36f + _rng.Next(0, 34)) * pScale;
                p.Gravity = 195f * pScale;
                p.Drag = 1.4f;
                p.AgeMs = 0f;
                p.LifetimeMs = 380f + _rng.Next(0, 160);
                p.Scale = pScale * (0.85f + (float)_rng.NextDouble() * 0.28f);
                _particles.Add(p);
            }
        }

        private void SpawnSweatDrop()
        {
            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = ParticleKind.SweatDrop;
            p.X = _facingRight ? (_atlas.ScaledWidth * 0.42f) : (_atlas.ScaledWidth * 0.50f);
            p.Y = _atlas.TopPadding + _atlas.SpriteBodyHeight * 0.20f;
            p.VelX = (_facingRight ? -1f : 1f) * (16f + _rng.Next(0, 14)) * pScale;
            p.VelY = -(24f + _rng.Next(0, 14)) * pScale;
            p.Gravity = 165f * pScale;
            p.AgeMs = 0f;
            p.LifetimeMs = 820f + _rng.Next(0, 200);
            p.Scale = pScale * 0.92f;
            _particles.Add(p);
        }

        private void SpawnSparks(int count, float relX, float relY)
        {
            float pScale = PhysicsScale;
            float originX = _atlas.ScaledWidth * relX;
            float originY = _atlas.TopPadding + _atlas.SpriteBodyHeight * relY;

            for (int i = 0; i < count; i++)
            {
                double angle = (_rng.NextDouble() * Math.PI * 2.0);
                float speed = (48f + _rng.Next(0, 54)) * pScale;
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.Spark;
                p.X = originX + (float)(_rng.Next(-5, 6)) * pScale;
                p.Y = originY + (float)(_rng.Next(-5, 6)) * pScale;
                p.VelX = (float)Math.Cos(angle) * speed;
                p.VelY = (float)Math.Sin(angle) * speed - 22f * pScale;
                p.Gravity = 140f * pScale;
                p.Drag = 2.4f;
                p.AgeMs = 0f;
                p.LifetimeMs = 420f + _rng.Next(0, 220);
                p.Scale = pScale * (0.85f + (float)_rng.NextDouble() * 0.30f);
                _particles.Add(p);
            }
        }

        private void SetSquash(float sx, float sy)
        {
            _squashX = sx;
            _squashY = sy;
        }

        private void UpdateSquashAndSleepTwitch(float dt, double dtMs)
        {
            float recover = Math.Min(1f, 11.5f * dt);
            _squashX += (1.0f - _squashX) * recover;
            _squashY += (1.0f - _squashY) * recover;
            if (Math.Abs(_squashX - 1.0f) < 0.005f) _squashX = 1.0f;
            if (Math.Abs(_squashY - 1.0f) < 0.005f) _squashY = 1.0f;

            if (_state == PetState.Sleep && _sleepCircleTimerMs <= 0 && !_forcedSleep)
            {
                if (_sleepTwitchTimerMs > 0)
                {
                    _sleepTwitchTimerMs -= dtMs;
                    float wave = (float)Math.Sin(_sleepTwitchTimerMs * 0.045);
                    _squashX = 1.0f + 0.035f * wave;
                    _squashY = 1.0f - 0.035f * wave;
                }
            }
            else
            {
                _sleepTwitchTimerMs = 0;
            }
        }

        private void SpawnPawPrint()
        {
            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = ParticleKind.PawPrint;
            p.X = _facingRight ? (_atlas.ScaledWidth * 0.22f) : (_atlas.ScaledWidth * 0.72f);
            p.Y = _atlas.TopPadding + _atlas.SpriteBodyHeight - 6f * pScale;
            p.VelX = (_facingRight ? -18f : 18f) * pScale;
            p.VelY = 0f;
            p.AgeMs = 0f;
            p.LifetimeMs = 850f;
            p.Scale = pScale;
            _particles.Add(p);
        }

        private void SpawnDreamBubble()
        {
            ClearParticlesOfKind(ParticleKind.DreamBubble);
            float pScale = PhysicsScale;
            FloatingParticle p = new FloatingParticle();
            p.Kind = ParticleKind.DreamBubble;
            p.X = _facingRight ? (_atlas.ScaledWidth * 0.56f) : (_atlas.ScaledWidth * 0.16f);
            p.Y = _atlas.TopPadding - 2f;
            p.VelX = 0f;
            p.VelY = -6f * pScale;
            p.Phase = _rng.Next(0, 3); // 0=bone, 1=ball, 2=butterfly
            p.AgeMs = 0f;
            p.LifetimeMs = 2400f;
            p.Scale = pScale;
            _particles.Add(p);
        }

        private void SpawnSnoutPuff(bool isSnort)
        {
            float pScale = PhysicsScale;
            int count = isSnort ? 2 : 1;
            float snoutX = _facingRight ? (_atlas.ScaledWidth * 0.74f) : (_atlas.ScaledWidth * 0.20f);
            float snoutY = _atlas.TopPadding + _atlas.SpriteBodyHeight * (_state == PetState.Sleep ? 0.65f : 0.44f);
            float dir = _facingRight ? 1f : -1f;

            for (int i = 0; i < count; i++)
            {
                FloatingParticle p = new FloatingParticle();
                p.Kind = ParticleKind.BreathPuff;
                p.X = snoutX + dir * (i * 4f * pScale);
                p.Y = snoutY + (float)(_rng.Next(-2, 3)) * pScale;
                p.VelX = dir * ((isSnort ? 34f : 22f) + _rng.Next(0, 14)) * pScale;
                p.VelY = -(10f + _rng.Next(0, 10)) * pScale;
                p.Drag = 2.6f;
                p.AgeMs = 0f;
                p.LifetimeMs = isSnort ? (420f + _rng.Next(0, 140)) : (560f + _rng.Next(0, 180));
                p.Scale = pScale * (isSnort ? 0.82f : 0.92f);
                _particles.Add(p);
            }
        }

        private float ComputeContactShadowScale()
        {
            if (_isSleepingInBed || (_state == PetState.Sleep && _atlas.HasBuiltInSleepBed))
            {
                return 0f;
            }

            if (_state == PetState.Jump && _jumpWindupMs > 0)
            {
                return 1.0f;
            }

            if (_state == PetState.Jump || _state == PetState.Falling || _state == PetState.Dragging)
            {
                float refGroundY = (_perchedWindow != IntPtr.Zero)
                    ? (_perchedRect.Top - _atlas.ScaledHeight)
                    : GetGroundY(GetWorkArea());
                float altitude = Math.Max(0f, refGroundY - _posY);
                float norm = Clamp(altitude / (160f * PhysicsScale), 0f, 1f);
                return 1.0f - 0.62f * norm;
            }

            return 1.0f;
        }

        internal static byte ComputePetRenderAlpha(bool altPassThrough, bool forcedSleep, bool isSleeping, bool nightVisualMode)
        {
            if (altPassThrough) return 110;
            if (forcedSleep && isSleeping) return 195;
            if (nightVisualMode) return isSleeping ? (byte)215 : (byte)228;
            return 255;
        }

        private void RenderCurrentFrame(bool force)
        {
            if (!IsHandleCreated || !Visible) return;

            int x = (int)Math.Round(_posX);
            int y = (int)Math.Round(_posY);
            int row = GetAnimationRow();

            if (_state == PetState.Peeking)
            {
                float t = Clamp(_peekProgress, 0f, 1f);
                float eased = t * t * (3f - 2f * t);
                float visibleFrac = 0.02f + 0.56f * eased;
                if (_atlas.RenderPeekFrame(Handle, row, _frameIndex, _peekFromLeft, visibleFrac, x, y, _particles))
                {
                    _lastRenderedHBitmap = IntPtr.Zero;
                    _lastRenderedX = x;
                    _lastRenderedY = y;
                }
                return;
            }

            if (_state == PetState.WindowHideSeek)
            {
                float t = Clamp(_hideProgress, 0f, 1f);
                float eased = t * t * (3f - 2f * t);
                float wiggle = (_hidePhase == HideSeekPhase.Hiding)
                    ? (float)Math.Sin(_hideHoldTimerMs * 0.005) * 0.03f
                    : 0f;
                float visibleFrac = Clamp(0.02f + 0.54f * eased + wiggle, 0.02f, 0.62f);
                if (_atlas.RenderPeekFrame(Handle, row, _frameIndex, _hideOnRightEdge, visibleFrac, x, y, _particles))
                {
                    _lastRenderedHBitmap = IntPtr.Zero;
                    _lastRenderedX = x;
                    _lastRenderedY = y;
                }
                return;
            }

            if (_state == PetState.Digging && _digThroughScreen &&
                (_digThroughPhase == DigThroughPhase.Sinking || _digThroughPhase == DigThroughPhase.Underground))
            {
                float holeAlpha = (_digThroughPhase == DigThroughPhase.Underground)
                    ? Clamp((float)(_stateTimerMs / Math.Max(1.0, _digThroughPhaseTotalMs)), 0f, 1f)
                    : 1f;
                if (_atlas.RenderBurrowFrame(Handle, row, _frameIndex, _facingRight, _digBurrowProgress, holeAlpha, x, y, _particles, _squashX, _squashY))
                {
                    _lastRenderedHBitmap = IntPtr.Zero;
                    _lastRenderedX = x;
                    _lastRenderedY = y;
                }
                return;
            }

            float shadowScale = ComputeContactShadowScale();
            bool cachedIsShadowless = (row == 4 && _atlas.HasBuiltInSleepBed);
            bool needsDynamicShadow = cachedIsShadowless
                ? (shadowScale > 0.05f)
                : (Math.Abs(shadowScale - 1.0f) > 0.02f);
            bool hasSquash = Math.Abs(_squashX - 1.0f) > 0.01f || Math.Abs(_squashY - 1.0f) > 0.01f;
            byte renderAlpha = ComputePetRenderAlpha(_altPassThroughActive, _forcedSleep, _state == PetState.Sleep, _isNightVisualMode);

            if (_particles.Count > 0 || needsDynamicShadow || hasSquash)
            {
                int squashKey = (int)Math.Round(_squashX * 100f) * 1000 + (int)Math.Round(_squashY * 100f);
                if (!force && _particles.Count == 0 && !needsDynamicShadow &&
                    row == _lastRenderedRow && _frameIndex == _lastRenderedCol &&
                    _facingRight == _lastRenderedFacing &&
                    squashKey == _lastRenderedSquashKey && x == _lastRenderedX && y == _lastRenderedY &&
                    renderAlpha == _lastRenderedAlpha)
                {
                    return;
                }

                if (_atlas.RenderFrameWithParticles(Handle, row, _frameIndex, _facingRight, x, y, _particles, shadowScale, _squashX, _squashY, renderAlpha))
                {
                    _lastRenderedHBitmap = IntPtr.Zero;
                    _lastRenderedX = x;
                    _lastRenderedY = y;
                    _lastRenderedRow = row;
                    _lastRenderedCol = _frameIndex;
                    _lastRenderedFacing = _facingRight;
                    _lastRenderedSquashKey = squashKey;
                    _lastRenderedAlpha = renderAlpha;
                }
                return;
            }

            IntPtr hBitmap = _atlas.GetCachedHBitmap(row, _frameIndex, _facingRight);
            if (hBitmap == IntPtr.Zero) return;

            if (!force && hBitmap == _lastRenderedHBitmap && x == _lastRenderedX && y == _lastRenderedY && renderAlpha == _lastRenderedAlpha)
            {
                return;
            }

            if (NativeMethods.ApplyLayeredHBitmap(Handle, hBitmap, _atlas.ScaledWidth, _atlas.ScaledHeight, x, y, renderAlpha))
            {
                _lastRenderedHBitmap = hBitmap;
                _lastRenderedX = x;
                _lastRenderedY = y;
                _lastRenderedAlpha = renderAlpha;
            }
        }
    }
}
