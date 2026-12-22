using Godot;
using Sandbreaker.Game.Audio;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Game.Campaign;

/// <summary>Shows what is won and lets the player pick the next region. Each game draws its own.</summary>
public abstract partial class CampaignMap : Control
{
    public required CampaignProgress Progress { get; init; }

    /// <summary>Mission number of the marked region, or 0.</summary>
    public int Selected { get; set; }
    public event Action<int>? Chosen;

    protected static Color ColorOf(string faction) => PlayerPalette.Entries[ScenarioSetup.ColorOf(faction)].Color;

    protected void Choose(int number)
    {
        GameAudio.Instance.Play("ui_click");
        Chosen?.Invoke(number);
    }
}
