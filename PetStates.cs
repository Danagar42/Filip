using System.Drawing;

namespace FrenchiePet
{
    internal interface IPetState
    {
        PetState Kind { get; }
        void Enter(PetForm pet);
        void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY);
        void Exit(PetForm pet);
    }

    internal sealed class AutonomousBasicState : IPetState
    {
        public PetState Kind { get; private set; }

        public AutonomousBasicState(PetState kind)
        {
            Kind = kind;
        }

        public void Enter(PetForm pet)
        {
            pet.OnEnterBasicState(Kind);
        }

        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.TickAutonomousOrIdle(dt, dtMs, wa, groundY, activeLeft, activeRight, activeGroundY);
        }

        public void Exit(PetForm pet)
        {
            if (Kind == PetState.Sleep)
            {
                pet.OnExitSleepState();
            }
        }
    }

    internal sealed class GoingToBedState : IPetState
    {
        public PetState Kind { get { return PetState.GoingToBed; } }
        public void Enter(PetForm pet) { }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateGoingToBed(dt, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class EatingState : IPetState
    {
        public PetState Kind { get { return PetState.Eating; } }
        public void Enter(PetForm pet) { pet.OnEnterEatingState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateEating(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { pet.OnExitEatingState(); }
    }

    internal sealed class WaitingForFoodState : IPetState
    {
        public PetState Kind { get { return PetState.WaitingForFood; } }
        public void Enter(PetForm pet) { pet.OnEnterWaitingForFoodState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateWaitingForFood(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class CleaningCrumbsState : IPetState
    {
        public PetState Kind { get { return PetState.CleaningCrumbs; } }
        public void Enter(PetForm pet) { pet.OnEnterCleaningCrumbsState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateCleaningCrumbs(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class FetchingState : IPetState
    {
        public PetState Kind { get { return PetState.Fetching; } }
        public void Enter(PetForm pet) { }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateFetching(dt, wa, groundY);
        }
        public void Exit(PetForm pet) { pet.OnExitFetchingState(); }
    }

    internal sealed class CuriousCursorState : IPetState
    {
        public PetState Kind { get { return PetState.CuriousCursor; } }
        public void Enter(PetForm pet) { pet.OnEnterCuriousCursorState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateCuriousCursor(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class GreetingState : IPetState
    {
        public PetState Kind { get { return PetState.Greeting; } }
        public void Enter(PetForm pet) { pet.OnEnterGreetingState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateGreeting(dt, dtMs);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class DizzyState : IPetState
    {
        public PetState Kind { get { return PetState.Dizzy; } }
        public void Enter(PetForm pet) { pet.OnEnterDizzyState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateDizzyState(dtMs, activeGroundY);
        }
        public void Exit(PetForm pet) { pet.OnExitDizzyState(); }
    }

    internal sealed class PantingState : IPetState
    {
        public PetState Kind { get { return PetState.Panting; } }
        public void Enter(PetForm pet) { pet.OnEnterPantingState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdatePantingState(dtMs, activeGroundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class FallingState : IPetState
    {
        public PetState Kind { get { return PetState.Falling; } }
        public void Enter(PetForm pet) { }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateFalling(dt, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class PeekingState : IPetState
    {
        public PetState Kind { get { return PetState.Peeking; } }
        public void Enter(PetForm pet) { }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdatePeeking(dt, dtMs);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class DraggingState : IPetState
    {
        public PetState Kind { get { return PetState.Dragging; } }
        public void Enter(PetForm pet) { }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY) { }
        public void Exit(PetForm pet) { }
    }

    internal sealed class LaserChaseState : IPetState
    {
        public LaserPhase Phase = LaserPhase.Chasing;
        public double MissTimerMs;
        public double PounceCooldownMs;
        public float MissSlideVelX;

        public PetState Kind { get { return PetState.LaserChase; } }
        public void Enter(PetForm pet)
        {
            Phase = LaserPhase.Chasing;
            MissTimerMs = 0;
            PounceCooldownMs = 0;
            MissSlideVelX = 0f;
            pet.OnEnterLaserChaseState();
        }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateLaserChase(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet)
        {
            MissTimerMs = 0;
            PounceCooldownMs = 0;
            MissSlideVelX = 0f;
            pet.OnExitLaserChaseState();
        }
    }

    internal sealed class ZoomiesState : IPetState
    {
        public PetState Kind { get { return PetState.Zoomies; } }
        public void Enter(PetForm pet) { pet.OnEnterZoomiesState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateZoomies(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class ButterflyHuntState : IPetState
    {
        public PetState Kind { get { return PetState.ButterflyHunt; } }
        public void Enter(PetForm pet) { pet.OnEnterButterflyHuntState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateButterflyHunt(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class RainShelterState : IPetState
    {
        public PetState Kind { get { return PetState.RainShelter; } }
        public void Enter(PetForm pet) { pet.OnEnterRainShelterState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateRainShelter(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class TypingRestState : IPetState
    {
        public PetState Kind { get { return PetState.TypingRest; } }
        public void Enter(PetForm pet) { pet.OnEnterTypingRestState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateTypingRest(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class DiggingState : IPetState
    {
        public double DustTimerMs;
        public bool ThroughScreen;
        public bool ThroughPendingManual;
        public float BurrowProgress;
        public double ThroughPhaseTotalMs = 1.0;

        public PetState Kind { get { return PetState.Digging; } }
        public void Enter(PetForm pet)
        {
            DustTimerMs = 0;
            pet.OnEnterDiggingState();
        }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateDigging(dtMs, wa, groundY);
        }
        public void Exit(PetForm pet)
        {
            DustTimerMs = 0;
            pet.OnExitDiggingState();
        }
    }

    internal sealed class DrinkingState : IPetState
    {
        public PetState Kind { get { return PetState.Drinking; } }
        public void Enter(PetForm pet) { pet.OnEnterDrinkingState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateDrinking(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class CarryingTreasureState : IPetState
    {
        public PetState Kind { get { return PetState.CarryingTreasure; } }
        public void Enter(PetForm pet) { pet.OnEnterCarryingTreasureState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateCarryingTreasure(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { pet.OnExitCarryingTreasureState(); }
    }

    internal sealed class SniffingState : IPetState
    {
        public PetState Kind { get { return PetState.Sniffing; } }
        public void Enter(PetForm pet) { pet.OnEnterSniffingState(); }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateSniffing(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet) { }
    }

    internal sealed class TugOfWarState : IPetState
    {
        public TugPhase Phase = TugPhase.ApproachingCursor;
        public double TimerMs;
        public double InviteHintTimerMs;
        public double DurationMs;
        public double DustTimerMs;
        public double PuffTimerMs;
        public float TensionPhase;

        public PetState Kind { get { return PetState.TugOfWar; } }
        public void Enter(PetForm pet)
        {
            TimerMs = 0;
            InviteHintTimerMs = 0;
            DurationMs = 0;
            DustTimerMs = 0;
            PuffTimerMs = 0;
            TensionPhase = 0f;
            pet.OnEnterTugOfWarState();
        }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateTugOfWar(dt, dtMs, wa, groundY);
        }
        public void Exit(PetForm pet)
        {
            TimerMs = 0;
            DurationMs = 0;
            pet.OnExitTugOfWarState();
        }
    }

    internal sealed class WindowHideSeekState : IPetState
    {
        public bool Active;

        public PetState Kind { get { return PetState.WindowHideSeek; } }
        public void Enter(PetForm pet) { Active = true; }
        public void Update(PetForm pet, float dt, double dtMs, Rectangle wa, float groundY, float activeLeft, float activeRight, float activeGroundY)
        {
            pet.UpdateWindowHideSeek(dt, dtMs);
        }
        public void Exit(PetForm pet) { Active = false; }
    }
}
