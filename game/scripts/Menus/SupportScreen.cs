using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Menus;

/// <summary>
/// Tells about Blågula Bilen and opens its donation page in the browser. Payment details stay on that
/// page, because they can change.
/// </summary>
public partial class SupportScreen : MenuScreen
{
    private const string DonationPage = "https://www.blagulabilen.se/en/donate/";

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

        Button donate = box.Add(MenuUi.Button(Loc.T("menu.support.donate"), () => OS.ShellOpen(DonationPage), primary: true));
        donate.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        donate.GrabFocus();
    }
}
