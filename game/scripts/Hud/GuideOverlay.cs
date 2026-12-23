using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;

namespace Sandbreaker.Game.Hud;

/// <summary>The guide on top of a match, behind F1 and the menu.</summary>
internal partial class GuideOverlay(Hud hud) : ColorRect
{
    public override void _Ready()
    {
        Visible = false;
        Color = new Color(0.05f, 0.035f, 0.025f, 0.9f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 20);
        AddChild(column);
        column.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 48);
        column.AddChild(new GuideView());
        Button close = HudStyle.Button(hud, Loc.T("guide.close"), () => Visible = false);
        close.CustomMinimumSize = new Vector2(260, 46);
        close.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        column.AddChild(close);
    }
}
