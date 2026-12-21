using Godot;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>The radar picture. Click to look, right click to give an order, Alt+click to mark for the team.</summary>
internal partial class Minimap(Hud hud) : Control
{
    private const double RefreshSeconds = 0.2;
    private const double BeaconSeconds = 6;

    private static readonly Color[] TerrainColors =
    [
        new("a8814f"), new("6b564a"), new("b9935c"), new("41332d"), new("a45fd8"), new("8ff0ea"),
    ];

    private readonly List<(Beacon Beacon, double Age)> _beacons = [];
    private readonly Control _dots = Layer();
    private readonly Control _overlay = Layer();
    private readonly TextureRect _emblem = HudStyle.Picture(null, 128, new Color(1, 1, 1, 0.55f));
    private readonly Label _offline = HudStyle.Label("", 18, HudStyle.Muted);
    private Image _image = null!;
    private ImageTexture _texture = null!;
    private byte[] _pixels = [];
    private double _untilRefresh;
    private bool _dragging;

    /// <summary>The radar works, or a spectator is watching.</summary>
    public bool Online { get; private set; }

    private World World => hud.World;
    private float PixelsPerTile => Math.Min(Size.X / World.Width, Size.Y / World.Height);
    private Vector2 Origin => (Size - new Vector2(World.Width, World.Height) * PixelsPerTile) / 2;

    public override void _Ready()
    {
        ClipContents = true;
        TextureFilter = TextureFilterEnum.Nearest;
        _pixels = new byte[World.CellCount * 3];
        _image = Image.CreateEmpty(World.Width, World.Height, false, Image.Format.Rgb8);
        _texture = ImageTexture.CreateFromImage(_image);

        _dots.Draw += DrawDots;
        _overlay.Draw += DrawOverlay;
        AddChild(_dots);
        AddChild(_overlay);

        var offline = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        _offline.HorizontalAlignment = HorizontalAlignment.Center;
        _emblem.TextureFilter = TextureFilterEnum.Linear;
        offline.AddChild(_emblem);
        offline.AddChild(_offline);
        AddChild(offline);
        offline.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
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

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Colors.Black);
        if (Online)
        {
            DrawTextureRect(_texture, new Rect2(Origin, new Vector2(World.Width, World.Height) * PixelsPerTile), false);
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } click:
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
        Vector2 tile = (position - Origin) / PixelsPerTile;
        return tile.Clamp(Vector2.Zero, new Vector2(World.Width - 0.5f, World.Height - 0.5f)) * Hud.TilePixels;
    }

    private void Refresh()
    {
        Online = hud.RadarOnline;
        _emblem.GetParent<Control>().Visible = !Online;
        _dots.Visible = _overlay.Visible = Online;
        if (Online)
        {
            PaintTerrain();
            _dots.QueueRedraw();
        }
        else
        {
            Player player = World.Players[hud.Seat];
            _emblem.Texture = HudStyle.Art($"factions/{player.Faction.Id}");
            _offline.Text = App.Loc.T(hud.HasRadar(hud.Seat) ? "hud.radar.no_power" : "hud.radar.missing");
        }
        QueueRedraw();
    }

    private void PaintTerrain()
    {
        PlayerView? view = hud.Seat >= 0 ? hud.Sim.View(hud.Seat) : null;
        for (int cell = 0, i = 0; cell < World.CellCount; cell++)
        {
            Color color = Colors.Black;
            if (view is null || view.IsExplored(cell))
            {
                Terrain terrain = World.Terrain[cell];
                bool harvested = terrain is Terrain.Crystal or Terrain.RichCrystal && !hud.Sim.IsCrystal(cell);
                color = World.Foundation[cell] != 0 ? new Color("8b8b88") : TerrainColors[harvested ? 0 : (int)terrain];
                if (view is not null && !view.IsVisible(cell))
                {
                    color = color.Darkened(0.5f);
                }
            }
            _pixels[i++] = (byte)color.R8;
            _pixels[i++] = (byte)color.G8;
            _pixels[i++] = (byte)color.B8;
        }
        _image.SetData(World.Width, World.Height, false, Image.Format.Rgb8, _pixels);
        _texture.Update(_image);
    }

    private void DrawDots()
    {
        PlayerView? view = hud.Seat >= 0 ? hud.Sim.View(hud.Seat) : null;
        float scale = PixelsPerTile;
        foreach (Building building in World.Buildings)
        {
            if (view is null || view.CanSee(building))
            {
                var size = new Vector2(building.Def.Width, building.Def.Height) * scale;
                Dot(Origin + new Vector2(building.TileX, building.TileY) * scale, size, building.Owner);
            }
        }
        var dot = new Vector2(4, 4);
        foreach (Unit unit in World.Units)
        {
            if (view is null || view.CanSee(unit))
            {
                Dot(Origin + new Vector2(unit.X, unit.Y) * scale / WorldMath.TileSize - dot / 2, dot, unit.Owner);
            }
        }
        foreach (SandBeast beast in World.Beasts)
        {
            if (view is null ? beast.IsVisible : view.CanSee(beast))
            {
                Vector2 center = Origin + new Vector2(beast.X, beast.Y) * scale / WorldMath.TileSize;
                _dots.DrawArc(center, 6, 0, Mathf.Tau, 16, Colors.Black, 4);
                _dots.DrawArc(center, 6, 0, Mathf.Tau, 16, HudStyle.Warning, 2);
            }
        }

        void Dot(Vector2 position, Vector2 size, int owner)
        {
            _dots.DrawRect(new Rect2(position - Vector2.One, size + new Vector2(2, 2)), new Color(0, 0, 0, 0.7f));
            _dots.DrawRect(new Rect2(position, size), PlayerColors.ColorOf(World.Players[owner].Color));
        }
    }

    private void DrawOverlay()
    {
        float scale = PixelsPerTile / Hud.TilePixels;
        Rect2 camera = hud.Match.CameraView;
        _overlay.DrawRect(new Rect2(Origin + camera.Position * scale, camera.Size * scale), Colors.White, false, 2);
        foreach ((Beacon beacon, double age) in _beacons)
        {
            Vector2 center = Origin + new Vector2(beacon.X, beacon.Y) * PixelsPerTile / WorldMath.TileSize;
            Color color = PlayerColors.OnDark(World.Players[beacon.Seat].Color);
            float phase = (float)(age % 1);
            _overlay.DrawArc(center, 4 + phase * 18, 0, Mathf.Tau, 24, new Color(color, 1 - phase), 3);
            _overlay.DrawCircle(center, 4, Colors.Black);
            _overlay.DrawCircle(center, 3, color);
        }
    }

    private static Control Layer()
    {
        var layer = new Control { MouseFilter = MouseFilterEnum.Ignore };
        layer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return layer;
    }
}
