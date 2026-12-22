using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Menus;

/// <summary>
/// Tells about Blågula Bilen and opens its donation page in the browser. Payment details stay on that
/// page, because they can change.
/// </summary>
public partial class SupportScreen : MenuScreen
{
    private const string EnglishPage = "https://www.blagulabilen.se/en/donate/";
    private const string SwedishPage = "https://www.blagulabilen.se/donera/";

    protected override string Title => Loc.T("menu.support.title");

    protected override void Build()
    {
        VBoxContainer box = Body.PanelBox(Loc.T("menu.support.heading"));
        box.GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        box.CustomMinimumSize = new Vector2(1000, 0);
        box.AddThemeConstantOverride("separation", 22);
        box.Add(MenuUi.Paragraph(Loc.T("menu.support.who"), ""));
        box.Add(MenuUi.Paragraph(Loc.T("menu.support.money"), ""));
        box.Add(MenuUi.Paragraph(Loc.T("menu.support.independent")));

        HBoxContainer row = box.Add(new HBoxContainer());
        row.Add(MenuUi.Button(Loc.T("menu.support.english"), () => OS.ShellOpen(EnglishPage), primary: true)).GrabFocus();
        row.Add(MenuUi.Button(Loc.T("menu.support.swedish"), () => OS.ShellOpen(SwedishPage)));
    }
}
