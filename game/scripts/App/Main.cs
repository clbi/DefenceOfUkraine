using Godot;

namespace Sandbreaker.Game.App;

/// <summary>First scene. Hands over to <see cref="App"/>.</summary>
public partial class Main : Node
{
    public override void _Ready() => App.Instance.CallDeferred(App.MethodName.ShowMainMenu);
}
