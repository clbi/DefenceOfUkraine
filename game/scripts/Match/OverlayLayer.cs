using Godot;
using Sandbreaker.Game.Hud;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Drawn above the fog: selection, health, orders, beacons and the building being placed.</summary>
public partial class OverlayLayer(
    IMatchSession session, Sight sight, Motion motion, Selection selection, OrderPlanner planner, MatchInput input, EffectList markers) : Node2D
{
    private const float BeaconSeconds = 6;
    private const float SymbolScale = 0.36f;
    private const float TilePixels = TerrainView.TilePixels;
    private static readonly Color BoxColor = new(1, 1, 1, 0.9f);
    private static readonly Color Dark = new(0, 0, 0, 0.75f);
    private static readonly Color NoFoundation = new(1, 0.75f, 0.3f);

    private readonly ArtLibrary _art = ArtLibrary.Instance;
    private readonly SpriteBatch _batch = new(ArtLibrary.Instance);
    private readonly List<(Vector2 Place, Color Color, float Until)> _beacons = [];
    private float _time;
    private float _unit = 1;

    public override void _Ready() => SpriteBatch.Prepare(this, _art.Filter);

    private World World => session.Simulation.World;

    public void AddBeacon(Vector2 place, Color color) => _beacons.Add((place, color, _time + BeaconSeconds));

    /// <param name="screenUnit">World pixels per screen unit, to keep lines equally thin at every zoom.</param>
    public void Refresh(Rect2 view, float screenUnit, double delta)
    {
        _time += (float)delta;
        _unit = screenUnit;
        _batch.Area = view;
        _beacons.RemoveAll(beacon => beacon.Until < _time);
        QueueRedraw();
    }

    public override void _Draw()
    {
        _batch.Clear();
        DrawRally();
        foreach (int id in selection.Ids)
        {
            DrawFrame(id, true);
        }
        if (World.FindBuilding(input.Selling) is { } sold)
        {
            Vector2 size = new Vector2(sold.Def.Width, sold.Def.Height) * TilePixels;
            var ground = new Rect2(Motion.ToPixels(sold.CenterX, sold.CenterY) - size / 2, size);
            _batch.AddRect(ground, HudStyle.Danger with { A = 0.2f });
            _batch.AddOutline(ground, 2 * _unit, HudStyle.Danger);
        }
        if (input.Hovered != 0 && !selection.Contains(input.Hovered))
        {
            DrawFrame(input.Hovered, false);
        }
        markers.Draw(_batch, EffectLayer.High);
        Sprite ping = _art.Markers["ping"];
        foreach ((Vector2 place, Color color, float until) in _beacons)
        {
            _batch.Add(ping, ping.FrameAt(_time), place, 0, color with { A = Math.Min(1, until - _time) }, Math.Max(1, _unit));
        }
        if (input.PointerWorld is { } pointer)
        {
            if (input.Mode == PointerMode.Place)
            {
                DrawPlacement();
            }
            else if (input.Mode == PointerMode.Dig)
            {
                DrawTrench();
            }
            else if (input.Mode == PointerMode.PalaceTarget && session.LocalSeat >= 0
                && World.Players[session.LocalSeat].Faction.PalacePower.WeaponDef is { } warhead)
            {
                _batch.AddCircle(pointer, (warhead.SplashRadius + warhead.Inaccuracy) * Motion.WorldToPixels, 2 * _unit, new Color(1, 0.3f, 0.2f, 0.8f));
            }
        }
        if (input.DragBox is { } box)
        {
            _batch.AddRect(box, new Color(1, 1, 1, 0.1f));
            _batch.AddOutline(box, 1.5f * _unit, BoxColor);
        }
        _batch.Flush(this);
    }

    private void DrawFrame(int id, bool selected)
    {
        if (World.FindUnit(id) is { } unit)
        {
            if (!unit.IsCarried)
            {
                float radius = Selection.RadiusOf(unit.Def);
                DrawFrame(motion.PositionOf(unit), new Vector2(radius, radius), Math.Max(radius, _art.Units[unit.Def.Id].Height - motion.SunkOf(unit)), unit.Health, unit.MaxHealth, unit.Owner, selected);
                if (unit.Def.IsHarvester && unit.Owner == session.LocalSeat)
                {
                    DrawBar(motion.PositionOf(unit) + new Vector2(0, radius + 5), radius * 2, (float)unit.Cargo / unit.Def.CargoCapacity, new Color(0.72f, 0.45f, 1));
                }
            }
        }
        else if (World.FindBuilding(id) is { } building)
        {
            Vector2 half = new Vector2(building.Def.Width, building.Def.Height) * (TilePixels / 2);
            float height = _art.Buildings.TryGetValue(building.Def.Id, out Sprite? sprite) ? Math.Max(half.Y, sprite.Height) : half.Y;
            DrawFrame(Motion.ToPixels(building.CenterX, building.CenterY), half, height, building.Health, building.MaxHealth, building.Owner, selected);
        }
    }

    /// <summary>Corners around a selected thing, with its health and the symbol of its owner above.</summary>
    /// <param name="height">How far up from the center the thing reaches.</param>
    private void DrawFrame(Vector2 center, Vector2 half, float height, int health, int maxHealth, int owner, bool selected)
    {
        // The frame goes around the picture, from the ground in front to the top.
        center.Y -= (height - half.Y) / 2;
        half.Y = (height + half.Y) / 2;
        if (selected)
        {
            Sprite corner = _art.Markers["selection_corner"];
            Vector2 inset = half - corner.Size / 2 + new Vector2(2, 2);
            for (int i = 0; i < 4; i++)
            {
                // Clockwise from the top left, each corner turned a quarter more.
                Vector2 side = new(i is 0 or 3 ? -1 : 1, i < 2 ? -1 : 1);
                _batch.Add(corner, 0, center + inset * side, i * MathF.PI / 2, Colors.White);
            }
        }
        float share = maxHealth > 0 ? (float)health / maxHealth : 0;
        Vector2 bar = center - new Vector2(0, half.Y + 5);
        DrawBar(bar, half.X * 2, share, share > 0.5f ? new Color(0.35f, 0.9f, 0.35f) : share > 0.25f ? new Color(1, 0.8f, 0.2f) : new Color(1, 0.3f, 0.2f));
        int color = World.Players[owner].Color % _art.PlayerSymbols.Count;
        Vector2 symbol = bar - new Vector2(half.X + 9, 0);
        _batch.Add(_art.PlayerSymbols[color], 0, symbol + new Vector2(0.7f, 0.7f), 0, Dark, SymbolScale);
        _batch.Add(_art.PlayerSymbols[color], 0, symbol, 0, _art.PlayerColor(color), SymbolScale);
    }

    private void DrawBar(Vector2 center, float width, float share, Color color)
    {
        Vector2 corner = center - new Vector2(width / 2, 2);
        _batch.AddRect(new Rect2(corner - Vector2.One, new Vector2(width + 2, 5)), Dark);
        _batch.AddRect(new Rect2(corner, new Vector2(width * Mathf.Clamp(share, 0, 1), 3)), color);
    }

    private void DrawRally()
    {
        if (selection.OwnBuilding is not { } factory || !planner.HasRally(factory.Def))
        {
            return;
        }
        Vector2I? aimed = input.Mode == PointerMode.Rally && input.PointerWorld is { } pointer ? Motion.ToTile(pointer) : null;
        if (aimed is null && factory.RallyCell < 0)
        {
            return;
        }
        Vector2I tile = aimed ?? new Vector2I(World.CellX(factory.RallyCell), World.CellY(factory.RallyCell));
        Vector2 from = Motion.ToPixels(factory.CenterX, factory.CenterY);
        Vector2 to = (tile + new Vector2(0.5f, 0.5f)) * TilePixels;
        Color color = _art.PlayerColor(World.Players[factory.Owner].Color);
        _batch.AddLine(from, to, 1.5f * _unit, color with { A = 0.7f });
        _batch.AddWithTeam(_art.Markers["rally_flag"], 0, to, 0, Colors.White, color);
    }

    private void DrawTrench()
    {
        foreach (int cell in input.Trench)
        {
            bool allowed = sight.IsExplored(cell) && (session.Simulation.CanDig(cell) || session.Simulation.IsTrench(cell));
            Vector2 center = new Vector2(World.CellX(cell) + 0.5f, World.CellY(cell) + 0.5f) * TilePixels;
            _batch.Add(_art.Markers[allowed ? "placement_valid" : "placement_invalid"], 0, center, 0, Colors.White);
        }
    }

    private void DrawPlacement()
    {
        BuildingDef def = input.Placing!;
        Vector2I tile = input.PlacingTile;
        bool allowed = session.LocalSeat >= 0 && session.Simulation.CanPlace(session.LocalSeat, def, tile.X, tile.Y);
        Vector2 corner = new Vector2(tile.X, tile.Y) * TilePixels;
        Vector2 center = corner + new Vector2(def.Width, def.Height) * (TilePixels / 2);
        if (_art.Buildings.TryGetValue(def.Id, out Sprite? picture) && def.Role != BuildingRole.Wall)
        {
            _batch.Add(picture, 0, center, 0, new Color(1, 1, 1, 0.6f));
        }
        Sprite marker = _art.Markers[allowed ? "placement_valid" : "placement_invalid"];
        for (int y = 0; y < def.Height; y++)
        {
            for (int x = 0; x < def.Width; x++)
            {
                // Tiles that would leave the building without a foundation are tinted as a warning.
                bool bare = allowed && def.NeedsFoundation && World.InBounds(tile.X + x, tile.Y + y)
                    && World.Foundation[World.CellOf(tile.X + x, tile.Y + y)] == 0;
                _batch.Add(marker, 0, corner + new Vector2(x + 0.5f, y + 0.5f) * TilePixels, 0, bare ? NoFoundation : Colors.White);
            }
        }
        if (def.WeaponDef is { } weapon)
        {
            _batch.AddCircle(center, weapon.Range * Motion.WorldToPixels, 1.5f * _unit, new Color(1, 1, 1, 0.5f));
        }
    }
}
