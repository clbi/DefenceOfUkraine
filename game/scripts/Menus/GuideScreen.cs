using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Menus;

/// <summary>How to play, from the main menu.</summary>
public partial class GuideScreen : MenuScreen
{
    protected override string Title => Loc.T("guide.title");

    protected override void Build() => Body.Add(new GuideView());
}
