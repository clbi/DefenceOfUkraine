using Godot;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Match;

/// <summary>Darkens what the player does not see now and hides what was never explored.</summary>
public partial class FogView : Node2D
{
    private readonly World _world;
    private readonly Sight _sight;
    private readonly byte[] _shown;
    private readonly bool[] _dirty;
    private readonly TileMapLayer _fog;
    private readonly TileMapLayer _shroud;

    public FogView(World world, Sight sight)
    {
        _world = world;
        _sight = sight;
        _shown = new byte[world.CellCount];
        _dirty = new bool[(world.Width + 1) * (world.Height + 1)];
        _fog = TerrainView.AddLayer(this, true, "fog");
        _shroud = TerrainView.AddLayer(this, true, "shroud");
        Array.Fill(_dirty, true);
        Refresh();
    }

    public void Refresh()
    {
        Visible = !_sight.SeesAll;
        if (_sight.SeesAll)
        {
            return;
        }
        byte[] vision = _world.Players[_sight.Seat].Vision;
        int stride = _world.Width + 1;
        for (int cell = 0; cell < _shown.Length; cell++)
        {
            if (_shown[cell] != vision[cell])
            {
                _shown[cell] = vision[cell];
                int corner = _world.CellY(cell) * stride + _world.CellX(cell);
                _dirty[corner] = _dirty[corner + 1] = _dirty[corner + stride] = _dirty[corner + stride + 1] = true;
            }
        }
        for (int corner = 0; corner < _dirty.Length; corner++)
        {
            if (_dirty[corner])
            {
                _dirty[corner] = false;
                int x = corner % stride, y = corner / stride;
                TerrainView.SetDualTile(_fog, _world, x, y, 0, cell => _shown[cell] != Player.Visible);
                TerrainView.SetDualTile(_shroud, _world, x, y, 0, cell => _shown[cell] == Player.Unexplored);
            }
        }
    }
}
