using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Menus;

/// <summary>Sets up a match against computer opponents on this computer.</summary>
public partial class SkirmishScreen : MenuScreen
{
    private SkirmishSetup _setup = null!;
    private Button _start = null!;

    protected override string Title => Loc.T("menu.skirmish.title");

    protected override string Music => "music_war_table";

    protected override void Build()
    {
        _setup = new SkirmishSetup(App.App.Instance.Content, Settings.Current.PlayerName);
        Body.Add(new MatchSetupView { Setup = _setup }.Tall());
        _start = Footer.Add(MenuUi.Button(Loc.T("menu.start"), StartMatch, primary: true));
        _setup.Changed += Refresh;
        Refresh();
    }

    private void Refresh() => _start.Disabled = !_setup.CanStart;

    private void StartMatch()
    {
        MatchSettings settings = _setup.Finish();
        var simulation = new Simulation.Simulation(App.App.Instance.Content.Data, _setup.Map, settings);
        App.App.Instance.StartMatch(new LocalSession(simulation, _setup.LocalSeat, App.App.Instance.Context));
    }
}
