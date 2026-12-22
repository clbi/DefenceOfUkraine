using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Game.Campaign;

/// <summary>The campaign map: what is won, and which regions can be next.</summary>
public partial class PlanetScreen : MenuScreen
{
    private CampaignProgress _progress = null!;
    private CampaignMap _map = null!;
    private Label _name = null!;
    private Label _card = null!;
    private Label _hint = null!;
    private Button _briefing = null!;
    private int _selected;

    public required string Faction { get; init; }

    protected override string Title => Loc.T($"faction.{Faction}.name");
    protected override string Music => "music_war_table";

    protected override void Build()
    {
        CampaignData data = CampaignGame.Data;
        _progress = CampaignGame.LoadProgress(Faction) ?? new CampaignProgress { Faction = Faction };
        HBoxContainer row = Body.Add(new HBoxContainer().Tall());
        row.AddThemeConstantOverride("separation", 28);

        CampaignMap map = App.App.Instance.Edition == GameEdition.Ukraine
            ? new CountryMap { Progress = _progress }
            : new PlanetMap { Progress = _progress };
        _map = row.Add(map.Wide(2.1f).Tall());
        _map.Chosen += Select;

        VBoxContainer side = row.PanelBox();
        side.Add(MenuUi.Label(Loc.T($"campaign.{Faction}.advisor"), MenuTheme.HeadingLabel));
        string note = _progress.IsFinished ? $"campaign.{Faction}.ending" : $"campaign.{Faction}.step.{_progress.Step}";
        side.Add(MenuUi.Paragraph(Loc.T(note), "")).Tall().VerticalAlignment = VerticalAlignment.Top;
        _name = side.Add(MenuUi.Label("", MenuTheme.HeadingLabel));
        _card = side.Add(MenuUi.Paragraph(""));
        _hint = side.Add(MenuUi.Paragraph(""));

        if (CampaignGame.SavedMission(Faction) is Mission saved && (_progress.Available(data).Contains(saved.Number) || _progress.Won.Contains(saved.Number)))
        {
            Footer.Add(MenuUi.Button(Loc.T("campaign.ui.resume", Loc.T(saved.TextKey("title"))), () =>
            {
                if (!CampaignGame.ResumeMission(Faction))
                {
                    App.App.Instance.Show(new PlanetScreen { Faction = Faction });
                }
            }));
        }
        _briefing = Footer.Add(MenuUi.Button(Loc.T("campaign.ui.briefing"), ShowBriefing, primary: true));
        Select(_progress.Available(data).FirstOrDefault());
    }

    private void Select(int number)
    {
        _selected = number;
        _map.Selected = number;
        _briefing.Disabled = number == 0;
        if (number == 0)
        {
            return;
        }
        Mission mission = CampaignGame.Data.Mission(Faction, number, _progress.StepOf(number));
        _name.Text = Loc.T($"campaign.region.{mission.Region.Id}");
        _card.Text = Loc.T(mission.TextKey("card"));
        _hint.Text = _progress.Won.Contains(number) ? Loc.T("campaign.ui.again_hint")
            : _progress.Available(CampaignGame.Data).Count > 1 ? Loc.T("campaign.ui.choice_hint") : "";
        _hint.Visible = _hint.Text.Length > 0;
    }

    private void ShowBriefing() => App.App.Instance.Show(new BriefingScreen
    {
        Mission = CampaignGame.Data.Mission(Faction, _selected, _progress.StepOf(_selected)), Progress = _progress,
    });

    protected override void GoBack() => App.App.Instance.Show(new CampaignScreen());
}
