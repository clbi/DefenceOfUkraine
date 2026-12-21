using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Game.Campaign;

/// <summary>The advisor explains the mission before it starts.</summary>
public partial class BriefingScreen : MenuScreen
{
    public required Mission Mission { get; init; }
    public required CampaignProgress Progress { get; init; }

    protected override string Title => Loc.T(Mission.TextKey("title"));
    protected override string Music => "music_war_table";

    protected override void Build()
    {
        HBoxContainer row = Body.Add(new HBoxContainer().Tall());
        row.AddThemeConstantOverride("separation", 28);

        VBoxContainer left = row.PanelBox(ratio: 1.5f);
        HBoxContainer advisor = left.Add(new HBoxContainer());
        advisor.AddThemeConstantOverride("separation", 22);
        advisor.Add(MenuUi.Icon($"factions/{Mission.Faction}", 110));
        VBoxContainer names = advisor.Add(new VBoxContainer().Wide());
        names.Alignment = BoxContainer.AlignmentMode.Center;
        names.Add(MenuUi.Label(Loc.T($"campaign.{Mission.Faction}.advisor"), MenuTheme.HeadingLabel));
        names.Add(MenuUi.Label(Loc.T("campaign.ui.step", Mission.Step, CampaignData.StepCount,
            Loc.T($"campaign.region.{Mission.Region.Id}")), MenuTheme.MutedLabel));
        Label text = left.Add(MenuUi.Paragraph(Loc.T(Mission.TextKey("briefing")), "")).Tall();
        text.VerticalAlignment = VerticalAlignment.Top;
        text.AddThemeFontSizeOverride("font_size", 28);
        if (Mission.Def.Maw)
        {
            left.Add(MenuUi.Paragraph(Loc.T("campaign.ui.maw_warning")));
        }

        VBoxContainer right = row.PanelBox(Loc.T("campaign.ui.objectives"));
        for (int i = 0; i < Mission.Def.Objectives.Count; i++)
        {
            MissionObjective objective = Mission.Def.Objectives[i];
            string line = Loc.T(Mission.TextKey($"objective.{i + 1}"));
            right.Add(MenuUi.Paragraph(objective.IsOptional
                ? Loc.T("campaign.ui.optional", line, objective.Bonus)
                : $"• {line}", objective.IsOptional ? MenuTheme.MutedLabel : ""));
        }
        if (ScenarioSystem.TimeLimit(Mission) is int limit and > 0)
        {
            right.Add(MenuUi.Paragraph(Loc.T("campaign.ui.time_limit", limit / WorldMath.TicksPerSecond / 60)));
        }
        if (Progress.BonusCredits > 0)
        {
            right.Add(MenuUi.Paragraph(Loc.T("campaign.ui.bonus", Progress.BonusCredits)));
        }
        IReadOnlyList<string> added = CampaignGame.Data.Technology[Mission.Faction][Mission.Step - 1];
        right.Add(MenuUi.Label(Loc.T("campaign.ui.technology"), MenuTheme.HeadingLabel));
        GridContainer grid = right.Add(new GridContainer { Columns = 2 });
        foreach (string id in added)
        {
            HBoxContainer item = grid.Add(new HBoxContainer().Wide());
            item.Add(MenuUi.Icon($"cameos/{id}", 52));
            string kind = App.App.Instance.Content.Data.Units.Any(unit => unit.Id == id) ? "unit" : "building";
            item.Add(MenuUi.Paragraph(Loc.T($"{kind}.{id}.name")));
        }

        Footer.Add(MenuUi.Button(Loc.T("campaign.ui.begin"), () => CampaignGame.StartMission(Mission, Progress), primary: true)).GrabFocus();
    }

    protected override void GoBack() => App.App.Instance.Show(new PlanetScreen { Faction = Mission.Faction });
}
