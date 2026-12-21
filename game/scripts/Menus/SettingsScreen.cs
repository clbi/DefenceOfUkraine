using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Menus;

/// <summary>Player name, picture, sound and controls. Every change applies at once.</summary>
public partial class SettingsScreen : MenuScreen
{
    protected override string Title => Loc.T("menu.settings.title");

    protected override void Build()
    {
        Settings settings = Settings.Current;
        HBoxContainer columns = Body.Add(new HBoxContainer());
        columns.AddThemeConstantOverride("separation", 28);

        VBoxContainer left = columns.Add(new VBoxContainer().Wide());
        left.AddThemeConstantOverride("separation", 28);

        GridContainer player = AddGroup(left, "menu.settings.player");
        LineEdit name = new LineEdit { Text = settings.PlayerName, MaxLength = Settings.MaxNameLength }.Wide();
        name.TextChanged += text => settings.PlayerName = text;
        AddRow(player, "menu.settings.name", name);

        GridContainer picture = AddGroup(left, "menu.settings.display");
        string[] modes = [Loc.T("menu.settings.windowed"), Loc.T("menu.settings.fullscreen")];
        AddRow(picture, "menu.settings.display_mode", MenuUi.Options(modes, (int)settings.DisplayMode, index =>
        {
            settings.DisplayMode = (DisplayMode)index;
            settings.Apply();
        }).Wide());
        AddSwitch(picture, "menu.settings.vsync", settings.VSync, on => settings.VSync = on);

        GridContainer controls = AddGroup(left, "menu.settings.controls");
        AddSwitch(controls, "menu.settings.edge_scroll", settings.EdgeScroll, on => settings.EdgeScroll = on);
        AddPercent(controls, "menu.settings.scroll_speed", settings.ScrollSpeedPercent, 25, 300, 25,
            value => settings.ScrollSpeedPercent = value);

        VBoxContainer right = columns.Add(new VBoxContainer().Wide());
        GridContainer sound = AddGroup(right, "menu.settings.sound");
        foreach (string bus in Settings.VolumeBuses)
        {
            AddPercent(sound, $"menu.settings.volume.{bus.ToLowerInvariant()}", Mathf.RoundToInt(settings.VolumeOf(bus) * 100),
                0, 100, 5, value => settings.Volumes[bus] = value / 100f);
        }
    }

    public override void _ExitTree() => Settings.Current.Save();

    private static GridContainer AddGroup(Node parent, string headingKey) =>
        parent.PanelBox(Loc.T(headingKey)).Add(new GridContainer { Columns = 2 });

    private static void AddRow(GridContainer grid, string key, Control control)
    {
        Label label = grid.Add(MenuUi.Label(Loc.T(key)));
        label.CustomMinimumSize = new Vector2(250, 48);
        grid.Add(control);
    }

    private static void AddSwitch(GridContainer grid, string key, bool value, Action<bool> set)
    {
        AddRow(grid, key, MenuUi.Switch(value, on =>
        {
            set(on);
            Settings.Current.Apply();
        }));
    }

    private static void AddPercent(GridContainer grid, string key, int value, int min, int max, int step, Action<int> set)
    {
        HBoxContainer row = new HBoxContainer().Wide();
        HSlider slider = row.Add(new HSlider
        {
            MinValue = min,
            MaxValue = max,
            Step = step,
            Value = value,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        }.Wide());
        Label number = row.Add(MenuUi.Label($"{value} %"));
        number.CustomMinimumSize = new Vector2(84, 0);
        number.HorizontalAlignment = HorizontalAlignment.Right;
        slider.ValueChanged += changed =>
        {
            number.Text = $"{changed:0} %";
            set((int)changed);
            Settings.Current.Apply();
        };
        AddRow(grid, key, row);
    }
}
