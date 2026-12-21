using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Game.Campaign;

/// <summary>Draws the regions of Ossara as pieces of a flattened globe and lets the player pick one.</summary>
public partial class PlanetMap : Control
{
    private const int Columns = 6;
    private const int Rows = 3;
    private const int EdgeParts = 6;
    private static readonly Color Sand = new("b98a55");
    private static readonly Color Border = new("2b1a14");

    private readonly Dictionary<string, Vector2[]> _shapes = [];
    private readonly Dictionary<string, Vector2> _centers = [];
    private readonly Dictionary<string, Color> _owners = [];
    private readonly Dictionary<string, int> _offers = [];
    private string _hovered = "";
    private double _time;

    public required CampaignProgress Progress { get; init; }

    /// <summary>Mission number of the marked region, or 0.</summary>
    public int Selected { get; set; }
    public event Action<int>? Chosen;

    public override void _Ready()
    {
        CampaignData data = CampaignGame.Data;
        foreach (string faction in CampaignData.Factions)
        {
            _owners[data.Home(faction).Id] = ColorOf(faction);
        }
        foreach (int number in Progress.Won)
        {
            _owners[data.MissionDef(Progress.Faction, number).Region] = ColorOf(Progress.Faction);
        }
        foreach (int number in Progress.Available(data))
        {
            _offers[data.MissionDef(Progress.Faction, number).Region] = number;
        }
        MouseExited += () => _hovered = "";
        Resized += Layout;
        Layout();
    }

    private static Color ColorOf(string faction) => PlayerPalette.Entries[ScenarioSetup.ColorOf(faction)].Color;

    private void Layout()
    {
        foreach (CampaignRegion region in CampaignGame.Data.Regions)
        {
            var shape = new List<Vector2>();
            int column = region.Column, row = region.Row;
            Edge(new(column, row), new(column + 1, row));
            Edge(new(column + 1, row), new(column + 1, row + 1));
            Edge(new(column + 1, row + 1), new(column, row + 1));
            Edge(new(column, row + 1), new(column, row));
            _shapes[region.Id] = [.. shape];
            _centers[region.Id] = shape.Aggregate(Vector2.Zero, (sum, point) => sum + point) / shape.Count;

            void Edge(Vector2I from, Vector2I to)
            {
                for (int i = 0; i < EdgeParts; i++)
                {
                    shape.Add(Project(Along(from, to, i)));
                }
            }
        }
        QueueRedraw();
    }

    /// <summary>A point on a ragged border. Both neighbours get the same points, in opposite order.</summary>
    private static Vector2 Along(Vector2I from, Vector2I to, int part)
    {
        bool forward = from.X < to.X || from.Y < to.Y;
        (Vector2I low, Vector2I high) = forward ? (from, to) : (to, from);
        int step = forward ? part : EdgeParts - part;
        Vector2 point = Corner(low).Lerp(Corner(high), step / (float)EdgeParts);
        bool outside = low.X == high.X ? low.X is 0 or Columns : low.Y is 0 or Rows;
        if (outside || step is 0 or EdgeParts)
        {
            return point;
        }
        return point + new Vector2(Noise(low.X * 31 + step, high.Y * 17 + high.X), Noise(low.Y * 23 + step, high.X * 13 + high.Y)) * 0.05f;
    }

    private static Vector2 Corner(Vector2I at)
    {
        var point = new Vector2(at.X, at.Y);
        if (at.X is > 0 and < Columns)
        {
            point.X += Noise(at.X, at.Y) * 0.16f;
        }
        if (at.Y is > 0 and < Rows)
        {
            point.Y += Noise(at.Y + 40, at.X) * 0.14f;
        }
        return point;
    }

    /// <summary>-1 to 1, always the same for the same input.</summary>
    private static float Noise(int x, int y)
    {
        float value = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.547f;
        return (value - Mathf.Floor(value)) * 2 - 1;
    }

    /// <summary>Bends the grid into an oval globe that fits the control.</summary>
    private Vector2 Project(Vector2 grid)
    {
        float y = grid.Y / Rows * 2 - 1;
        float x = grid.X / Columns * 2 - 1;
        float width = Mathf.Sqrt(1 - y * y * 0.62f);
        float height = Mathf.Min(Size.Y, Size.X * 0.6f) / 2 - 8;
        return Size / 2 + new Vector2(x * width * (Size.X / 2 - 8), Mathf.Sin(y * 1.25f) / Mathf.Sin(1.25f) * height);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin((float)_time * 3);
        foreach ((string id, Vector2[] shape) in _shapes)
        {
            Color fill = _owners.TryGetValue(id, out Color owner) ? Sand.Lerp(owner, 0.6f) : Sand;
            if (_offers.TryGetValue(id, out int number))
            {
                fill = Sand.Lerp(MenuTheme.Accent, 0.35f + 0.35f * pulse);
                if (number == Selected)
                {
                    fill = MenuTheme.Accent.Lightened(0.35f);
                }
                else if (id == _hovered)
                {
                    fill = MenuTheme.Accent.Lightened(0.15f);
                }
            }
            DrawColoredPolygon(shape, fill);
        }
        foreach ((string id, Vector2[] shape) in _shapes)
        {
            DrawPolyline([.. shape, shape[0]], Border, 3, true);
        }
        foreach ((string id, int number) in _offers)
        {
            Vector2[] shape = _shapes[id];
            DrawPolyline([.. shape, shape[0]], number == Selected ? Colors.White : MenuTheme.Accent, number == Selected ? 5 : 3, true);
        }
        Font font = GetThemeDefaultFont();
        foreach ((string id, Vector2 center) in _centers)
        {
            const int size = 21;
            string[] words = Loc.T($"campaign.region.{id}").Split(' ');
            string[] lines = words.Length > 2 ? [string.Join(' ', words[..^1]), words[^1]] : words;
            for (int i = 0; i < lines.Length; i++)
            {
                float width = font.GetStringSize(lines[i], HorizontalAlignment.Left, -1, size).X;
                var at = new Vector2(center.X - width / 2, center.Y + (i - lines.Length / 2f) * 25 + 20);
                DrawStringOutline(font, at, lines[i], HorizontalAlignment.Left, -1, size, 7, Border);
                DrawString(font, at, lines[i], HorizontalAlignment.Left, -1, size, MenuTheme.Text);
            }
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouse mouse)
        {
            _hovered = _shapes.FirstOrDefault(item => Geometry2D.IsPointInPolygon(mouse.Position, item.Value)).Key ?? "";
            MouseDefaultCursorShape = _offers.ContainsKey(_hovered) ? CursorShape.PointingHand : CursorShape.Arrow;
        }
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _offers.TryGetValue(_hovered, out int number))
        {
            GameAudio.Instance.Play("ui_click");
            Chosen?.Invoke(number);
        }
    }
}
