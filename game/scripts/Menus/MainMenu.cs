using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Menus;

public partial class MainMenu : Control
{
    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        var title = new Label
        {
            Text = Loc.T("app.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 96);
        AddChild(title);
        title.SetAnchorsPreset(LayoutPreset.FullRect);
    }
}
