using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.Hud;

/// <summary>What the next left click on the map does.</summary>
public enum PointerMode { Select, AttackMove, Place, Sell, Repair, PalaceTarget, Dig, Rally }

/// <summary>What the HUD needs from the match screen. Positions are world pixels, 32 per tile.</summary>
public interface IMatchControl
{
    IMatchSession Session { get; }

    /// <summary>Seat whose sight is drawn, or -1 to see everything. The HUD sets it for spectators and replays.</summary>
    int ViewSeat { get; set; }

    /// <summary>Ids of the selected units or buildings.</summary>
    IReadOnlyList<int> Selection { get; }

    /// <summary>The part of the map on the screen.</summary>
    Rect2 CameraView { get; }
    PointerMode Mode { get; }

    /// <summary>Whether the selected building can be told where its new units go.</summary>
    bool CanSetRally { get; }

    /// <summary>Id of the building the player is asked about selling, or 0.</summary>
    int Selling { get; set; }

    /// <param name="building">What to place in <see cref="PointerMode.Place"/>.</param>
    void SetMode(PointerMode mode, BuildingDef? building = null);
    void CenterOn(Vector2 worldPixels);

    /// <summary>Same as a right click on the map there.</summary>
    void OrderAt(Vector2 worldPixels);

    /// <summary>Ends the session and shows the screen that comes after the match.</summary>
    void Leave();
    void Play(string soundId, Vector2? worldPixels = null);
}
