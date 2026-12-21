using Godot;
using Sandbreaker.Net;

namespace Sandbreaker.Game.Match;

/// <summary>Draws a running match and turns input into commands.</summary>
public partial class MatchScreen : Node2D
{
    public required IMatchSession Session { get; init; }

    public override void _Process(double delta) => Session.Update(delta);
}
