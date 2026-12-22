using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Game.Campaign;

/// <summary>Choice of faction. Each campaign keeps its own progress.</summary>
public partial class CampaignScreen : MenuScreen
{
    protected override string Title => Loc.T("campaign.ui.title");
    protected override string Music => "music_war_table";

    protected override void Build()
    {
        Label intro = Body.Add(MenuUi.Paragraph(Loc.T("campaign.intro"), ""));
        intro.CustomMinimumSize = new Vector2(0, 110);
        HBoxContainer row = Body.Add(new HBoxContainer().Tall());
        row.AddThemeConstantOverride("separation", 28);
        if (CampaignGame.Data.Factions.Count == 1)
        {
            // Without a choice to make there is room for the map.
            row.Add(new TextureRect
            {
                Texture = MenuUi.Art("campaign_map"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                ClipContents = true,
            }.Wide(1.5f).Tall());
        }
        foreach (string faction in CampaignGame.Data.Factions)
        {
            AddFaction(row, faction);
        }
    }

    private static void AddFaction(HBoxContainer row, string faction)
    {
        CampaignProgress? progress = CampaignGame.LoadProgress(faction);
        VBoxContainer box = row.PanelBox();
        TextureRect emblem = box.Add(MenuUi.Icon($"factions/{faction}", 180));
        emblem.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        Label name = box.Add(MenuUi.Label(Loc.T($"faction.{faction}.name"), MenuTheme.HeadingLabel));
        name.HorizontalAlignment = HorizontalAlignment.Center;
        box.Add(MenuUi.Paragraph(Loc.T($"campaign.ui.{faction}.summary"), "")).Tall().VerticalAlignment = VerticalAlignment.Top;
        box.Add(MenuUi.Label(Loc.T("campaign.ui.advisor", Loc.T($"campaign.{faction}.advisor")), MenuTheme.MutedLabel));
        box.Add(MenuUi.Label(progress is null
            ? Loc.T("campaign.ui.not_started")
            : Loc.T("campaign.ui.progress", progress.Won.Count, CampaignData.StepCount), MenuTheme.MutedLabel));

        box.Add(MenuUi.Button(Loc.T(progress is null ? "campaign.ui.start" : "campaign.ui.continue"), () =>
        {
            if (progress is null)
            {
                Restart(faction);
            }
            App.App.Instance.Show(new PlanetScreen { Faction = faction });
        }, primary: true)).Wide();

        // The first press asks, the second one erases.
        Button restart = null!;
        bool sure = false;
        restart = box.Add(MenuUi.Button(Loc.T("campaign.ui.restart"), () =>
        {
            if (!sure)
            {
                sure = true;
                restart.Text = Loc.T("campaign.ui.restart_confirm");
                return;
            }
            Restart(faction);
            App.App.Instance.Show(new PlanetScreen { Faction = faction });
        })).Wide();
        restart.Disabled = progress is null || progress.Won.Count == 0;
    }

    private static void Restart(string faction)
    {
        CampaignGame.DeleteSave(faction);
        CampaignGame.SaveProgress(new CampaignProgress { Faction = faction });
    }
}
