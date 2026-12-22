using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>The radar picture. Click to look, right click to give an order, Alt+click to mark for the team.</summary>
internal partial class Minimap(Hud hud) : Control
{
    private const double RefreshSeconds = 0.2;
    private const double BeaconSeconds = 6;

    /// <summary>Width of the metal frame around the picture.</summary>
    private const int FrameWidth = 8;

    private static readonly Color Outline = new(0.04f, 0.03f, 0.02f, 0.8f);
    private static Texture2D? _disc;

    private readonly List<(Beacon Beacon, double Age)> _beacons = [];
    private readonly Dictionary<int, StyleBoxFlat> _buildingBoxes = [];
    private readonly StyleBoxFlat _buildingOutline = HudStyle.Box(Outline, corner: 3);
    private readonly Control _screen = Layer();
    private readonly Control _dots = Layer();
    private readonly Control _overlay = Layer();
    private readonly Control _frame = Layer();
    private MinimapTerrain _terrain = null!;
    private readonly TextureRect _emblem = HudStyle.Picture(null, 128, new Color(1, 1, 1, 0.55f));
    private readonly Label _offline = HudStyle.Label("", 18, HudStyle.Muted);
    private double _untilRefresh;
    private bool _dragging;

    /// <summary>The radar works, or a spectator is watching.</summary>
    public bool Online { get; private set; }

    private World World => hud.World;
    private float PixelsPerTile => Math.Min(_screen.Size.X / World.Width, _screen.Size.Y / World.Height);
    private Vector2 Origin => (_screen.Size - new Vector2(World.Width, World.Height) * PixelsPerTile) / 2;

    public override void _Ready()
    {
        _disc ??= MakeDisc();
        _screen.ClipContents = true;
        _terrain = new MinimapTerrain(hud);
        _dots.Draw += DrawDots;
        _overlay.Draw += DrawOverlay;
        _frame.Draw += DrawFrame;
        AddChild(_screen);
        _screen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, FrameWidth);
        _screen.AddChild(_terrain);
        _screen.AddChild(_dots);
        _screen.AddChild(_overlay);

        var offline = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        _offline.HorizontalAlignment = HorizontalAlignment.Center;
        _emblem.TextureFilter = TextureFilterEnum.Linear;
        offline.AddChild(_emblem);
        offline.AddChild(_offline);
        AddChild(offline);
        offline.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_frame);
    }

    public void AddBeacon(Beacon beacon) => _beacons.Add((beacon, 0));

    public override void _Process(double delta)
    {
        for (int i = _beacons.Count - 1; i >= 0; i--)
        {
            _beacons[i] = (_beacons[i].Beacon, _beacons[i].Age + delta);
            if (_beacons[i].Age > BeaconSeconds)
            {
                _beacons.RemoveAt(i);
            }
        }

        _untilRefresh -= delta;
        if (_untilRefresh <= 0)
        {
            _untilRefresh = RefreshSeconds;
            Refresh();
        }
        _overlay.QueueRedraw();
    }

    public override void _Draw() =>
        DrawRect(new Rect2(Vector2.Zero, Size).Grow(-FrameWidth / 2f), new Color("0d0a08"));

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } click:
                if (click.Pressed && !click.AltPressed && Online && hud.Match.Mode == PointerMode.Rally)
                {
                    hud.Match.OrderAt(ToWorld(click.Position));
                    AcceptEvent();
                    break;
                }
                _dragging = click.Pressed && !click.AltPressed;
                if (click.Pressed && Online)
                {
                    Vector2 world = ToWorld(click.Position);
                    if (click.AltPressed && hud.Session.LocalSeat >= 0)
                    {
                        int unitsPerPixel = WorldMath.TileSize / Hud.TilePixels;
                        hud.Session.SendBeacon((int)world.X * unitsPerPixel, (int)world.Y * unitsPerPixel);
                    }
                    else
                    {
                        hud.Match.CenterOn(world);
                    }
                }
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } click:
                if (click.Pressed && Online && hud.CanCommand)
                {
                    hud.Match.OrderAt(ToWorld(click.Position));
                }
                AcceptEvent();
                break;
            case InputEventMouseMotion motion when _dragging && Online:
                hud.Match.CenterOn(ToWorld(motion.Position));
                AcceptEvent();
                break;
        }
    }

    private Vector2 ToWorld(Vector2 position)
    {
        Vector2 tile = (position - _screen.Position - Origin) / PixelsPerTile;
        return tile.Clamp(Vector2.Zero, new Vector2(World.Width - 0.5f, World.Height - 0.5f)) * Hud.TilePixels;
    }

    private void Refresh()
    {
        Online = hud.RadarOnline;
        _emblem.GetParent<Control>().Visible = !Online;
        _screen.Visible = Online;
        if (Online)
        {
            _terrain.Position = Origin;
            _terrain.Size = new Vector2(World.Width, World.Height) * PixelsPerTile;
            _terrain.Refresh();
            _dots.QueueRedraw();
        }
        else
        {
            Player player = World.Players[hud.Seat];
            _emblem.Texture = HudStyle.Art($"factions/{player.Faction.Id}");
            _offline.Text = App.Loc.T(hud.HasRadar(hud.Seat) ? "hud.radar.no_power" : "hud.radar.missing");
        }
    }

    private void DrawDots()
    {
        PlayerView? view = hud.Seat >= 0 ? hud.Sim.View(hud.Seat) : null;
        float scale = PixelsPerTile;
        float dot = Mathf.Clamp(scale * 1.6f, 5, 6.5f);
        List<Building> buildings = [.. World.Buildings.Where(building => view is null || view.CanSee(building))];
        List<Unit> units = [.. World.Units.Where(unit => view is null || view.CanSee(unit))];

        // All outlines come first, so that a base or an army gets one outline around the whole group.
        foreach (Building building in buildings)
        {
            _dots.DrawStyleBox(_buildingOutline, Footprint(building).Grow(1.5f));
        }
        foreach (Building building in buildings)
        {
            _dots.DrawStyleBox(BuildingBox(World.Players[building.Owner].Color), Footprint(building));
        }
        foreach (Unit unit in units)
        {
            Disc(OnMap(unit.X, unit.Y), dot + 3, Outline);
        }
        foreach (Unit unit in units)
        {
            Disc(OnMap(unit.X, unit.Y), dot, PlayerColors.ColorOf(World.Players[unit.Owner].Color));
        }
        foreach (SandBeast beast in World.Beasts)
        {
            if (view is null ? beast.IsVisible : view.CanSee(beast))
            {
                Vector2 center = OnMap(beast.X, beast.Y);
                _dots.DrawArc(center, 6, 0, Mathf.Tau, 24, Outline, 4.5f, true);
                _dots.DrawArc(center, 6, 0, Mathf.Tau, 24, HudStyle.Warning, 2, true);
                Disc(center, 5, HudStyle.Warning);
            }
        }

        Rect2 Footprint(Building building) => new(
            Origin + new Vector2(building.TileX, building.TileY) * scale,
            new Vector2(building.Def.Width, building.Def.Height) * scale);

        void Disc(Vector2 center, float size, Color color) =>
            _dots.DrawTextureRect(_disc!, new Rect2(center - Vector2.One * size / 2, Vector2.One * size), false, color);
    }

    private Vector2 OnMap(int worldX, int worldY) =>
        Origin + new Vector2(worldX, worldY) * PixelsPerTile / WorldMath.TileSize;

    private StyleBoxFlat BuildingBox(int colorIndex)
    {
        if (!_buildingBoxes.TryGetValue(colorIndex, out StyleBoxFlat? box))
        {
            Color color = PlayerColors.ColorOf(colorIndex);
            box = _buildingBoxes[colorIndex] = HudStyle.Box(color.Darkened(0.12f), color.Lightened(0.3f), 1, PixelsPerTile < 3 ? 1 : 2, 0);
        }
        return box;
    }

    private void DrawOverlay()
    {
        float scale = PixelsPerTile / Hud.TilePixels;
        Rect2 camera = hud.Match.CameraView;
        DrawCamera(new Rect2(Origin + camera.Position * scale, camera.Size * scale));
        foreach ((Beacon beacon, double age) in _beacons)
        {
            Vector2 center = OnMap(beacon.X, beacon.Y);
            Color color = PlayerColors.OnDark(World.Players[beacon.Seat].Color);
            float phase = (float)(age % 1);
            _overlay.DrawArc(center, 4 + phase * 18, 0, Mathf.Tau, 32, new Color(color, 1 - phase), 3, true);
            _overlay.DrawCircle(center, 4, Outline, antialiased: true);
            _overlay.DrawCircle(center, 3, color, antialiased: true);
        }
    }

    /// <summary>Marks what the camera shows with four rounded corners and a faint line between them.</summary>
    private void DrawCamera(Rect2 view)
    {
        const float radius = 5;
        float arm = radius + Math.Min(view.Size.X, view.Size.Y) * 0.16f;
        var line = HudStyle.Box(new Color(1, 1, 1, 0.05f), new Color(1, 1, 1, 0.3f), 1, (int)radius, 0);
        _overlay.DrawStyleBox(line, view);

        Vector2 middle = view.GetCenter();
        foreach (Vector2 side in new Vector2[] { new(-1, -1), new(1, -1), new(1, 1), new(-1, 1) })
        {
            Vector2 corner = middle + view.Size / 2 * side;
            var bend = new Vector2[8];
            bend[0] = corner - new Vector2(side.X * arm, 0);
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.Pi / 2 * i / 5;
                bend[i + 1] = corner - side * radius + side * radius * new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            }
            bend[7] = corner - new Vector2(0, side.Y * arm);
            _overlay.DrawPolyline(bend, Outline, 4, true);
            _overlay.DrawPolyline(bend, HudStyle.Text, 2, true);
        }
    }

    /// <summary>Worn metal with rounded corners. It also covers the square corners of the picture.</summary>
    private void DrawFrame()
    {
        var all = new Rect2(Vector2.Zero, Size);
        Ring(all, new Color("0b0806"), FrameWidth + 2, 16);
        Ring(all.Grow(-1), HudStyle.Border, FrameWidth - 1, 15);
        Ring(all.Grow(-2), new Color("3a2d22"), FrameWidth - 3, 14);
        Ring(all.Grow(1 - FrameWidth), new Color(HudStyle.Accent, 0.55f), 1, 9);
        foreach (Vector2 side in new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) })
        {
            Vector2 bolt = new Vector2(8, 8) + (Size - new Vector2(16, 16)) * side;
            _frame.DrawCircle(bolt, 3.5f, new Color("140e0a"), antialiased: true);
            _frame.DrawCircle(bolt, 2.5f, HudStyle.Border.Lightened(0.15f), antialiased: true);
            _frame.DrawCircle(bolt - new Vector2(0.6f, 0.6f), 1, HudStyle.Muted, antialiased: true);
        }

        void Ring(Rect2 rect, Color color, int width, int corner)
        {
            StyleBoxFlat box = HudStyle.Box(color, color, width, corner, 0);
            box.DrawCenter = false;
            _frame.DrawStyleBox(box, rect);
        }
    }

    /// <summary>A light disc that takes the color it is drawn with. Units are drawn with it because hundreds of circles would be slow.</summary>
    private static ImageTexture MakeDisc()
    {
        const int size = 32;
        Image image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).Length();
                // Darker toward the edge, so that the units of a dense army can be told apart
                float light = Mathf.Lerp(1, 0.55f, Mathf.SmoothStep(size * 0.28f, size * 0.5f, distance));
                image.SetPixel(x, y, new Color(light, light, light, Mathf.Clamp(size / 2f - distance, 0, 1)));
            }
        }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private static Control Layer()
    {
        var layer = new Control { MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        layer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return layer;
    }
}
