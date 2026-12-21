using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;
using Sandbreaker.Game.Menus;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Campaign;

/// <summary>Objectives, advisor messages and saving during a mission, on top of the normal match screen.</summary>
public partial class MissionOverlay : CanvasLayer
{
    private const double MessageSeconds = 9;
    private const int AutosaveTicks = 120 * WorldMath.TicksPerSecond;

    private readonly List<Label> _lines = [];
    private readonly Queue<string> _messages = [];
    private Label _clock = null!;
    private PanelContainer _messagePanel = null!;
    private Label _message = null!;
    private double _messageLeft;

    public required IMatchSession Session { get; init; }

    private Mission Mission => Session.Simulation.Mission!;

    public override void _Ready()
    {
        Layer = 5;
        var root = new VBoxContainer { Theme = MenuTheme.Shared, Position = new Vector2(20, 20), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(root);
        VBoxContainer box = AddPanel(root, 440, out _);
        HBoxContainer heading = box.Add(new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore });
        heading.Add(MenuUi.Label(Loc.T("campaign.ui.objectives"), MenuTheme.HeadingLabel).Wide());
        _clock = heading.Add(MenuUi.Label("", MenuTheme.HeadingLabel));
        foreach (MissionObjective _ in Mission.Def.Objectives)
        {
            Label line = box.Add(MenuUi.Paragraph(""));
            line.AddThemeFontSizeOverride("font_size", 19);
            _lines.Add(line);
        }

        VBoxContainer message = AddPanel(root, 560, out _messagePanel);
        message.Add(MenuUi.Label(Loc.T($"campaign.{Mission.Faction}.advisor"), MenuTheme.HeadingLabel));
        _message = message.Add(MenuUi.Paragraph("", ""));
        _messagePanel.Hide();

        Session.Stepped += OnStepped;
        Refresh();
    }

    public override void _ExitTree() => Session.Stepped -= OnStepped;

    private static VBoxContainer AddPanel(Control root, float width, out PanelContainer panel)
    {
        panel = root.Add(new PanelContainer
        {
            CustomMinimumSize = new Vector2(width, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            Modulate = new Color(1, 1, 1, 0.94f),
        });
        VBoxContainer box = panel.Add(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore });
        box.AddThemeConstantOverride("separation", 8);
        return box;
    }

    private void OnStepped()
    {
        foreach (SimEvent item in Session.Simulation.Events)
        {
            switch (item.Type)
            {
                case SimEventType.MissionMessage:
                    _messages.Enqueue(Loc.T(Mission.TextKey($"event.{item.TypeIndex + 1}")));
                    break;
                case SimEventType.ObjectiveCompleted:
                    GameAudio.Instance.Play("alert_objective");
                    break;
            }
        }
        World world = Session.Simulation.World;
        if (!world.Finished && world.Tick % AutosaveTicks == 0)
        {
            CampaignGame.SaveMatch(Session.Simulation);
        }
        Refresh();
    }

    public override void _Process(double delta)
    {
        _messageLeft -= delta;
        if (_messageLeft > 0)
        {
            return;
        }
        if (_messages.TryDequeue(out string? text))
        {
            _message.Text = text;
            _messageLeft = MessageSeconds;
            _messagePanel.Show();
            GameAudio.Instance.Play("alert_info");
        }
        else
        {
            _messagePanel.Hide();
        }
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F5 } && !Session.Simulation.World.Finished)
        {
            GetViewport().SetInputAsHandled();
            _messages.Enqueue(Loc.T(CampaignGame.SaveMatch(Session.Simulation) ? "campaign.ui.saved" : "campaign.ui.save_failed"));
        }
    }

    private void Refresh()
    {
        World world = Session.Simulation.World;
        ScenarioState state = world.Scenario;
        for (int i = 0; i < _lines.Count; i++)
        {
            MissionObjective objective = Mission.Def.Objectives[i];
            ObjectiveStatus status = state.Objectives[i].Status;
            string text = Loc.T(Mission.TextKey($"objective.{i + 1}"));
            string mark = status switch { ObjectiveStatus.Done => "✓", ObjectiveStatus.Failed => "✗", _ => "•" };
            _lines[i].Text = $"{mark} {text}{(status == ObjectiveStatus.Open ? ProgressText(objective, state.Objectives[i].Progress) : "")}";
            _lines[i].AddThemeColorOverride("font_color", status switch
            {
                ObjectiveStatus.Done => MenuTheme.Good,
                ObjectiveStatus.Failed => MenuTheme.Bad,
                _ => objective.IsOptional ? MenuTheme.Muted : MenuTheme.Text,
            });
        }
        int limit = ScenarioSystem.TimeLimit(Mission, state);
        _clock.Text = limit > 0 ? Clock(Math.Max(0, limit - world.Tick)) : "";
    }

    private static string ProgressText(MissionObjective objective, int progress) => objective.Type switch
    {
        ObjectiveType.Survive or ObjectiveType.Hold => $" ({Clock(objective.Amount - progress)})",
        ObjectiveType.NoLosses => "",
        _ => objective.Amount > 1 ? $" ({progress:N0}/{objective.Amount:N0})" : "",
    };

    private static string Clock(int ticks) => $"{ticks / WorldMath.TicksPerSecond / 60}:{ticks / WorldMath.TicksPerSecond % 60:00}";
}
