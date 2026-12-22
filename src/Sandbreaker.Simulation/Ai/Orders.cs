using Sandbreaker.Simulation.Commands;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Simulation.Ai;

/// <summary>Writes the commands of one computer opponent.</summary>
internal sealed class Orders(int seat, List<GameCommand> output)
{
    /// <summary>Gives the order to all units at once. Does nothing for an empty list.</summary>
    public void Send(CommandType type, IReadOnlyList<Unit> units, TilePoint tile = default, int target = 0)
    {
        for (int i = 0; i < units.Count; i += GameCommand.MaxUnits)
        {
            IEnumerable<int> ids = units.Skip(i).Take(GameCommand.MaxUnits).Select(unit => unit.Id);
            output.Add(GameCommand.Units(type, seat, ids, tile.X, tile.Y, target));
        }
    }

    public void Send(CommandType type, Unit unit, TilePoint tile = default, int target = 0) =>
        output.Add(GameCommand.Units(type, seat, [unit.Id], tile.X, tile.Y, target));

    public void Dig(IReadOnlyList<Unit> engineers, TilePoint from, int toCell)
    {
        if (engineers.Count > 0)
        {
            GameCommand command = GameCommand.Units(CommandType.Dig, seat, engineers.Select(unit => unit.Id), from.X, from.Y);
            command.Amount = toCell;
            output.Add(command);
        }
    }

    public void Produce(CommandType type, Definition item, TilePoint tile = default) =>
        output.Add(GameCommand.Production(type, seat, item.Index, tile.X, tile.Y));

    public void Use(CommandType type, Building building, TilePoint tile = default) =>
        output.Add(GameCommand.Building(type, seat, building.Id, tile.X, tile.Y));

    public void FirePalace(TilePoint tile) =>
        output.Add(new GameCommand { Type = CommandType.FirePalace, Seat = seat, X = tile.X, Y = tile.Y });
}
