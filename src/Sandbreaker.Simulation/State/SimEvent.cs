namespace Sandbreaker.Simulation.State;

public enum SimEventType
{
    // Combat. TypeIndex is the weapon, unit or building definition index.
    WeaponFired, ProjectileHit, UnitDestroyed, BuildingDestroyed, UnitCrushed, UnitConverted, SonicBlast, MissileLaunched,

    // Economy and base.
    UnitReady, BuildingReady, BuildingPlaced, BuildingSold, BuildingCaptured, TrenchDug, DeliveryArrived, PalaceReady,

    // Free units from allies. TypeIndex is the package of the faction.
    ReinforcementsAnnounced, ReinforcementsArrived,

    // Alerts for one player.
    BaseUnderAttack, HarvesterUnderAttack, LowPower, StorageFull, InsufficientCredits, NoExit,

    // The Maw.
    BeastSighted, BeastSurfacing, BeastAte,

    // Match.
    PlayerEliminated, PlayerTakenOver, Paused, Resumed, MatchFinished,

    // Campaign. TypeIndex is the trigger or objective index.
    MissionMessage, ObjectiveCompleted, ObjectiveFailed,

    /// <summary>A command was refused. Only for local feedback.</summary>
    CommandRejected,
}

/// <summary>
/// Something that happened in the last step, for sound and effects. Not part of the state.
/// Seat is the player concerned, or -1. X and Y are world units; X2 and Y2 the target when there is one.
/// </summary>
public readonly record struct SimEvent(
    SimEventType Type, int Seat, int EntityId, int TypeIndex, int X, int Y, int X2 = 0, int Y2 = 0);
