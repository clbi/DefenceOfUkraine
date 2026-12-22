using Godot;
using Sandbreaker.Game.Match;

namespace Sandbreaker.Game.App;

/// <summary>First scene. Hands over to <see cref="App"/>.</summary>
public partial class Main : Node
{
    public override void _Ready() => Callable.From(Start).CallDeferred();

    private static void Start()
    {
        string[] args = OS.GetCmdlineUserArgs();
        string? game = Skirmish.Option(args, "--game");
        if (game is not null)
        {
            App.Instance.ChooseGame(GameEdition.Find(game) ?? throw new ArgumentException($"Unknown game '{game}'."));
        }
        if (Skirmish.IsRequested(args))
        {
            App.Instance.StartMatch(Skirmish.Create(App.Instance.Content, args));
            GD.Print("Skirmish started");
        }
        else if (game is not null)
        {
            App.Instance.ShowMainMenu();
        }
        else
        {
            App.Instance.ShowGameSelect();
        }
    }
}
