using Godot;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

internal enum CardKind { Building, Unit, Spaceport }

/// <summary>
/// One thing to build. Left click queues it or picks up a finished building, right click cancels one.
/// </summary>
internal partial class BuildCard(Hud hud, CardKind kind, ProducedItem definition) : Control
{
    public const int CardWidth = 96;
    public const int CardHeight = 98;
    private const int PictureHeight = 72;
    private const int ShiftCount = 5;

    /// <summary>Parts of a turn where the hand passes a corner of the picture or crosses an axis.</summary>
    private static readonly float[] EdgeStops = MakeEdgeStops();

    private readonly record struct State(
        bool Locked, bool Affordable, int Cost, int Count, bool First, bool Ready, bool Starved, int Permille, int Color, bool Hovered, bool Blink);

    private readonly Texture2D _picture = MenuUi.Cameo(definition);
    private readonly Texture2D _team = MenuUi.Cameo(definition, team: true);
    private readonly Texture2D _lock = HudStyle.Icon("locked");
    private State _state;
    private bool _hovered;

    public CardKind Kind { get; } = kind;
    public ProducedItem Definition { get; } = definition;
    public string DisplayName => Kind == CardKind.Building
        ? HudStyle.BuildingName(Definition.Id)
        : HudStyle.UnitName(Definition.Id);

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(CardWidth, CardHeight);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseEntered += () =>
        {
            _hovered = true;
            hud.Match.Play("ui_hover");
            hud.Tooltip.ShowFor(this);
        };
        MouseExited += () =>
        {
            _hovered = false;
            hud.Tooltip.HideFor(this);
        };
    }

    public override void _ExitTree() => hud.Tooltip.HideFor(this);

    public override void _Process(double delta)
    {
        if (hud.Seat < 0)
        {
            return;
        }
        State state = Read();
        if (state != _state)
        {
            _state = state;
            QueueRedraw();
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } click)
        {
            return;
        }
        AcceptEvent();
        if (!hud.CanCommand)
        {
            return;
        }
        _state = Read();
        if (click.ButtonIndex == MouseButton.Right)
        {
            Cancel();
        }
        else
        {
            Order(click.ShiftPressed && Kind != CardKind.Building ? ShiftCount : 1);
        }
    }

    public int Cost(int seat) => Kind switch
    {
        CardKind.Building => hud.Sim.CostOf(seat, (BuildingDef)Definition),
        CardKind.Unit => hud.Sim.CostOf(seat, (UnitDef)Definition),
        _ => hud.Sim.SpaceportPrice(seat, (UnitDef)Definition),
    };

    public bool IsUnlocked(int seat) => Kind switch
    {
        CardKind.Building => hud.Sim.IsUnlocked(seat, (BuildingDef)Definition),
        CardKind.Unit => hud.Sim.IsUnlocked(seat, (UnitDef)Definition),
        _ => hud.Owns(seat, BuildingRole.Spaceport)
            && hud.World.Players[seat].AllowedUnits is var allowed && (allowed.Count == 0 || allowed.Contains(Definition.Index)),
    };

    private State Read()
    {
        int seat = hud.Seat;
        Player player = hud.World.Players[seat];
        int cost = Cost(seat);
        var state = new State
        {
            Locked = !IsUnlocked(seat),
            Affordable = player.Credits >= cost,
            Cost = cost,
            Color = player.Color,
            Hovered = _hovered,
        };
        if (Kind == CardKind.Spaceport)
        {
            int count = 0;
            int arrival = int.MaxValue;
            foreach (Delivery delivery in player.Deliveries)
            {
                if (delivery.UnitType == Definition.Index)
                {
                    count++;
                    arrival = Math.Min(arrival, delivery.ArrivalTick);
                }
            }
            if (count == 0)
            {
                return state;
            }
            int left = Math.Max(0, arrival - hud.World.Tick);
            int total = Math.Max(1, hud.Sim.Data.Rules.Spaceport.DeliveryTicks);
            return state with { Count = count, First = true, Permille = Math.Clamp(1000 - left * 1000 / total, 0, 1000) };
        }

        BuildingDef producer = Kind == CardKind.Building ? hud.HubDef : ((UnitDef)Definition).ProducerDef!;
        ProductionQueue queue = hud.Sim.QueueOf(seat, producer);
        bool first = queue.Items.Count > 0 && queue.Items[0] == Definition.Index;
        return state with
        {
            Count = queue.Items.Count(item => item == Definition.Index),
            First = first,
            Ready = first && queue.Ready,
            Starved = first && queue.Starved,
            Permille = first ? hud.Sim.QueuePermille(seat, queue) : 0,
            Blink = first && queue.Ready && Time.GetTicksMsec() / 400 % 2 == 0,
        };
    }

    private void Order(int count)
    {
        if (Kind == CardKind.Building && _state.Ready)
        {
            hud.Match.Play("ui_click");
            hud.Match.SetMode(PointerMode.Place, (BuildingDef)Definition);
            return;
        }
        if (_state.Locked)
        {
            hud.Match.Play("ui_error");
            return;
        }
        hud.Match.Play("ui_click");
        CommandType type = Kind switch
        {
            CardKind.Building => CommandType.QueueBuilding,
            CardKind.Unit => CommandType.QueueUnit,
            _ => CommandType.OrderFromSpaceport,
        };
        for (int i = 0; i < count; i++)
        {
            hud.Submit(GameCommand.Production(type, hud.Seat, Definition.Index));
        }
    }

    private void Cancel()
    {
        if (Kind == CardKind.Spaceport || _state.Count == 0)
        {
            return;
        }
        hud.Match.Play("build_cancel");
        if (Kind == CardKind.Building && hud.Match.Mode == PointerMode.Place)
        {
            hud.Match.SetMode(PointerMode.Select);
        }
        CommandType type = Kind == CardKind.Building ? CommandType.CancelBuilding : CommandType.CancelUnit;
        hud.Submit(GameCommand.Production(type, hud.Seat, Definition.Index));
    }

    public override void _Draw()
    {
        var picture = new Rect2(0, 0, CardWidth, PictureHeight);
        DrawRect(new Rect2(Vector2.Zero, Size), HudStyle.PanelLight);
        Color shade = _state.Locked ? new Color(0.50f, 0.47f, 0.45f) : Colors.White;
        DrawTextureRect(_picture, picture, false, shade);
        DrawTextureRect(_team, picture, false, PlayerColors.ColorOf(_state.Color) * shade);

        if (_state.Locked)
        {
            DrawTextureRect(_lock, new Rect2(CardWidth / 2 - 14, PictureHeight / 2 - 14, 28, 28), false);
        }
        else if (_state.First && !_state.Ready)
        {
            DrawRemaining(picture, _state.Permille / 1000f);
        }

        Font font = GetThemeDefaultFont();
        (string text, Color color) = _state switch
        {
            { Ready: true } => (App.Loc.T("hud.card.ready"), HudStyle.Good),
            { Starved: true } => (App.Loc.T("hud.card.starved"), HudStyle.Danger),
            { First: true } => ($"{_state.Permille / 10}%", HudStyle.Accent),
            { Locked: true } => ($"{_state.Cost}", new Color(HudStyle.Muted, 0.6f)),
            { Affordable: false } => ($"{_state.Cost}", HudStyle.Danger),
            _ => ($"{_state.Cost}", HudStyle.Text),
        };
        DrawString(font, new Vector2(0, CardHeight - 8), text, HorizontalAlignment.Center, CardWidth, 16, color);

        if (_state.Count > (_state.First ? 1 : 0))
        {
            DrawRect(new Rect2(CardWidth - 30, 2, 28, 22), HudStyle.Panel);
            DrawString(font, new Vector2(CardWidth - 30, 19), $"{_state.Count}", HorizontalAlignment.Center, 28, 17, HudStyle.Text);
        }
        Color border = _state.Ready && _state.Blink ? HudStyle.Good : _state.Hovered ? HudStyle.Accent : HudStyle.Border;
        DrawRect(new Rect2(1, 1, Size.X - 2, Size.Y - 2), border, false, 2);
    }

    /// <summary>Darkens the part still to build, like the hand of a clock.</summary>
    private void DrawRemaining(Rect2 area, float done)
    {
        var dark = new Color(0, 0, 0, 0.62f);
        Vector2 center = area.GetCenter();
        Vector2 previous = EdgePoint(done);
        foreach (float stop in EdgeStops)
        {
            if (stop <= done)
            {
                continue;
            }
            Vector2 next = EdgePoint(stop);
            if (previous.DistanceSquaredTo(next) > 0.01f)
            {
                DrawColoredPolygon([center, previous, next], dark);
            }
            previous = next;
        }

        Vector2 EdgePoint(float turn)
        {
            Vector2 direction = Vector2.Up.Rotated(turn * Mathf.Tau);
            float reach = Math.Min(
                area.Size.X / 2 / Math.Max(Math.Abs(direction.X), 0.0001f),
                area.Size.Y / 2 / Math.Max(Math.Abs(direction.Y), 0.0001f));
            return center + direction * reach;
        }
    }

    private static float[] MakeEdgeStops()
    {
        float corner = Mathf.Atan2(CardWidth, PictureHeight) / Mathf.Tau;
        return [corner, 0.25f, 0.5f - corner, 0.5f, 0.5f + corner, 0.75f, 1 - corner, 1];
    }
}
