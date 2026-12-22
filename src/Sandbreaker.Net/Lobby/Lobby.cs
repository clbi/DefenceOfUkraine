namespace Sandbreaker.Net;

/// <summary>
/// The room where players gather before a match. The host decides what is true; clients ask for
/// changes and show the state that comes back.
/// </summary>
public abstract class Lobby
{
    private double _countdownAge;

    protected Lobby(GameContext context) => Context = context;

    protected GameContext Context { get; }

    /// <summary>True when the lobby is over, because of an error, <see cref="Leave"/> or a started match.</summary>
    protected bool IsOver { get; private set; }

    public abstract bool IsHost { get; }

    /// <summary>The seat of this player, or -1 until the host has let them in.</summary>
    public int LocalSeat { get; protected set; } = -1;
    public LobbyState State { get; protected set; } = new();
    public StartProblem StartProblem => State.FindStartProblem(Context.Data.Rules.Teams);

    /// <summary>Seconds until the match starts, or null when not everyone is ready.</summary>
    public double? CountdownSeconds => State.CountdownMilliseconds < 0
        ? null
        : Math.Max(0, State.CountdownMilliseconds / 1000.0 - _countdownAge);

    /// <summary>Something in <see cref="State"/> changed.</summary>
    public event Action? Changed;
    public event Action<LobbyChat>? ChatReceived;

    /// <summary>The player could not join or was disconnected. The lobby is of no more use.</summary>
    public event Action<NetError>? Closed;

    /// <summary>The match begins. The lobby is of no more use.</summary>
    public event Action<IMatchSession>? MatchStarted;

    public abstract void SetName(string name);

    /// <summary>Asks for a color. When another seat has it, the two seats swap.</summary>
    public void SetColor(int color) => RequestChange(SeatField.Color, color);
    public void SetFaction(int faction) => RequestChange(SeatField.Faction, faction);
    public void SetTeam(int team) => RequestChange(SeatField.Team, team);

    /// <summary>Asks for a start position. When another seat has it, the two seats swap.</summary>
    public void SetStartPosition(int position) => RequestChange(SeatField.StartPosition, position);
    public void SetReady(bool ready) => RequestChange(SeatField.Ready, ready ? 1 : 0);
    public abstract void SendChat(string text);

    /// <summary>Call every frame with the time since the last call.</summary>
    public void Update(double deltaSeconds)
    {
        if (IsOver)
        {
            return;
        }
        _countdownAge += deltaSeconds;
        OnUpdate(deltaSeconds);
    }

    public void Leave()
    {
        if (!IsOver)
        {
            IsOver = true;
            OnLeave();
        }
    }

    internal abstract void RequestChange(SeatField field, int value);
    protected abstract void OnUpdate(double deltaSeconds);
    protected abstract void OnLeave();

    protected void RaiseChanged()
    {
        _countdownAge = 0;
        Changed?.Invoke();
    }

    protected void RaiseChat(int seat, string text)
    {
        if ((uint)seat < (uint)State.Seats.Length)
        {
            ChatReceived?.Invoke(new LobbyChat(seat, State.Settings.Seats[seat].Name, text));
        }
    }

    protected void Close(NetError error)
    {
        if (!IsOver)
        {
            IsOver = true;
            Closed?.Invoke(error);
        }
    }

    protected void BeginMatch(IMatchSession session)
    {
        IsOver = true;
        MatchStarted?.Invoke(session);
    }
}
