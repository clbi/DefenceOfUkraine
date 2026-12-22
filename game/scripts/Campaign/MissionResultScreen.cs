using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Game.Campaign;

/// <summary>What the advisor says after a mission.</summary>
public partial class MissionResultScreen : MenuScreen
{
    private const int DefeatTexts = 3;

    public required Mission Mission { get; init; }
    public required bool Victory { get; init; }

    protected override string Title => Loc.T(Victory ? "campaign.ui.victory" : "campaign.ui.defeat");
    protected override string Music => Victory ? "music_victory" : "music_defeat";
    protected override string BackText => Loc.T("campaign.ui.to_map");

    protected override void Build()
    {
        CampaignProgress? progress = CampaignGame.LoadProgress(Mission.Faction);
        VBoxContainer box = Body.PanelBox(Loc.T($"campaign.{Mission.Faction}.advisor"));
        Add(Loc.T(Victory ? Mission.TextKey("victory") : $"campaign.{Mission.Faction}.defeat.{GD.RandRange(1, DefeatTexts)}"));
        if (Victory && progress is { IsFinished: true } && progress.Won[^1] == Mission.Number)
        {
            box.Add(MenuUi.Label(Loc.T("campaign.ui.ending"), MenuTheme.HeadingLabel));
            Add(Loc.T($"campaign.{Mission.Faction}.ending"));
        }
        else if (Victory && progress is { BonusCredits: > 0 })
        {
            box.Add(MenuUi.Paragraph(Loc.T("campaign.ui.bonus_next", progress.BonusCredits)));
        }
        if (!Victory && progress is not null)
        {
            Footer.Add(MenuUi.Button(Loc.T("campaign.ui.retry"), () => CampaignGame.StartMission(Mission, progress), primary: true));
        }

        void Add(string text)
        {
            Label label = box.Add(MenuUi.Paragraph(text, ""));
            label.AddThemeFontSizeOverride("font_size", 28);
        }
    }

    protected override void GoBack() => App.App.Instance.Show(new PlanetScreen { Faction = Mission.Faction });
}
