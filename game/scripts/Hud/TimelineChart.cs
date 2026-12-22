using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Hud;

/// <summary>One line per player over the length of the match. Hover to read the values.</summary>
internal partial class TimelineChart(Hud hud) : Control
{
    private const int FontSize = 15;
    private const int Lines = 4;
    private const float LabelHeight = 24;

    // Room for the numbers on the left, the names on the right and the time below.
    private const float Left = 76;
    private const float Right = 230;
    private const float Top = 12;
    private const float Bottom = 30;

    private Player[] _players = [];
    private Func<StatSample, int> _value = sample => sample.Credits;
    private int _endTick = 1;
    private int _maximum = 1;
    private float? _hoverX;

    private Rect2 Plot => new(Left, Top, Size.X - Left - Right, Size.Y - Top - Bottom);

    public override void _Ready()
    {
        MouseExited += () =>
        {
            _hoverX = null;
            QueueRedraw();
        };
    }

    public void Show(IEnumerable<Player> players, Func<StatSample, int> value)
    {
        _players = [.. players.Where(player => player.Stats.Timeline.Count > 0)];
        _value = value;
        _endTick = Math.Max(1, _players.Select(player => player.Stats.Timeline[^1].Tick).DefaultIfEmpty(1).Max());
        int top = _players.SelectMany(player => player.Stats.Timeline).Select(value).DefaultIfEmpty(0).Max();
        _maximum = Lines * NiceStep(top / (float)Lines);
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            _hoverX = Plot.HasPoint(motion.Position) ? motion.Position.X : null;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        Font font = GetThemeDefaultFont();
        Rect2 plot = Plot;
        if (_players.Length == 0)
        {
            DrawString(font, new Vector2(0, Size.Y / 2), Loc.T("hud.results.no_timeline"),
                HorizontalAlignment.Center, Size.X, 18, HudStyle.Muted);
            return;
        }
        DrawAxes(font, plot);
        foreach (Player player in _players)
        {
            Vector2[] points = [.. player.Stats.Timeline.Select(sample => PointOf(sample, plot))];
            if (points.Length > 1)
            {
                DrawPolyline(points, HudStyle.Panel, 5, true);
                DrawPolyline(points, PlayerColors.OnDark(player.Color), 2.5f, true);
            }
        }
        DrawNames(font, plot);
        if (_hoverX is float x)
        {
            DrawHover(font, plot, x);
        }
    }

    private void DrawAxes(Font font, Rect2 plot)
    {
        for (int i = 0; i <= Lines; i++)
        {
            float y = plot.End.Y - plot.Size.Y * i / Lines;
            DrawLine(new Vector2(plot.Position.X, y), new Vector2(plot.End.X, y), new Color(HudStyle.Border, i == 0 ? 1 : 0.45f), 1);
            DrawString(font, new Vector2(0, y + 5), $"{_maximum / Lines * i:N0}", HorizontalAlignment.Right, Left - 10, FontSize, HudStyle.Muted);
        }
        const int ticks = 5;
        for (int i = 0; i <= ticks; i++)
        {
            float x = plot.Position.X + plot.Size.X * i / ticks;
            string time = HudStyle.Clock((int)((long)_endTick * i / ticks));
            DrawString(font, new Vector2(x - 40, Size.Y - 6), time, HorizontalAlignment.Center, 80, FontSize, HudStyle.Muted);
        }
    }

    /// <summary>Names at the end of the lines, pushed apart where they would overlap.</summary>
    private void DrawNames(Font font, Rect2 plot)
    {
        (Player Player, Vector2 End)[] ends =
            [.. _players.Select(player => (player, PointOf(player.Stats.Timeline[^1], plot))).OrderBy(end => end.Item2.Y)];
        float[] rows = [.. ends.Select(end => end.End.Y)];
        for (int i = 1; i < rows.Length; i++)
        {
            rows[i] = Math.Max(rows[i], rows[i - 1] + LabelHeight);
        }
        float overflow = rows[^1] - plot.End.Y;
        for (int i = rows.Length - 1; i >= 0 && overflow > 0; i--)
        {
            rows[i] = Math.Min(rows[i], plot.End.Y - (rows.Length - 1 - i) * LabelHeight);
        }
        for (int i = 0; i < ends.Length; i++)
        {
            (Player player, Vector2 end) = ends[i];
            DrawMarker(end, player.Color);
            float x = plot.End.X + 14;
            DrawSymbol(new Vector2(x + 8, rows[i]), player.Color);
            DrawString(font, new Vector2(x + 22, rows[i] + 6), hud.NameOf(player), HorizontalAlignment.Left, Right - 40, 16, HudStyle.Text);
        }
    }

    private void DrawHover(Font font, Rect2 plot, float x)
    {
        int tick = (int)((x - plot.Position.X) / plot.Size.X * _endTick);
        (Player Player, StatSample Sample)[] rows =
        [
            .. _players
                .Select(player => (Player: player, Sample: player.Stats.Timeline.MinBy(sample => Math.Abs(sample.Tick - tick))!))
                .OrderByDescending(row => _value(row.Sample)),
        ];
        float lineX = PointOf(rows.MinBy(row => Math.Abs(row.Sample.Tick - tick)).Sample, plot).X;
        DrawLine(new Vector2(lineX, plot.Position.Y), new Vector2(lineX, plot.End.Y), HudStyle.Muted, 1);
        foreach ((Player player, StatSample sample) in rows)
        {
            DrawMarker(PointOf(sample, plot), player.Color);
        }

        var size = new Vector2(300, 34 + rows.Length * LabelHeight);
        float left = lineX + 14 + size.X > plot.End.X ? lineX - 14 - size.X : lineX + 14;
        var box = new Rect2(new Vector2(left, plot.Position.Y + 6), size);
        DrawRect(box, new Color(HudStyle.Panel, 0.95f));
        DrawRect(box, HudStyle.Border, false, 1);
        DrawString(font, box.Position + new Vector2(12, 21), HudStyle.Clock(rows[0].Sample.Tick), fontSize: FontSize, modulate: HudStyle.Muted);
        for (int i = 0; i < rows.Length; i++)
        {
            Vector2 at = box.Position + new Vector2(12, 30 + (i + 0.5f) * LabelHeight);
            DrawSymbol(at + new Vector2(8, 0), rows[i].Player.Color);
            DrawString(font, at + new Vector2(22, 6), hud.NameOf(rows[i].Player), HorizontalAlignment.Left, 168, 16, HudStyle.Text);
            DrawString(font, at + new Vector2(192, 6), $"{_value(rows[i].Sample):N0}", HorizontalAlignment.Right, 84, 16, HudStyle.Text);
        }
    }

    private void DrawMarker(Vector2 point, int color)
    {
        DrawCircle(point, 6, HudStyle.Panel);
        DrawCircle(point, 4.5f, PlayerColors.OnDark(color));
    }

    private void DrawSymbol(Vector2 center, int color) =>
        DrawTextureRect(PlayerColors.SymbolOf(color), new Rect2(center - new Vector2(10, 10), new Vector2(20, 20)), false, PlayerColors.OnDark(color));

    private Vector2 PointOf(StatSample sample, Rect2 plot) => new(
        plot.Position.X + plot.Size.X * sample.Tick / _endTick,
        plot.End.Y - plot.Size.Y * _value(sample) / _maximum);

    /// <summary>The next round number for the distance between two lines.</summary>
    private static int NiceStep(float step)
    {
        for (int power = 1; ; power *= 10)
        {
            foreach (int step10 in new[] { 10, 15, 20, 25, 30, 40, 50, 60, 80 })
            {
                if (step10 * power % 10 == 0 && step10 * power / 10 >= step)
                {
                    return step10 * power / 10;
                }
            }
        }
    }
}
