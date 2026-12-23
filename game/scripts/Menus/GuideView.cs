using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Menus;

/// <summary>
/// A short guide to the chosen game, next to all keys. The main menu and the match show the same one.
/// </summary>
public partial class GuideView : HBoxContainer
{
    private const int Steps = 7;
    private const int FontSize = 20;

    /// <summary>Each has a text for the keys and one for what they do.</summary>
    private static readonly string[] Keys =
    [
        "select", "alike", "army", "groups", "order", "attack_move", "stop", "deploy", "dig", "rally",
        "tabs", "place", "repair", "sell", "scroll", "home", "alert", "beacon", "players", "chat", "pause", "guide",
    ];

    public override void _Ready()
    {
        Theme = MenuTheme.Shared;
        AddThemeConstantOverride("separation", 28);

        VBoxContainer steps = this.PanelBox(Loc.T("guide.steps"));
        steps.AddThemeConstantOverride("separation", 2);
        for (int step = 1; step <= Steps; step++)
        {
            steps.Add(Sized(MenuUi.Label($"{step}. {Loc.T($"guide.step.{step}.title")}")));
            steps.Add(Sized(MenuUi.Paragraph(Loc.T($"guide.step.{step}.text"))));
            steps.Add(new Control { CustomMinimumSize = new Vector2(0, 8) });
        }

        GridContainer keys = this.PanelBox(Loc.T("guide.keys")).Add(new GridContainer { Columns = 2 });
        keys.AddThemeConstantOverride("v_separation", 0);
        // Only a game with trenches has a text for digging them.
        foreach (string key in Keys.Where(key => key != "dig" || Loc.Has("guide.key.dig")))
        {
            Label name = keys.Add(Sized(MenuUi.Label(Loc.T($"guide.key.{key}"))));
            name.CustomMinimumSize = new Vector2(230, 0);
            keys.Add(Sized(MenuUi.Paragraph(Loc.T($"guide.key.{key}.about"))));
        }
    }

    /// <summary>Smaller than in other menus, so that everything fits on one screen.</summary>
    private static Label Sized(Label label)
    {
        label.AddThemeFontSizeOverride("font_size", FontSize);
        return label;
    }
}
