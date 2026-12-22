using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>The panel on the right: minimap, credits, power and what can be built.</summary>
internal partial class Sidebar(Hud hud) : PanelContainer
{
    public const int PanelWidth = 320;
    private const int Margin = 12;

    private readonly VBoxContainer _stats = new();
    private readonly Label _credits = HudStyle.Label(size: 30, color: HudStyle.Accent);
    private readonly Label _storage = HudStyle.Label(size: 15, color: HudStyle.Muted);
    private readonly Meter _storageMeter = new() { CustomMinimumSize = new Vector2(0, 6) };
    private readonly TextureRect _powerIcon = HudStyle.Picture(null, 24);
    private readonly Label _power = HudStyle.Label(size: 15);
    private readonly Meter _powerMeter = new() { CustomMinimumSize = new Vector2(0, 12) };
    private readonly HBoxContainer _tools = new();
    private Button _repair = null!;
    private Button _sell = null!;
    private Button _attackMove = null!;
    private PalaceButton _palace = null!;
    private SpectatorPanel _spectator = null!;
    private int _shownSeat = -2;
    private double _shownCredits;

    public Minimap Minimap { get; private set; } = null!;
    public BuildMenu Menu { get; private set; } = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        OffsetLeft = -PanelWidth;
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel", HudStyle.Box(HudStyle.Panel, HudStyle.Border, 2, 0, Margin));

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        AddChild(column);

        const int inner = PanelWidth - 2 * Margin;
        Minimap = new Minimap(hud) { CustomMinimumSize = new Vector2(inner, inner) };
        column.AddChild(Minimap);
        AddStats(column);
        AddTools(column);
        column.AddChild(new ReinforcementRow(hud));
        _palace = new PalaceButton(hud);
        column.AddChild(_palace);
        _spectator = new SpectatorPanel(hud);
        column.AddChild(_spectator);
        Menu = new BuildMenu(hud);
        column.AddChild(Menu);
    }

    public override void _Process(double delta)
    {
        int seat = hud.Seat;
        _spectator.Visible = hud.IsSpectator;
        _stats.Visible = Menu.Visible = seat >= 0;
        _repair.Disabled = _sell.Disabled = _attackMove.Disabled = !hud.CanCommand;
        PointerMode mode = hud.Match.Mode;
        _repair.SetPressedNoSignal(mode == PointerMode.Repair);
        _sell.SetPressedNoSignal(mode == PointerMode.Sell);
        _attackMove.SetPressedNoSignal(mode == PointerMode.AttackMove);
        if (seat >= 0)
        {
            ShowStats(hud.World.Players[seat], seat != _shownSeat, delta);
        }
        _shownSeat = seat;
    }

    private void AddStats(VBoxContainer column)
    {
        _stats.AddThemeConstantOverride("separation", 4);
        column.AddChild(_stats);

        var money = new HBoxContainer { TooltipText = Loc.T("hud.credits.tooltip"), MouseFilter = MouseFilterEnum.Stop };
        money.AddChild(HudStyle.Picture(HudStyle.Icon("credits"), 32));
        _credits.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        money.AddChild(_credits);
        money.AddChild(HudStyle.Picture(HudStyle.Icon("storage"), 20, HudStyle.Muted));
        money.AddChild(_storage);
        _stats.AddChild(money);
        _stats.AddChild(_storageMeter);

        var power = new HBoxContainer { TooltipText = Loc.T("hud.power.tooltip"), MouseFilter = MouseFilterEnum.Stop };
        power.AddChild(_powerIcon);
        _powerMeter.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _powerMeter.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        power.AddChild(_powerMeter);
        power.AddChild(_power);
        _stats.AddChild(power);
    }

    private void AddTools(VBoxContainer column)
    {
        _tools.AddThemeConstantOverride("separation", 4);
        column.AddChild(_tools);
        _attackMove = Tool("attack_move", "hud.tool.attack_move", PointerMode.AttackMove);
        _repair = Tool("repair", "hud.tool.repair", PointerMode.Repair);
        _sell = Tool("sell", "hud.tool.sell", PointerMode.Sell);
        Add(HudStyle.Button(hud, "", hud.ToggleMenu, "settings", Loc.T("hud.tool.menu")));

        Button Tool(string icon, string tooltip, PointerMode mode)
        {
            Button button = HudStyle.Button(
                hud, "", () => hud.Match.SetMode(hud.Match.Mode == mode ? PointerMode.Select : mode), icon, Loc.T(tooltip));
            button.ToggleMode = true;
            return Add(button);
        }

        Button Add(Button button)
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _tools.AddChild(button);
            return button;
        }
    }

    private void ShowStats(Player player, bool jump, double delta)
    {
        double difference = player.Credits - _shownCredits;
        if (jump || Math.Abs(difference) < 1)
        {
            _shownCredits = player.Credits;
        }
        else
        {
            // Roll towards the real number, fast at first.
            double step = Math.Max(Math.Abs(difference) * 6, 60) * delta;
            _shownCredits += Math.Sign(difference) * Math.Min(step, Math.Abs(difference));
            if (hud.CanCommand)
            {
                hud.Match.Play(difference > 0 ? "credits_up" : "credits_down");
            }
        }
        _credits.Text = $"{Math.Round(_shownCredits):0}";

        bool full = player.StorageCapacity > 0 && player.Stored >= player.StorageCapacity;
        _storage.Text = $"{player.Stored}/{player.StorageCapacity}";
        _storage.AddThemeColorOverride("font_color", full ? HudStyle.Warning : HudStyle.Muted);
        _storageMeter.Set(player.Stored / (float)Math.Max(1, player.StorageCapacity), full ? HudStyle.Warning : HudStyle.Accent);

        // The bar is the power produced and the mark is the power used.
        float scale = Math.Max(1, Math.Max(player.PowerProduced, player.PowerUsed) * 1.1f);
        bool tight = player.PowerUsed * 10 > player.PowerProduced * 9;
        Color color = player.LowPower ? HudStyle.Danger : tight ? HudStyle.Warning : HudStyle.Good;
        _powerMeter.Set(player.PowerProduced / scale, color, player.PowerUsed / scale);
        _power.Text = $"{player.PowerUsed}/{player.PowerProduced}";
        _power.AddThemeColorOverride("font_color", player.LowPower ? HudStyle.Danger : HudStyle.Text);
        _powerIcon.Texture = HudStyle.Icon(player.LowPower ? "power_low" : "power");
    }

    /// <summary>When the next free units from allies arrive, and what they are once that is known.</summary>
    private sealed partial class ReinforcementRow(Hud hud) : VBoxContainer
    {
        private readonly Label _title = HudStyle.Label(size: 16);
        private readonly Label _contents = HudStyle.Label(size: 16, color: HudStyle.Accent);

        public override void _Ready()
        {
            AddThemeConstantOverride("separation", 0);
            AddChild(_title);
            AddChild(_contents);
            _contents.ClipText = true;
            _contents.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }

        public override void _Process(double delta)
        {
            Player? player = hud.Seat >= 0 ? hud.World.Players[hud.Seat] : null;
            ReinforcementRules? rules = player is { Eliminated: false } && hud.Sim.Mission is null ? player.Faction.Reinforcements : null;
            Visible = rules is not null;
            if (rules is null)
            {
                return;
            }
            _title.Text = Loc.T("hud.reinforcements", HudStyle.Clock(player!.ReinforcementTick - hud.World.Tick));
            _contents.Visible = player.ReinforcementPackage >= 0;
            if (_contents.Visible)
            {
                _contents.Text = HudStyle.Contents(rules.Packages[player.ReinforcementPackage]);
            }
        }
    }

    /// <summary>The weapon of the palace, with its charge.</summary>
    private sealed partial class PalaceButton(Hud hud) : HBoxContainer
    {
        private readonly TextureRect _picture = HudStyle.Picture(null, 48);
        private readonly Meter _charge = new() { CustomMinimumSize = new Vector2(0, 8), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        private readonly Label _name = HudStyle.Label(size: 16);
        private Button _fire = null!;
        private int _faction = -1;

        public override void _Ready()
        {
            AddChild(_picture);
            var middle = new VBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Alignment = AlignmentMode.Center,
            };
            middle.AddChild(_name);
            middle.AddChild(_charge);
            AddChild(middle);
            _fire = HudStyle.Button(hud, "", Fire);
            _fire.CustomMinimumSize = new Vector2(84, 36);
            _fire.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            AddChild(_fire);
        }

        public override void _Process(double delta)
        {
            Visible = hud.Seat >= 0 && hud.Owns(hud.Seat, BuildingRole.Palace);
            if (!Visible)
            {
                return;
            }
            Player player = hud.World.Players[hud.Seat];
            PalacePower power = player.Faction.PalacePower;
            if (_faction != player.FactionIndex)
            {
                _faction = player.FactionIndex;
                _picture.Texture = HudStyle.Art($"cameos/{player.Faction.Id switch
                {
                    "halcyon" => "oathguard_call",
                    "sirocco" => "shade_infiltration",
                    "korrath" => "hammerfall_missile",
                    string other => $"palace_{other}",
                }}");
                _name.Text = Loc.T($"hud.palace.{player.Faction.Id}");
            }
            bool ready = player.PalaceCharge >= power.ChargeTicks;
            _charge.Set(player.PalaceCharge / (float)Math.Max(1, power.ChargeTicks), ready ? HudStyle.Good : HudStyle.Accent);
            _fire.Disabled = !ready || !hud.CanCommand;
            _fire.Text = ready
                ? Loc.T(hud.Match.Mode == PointerMode.PalaceTarget ? "hud.palace.pick_target" : "hud.palace.fire")
                : HudStyle.Clock(power.ChargeTicks - player.PalaceCharge);
        }

        private void Fire()
        {
            if (hud.World.Players[hud.Seat].Faction.PalacePower.Type == PalacePowerType.Missile)
            {
                hud.Match.SetMode(PointerMode.PalaceTarget);
            }
            else
            {
                hud.Submit(GameCommand.Simple(CommandType.FirePalace, hud.Seat));
            }
        }
    }
}
