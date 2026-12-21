using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;

namespace Sandbreaker.Game.Hud;

/// <summary>Pause, speed and position of a replay.</summary>
internal partial class ReplayBar(Hud hud, IReplaySession replay) : PanelContainer
{
    private static readonly int[] Speeds = [100, 200, 400, 800, 1600];

    private readonly List<Button> _speeds = [];
    private readonly Meter _position = new()
    {
        CustomMinimumSize = new Vector2(360, 8),
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    };
    private readonly Label _time = HudStyle.Label();
    private Button _pause = null!;

    public override void _Ready()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        AddChild(row);
        _pause = HudStyle.Button(hud, "", TogglePause, "pause", Loc.T("hud.replay.pause"));
        _pause.CustomMinimumSize = new Vector2(44, 36);
        row.AddChild(_pause);
        row.AddChild(_position);
        row.AddChild(_time);
        foreach (int speed in Speeds)
        {
            Button button = HudStyle.Button(hud, Loc.T("hud.replay.speed", speed / 100), () => replay.SpeedPercent = speed);
            button.ToggleMode = true;
            button.CustomMinimumSize = new Vector2(48, 36);
            row.AddChild(button);
            _speeds.Add(button);
        }
    }

    public void TogglePause() => replay.Paused = !replay.Paused;

    public override void _Process(double delta)
    {
        _pause.Icon = HudStyle.Icon(replay.Paused ? "play" : "pause");
        // The replay counts steps, which also run while the match was paused.
        int position = replay is ReplaySession file ? file.PositionTicks : hud.World.Tick;
        _position.Set(position / (float)Math.Max(1, replay.LengthTicks), HudStyle.Accent);
        _time.Text = $"{HudStyle.Clock(position)} / {HudStyle.Clock(replay.LengthTicks)}";
        for (int i = 0; i < Speeds.Length; i++)
        {
            _speeds[i].SetPressedNoSignal(replay.SpeedPercent == Speeds[i]);
        }
    }
}
