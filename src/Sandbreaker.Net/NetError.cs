namespace Sandbreaker.Net;

/// <summary>Why a player could not join, or why a lobby or match closed.</summary>
public enum NetError
{
    None,
    /// <summary>The players run different versions of the game.</summary>
    VersionMismatch,
    /// <summary>The balance files differ.</summary>
    BalanceMismatch,
    /// <summary>The joining player does not have the chosen map, or another version of it.</summary>
    MapMismatch,
    LobbyFull,
    /// <summary>The match has already started, or the seat has been taken over.</summary>
    MatchInProgress,
    Kicked,
    /// <summary>The host closed the lobby or left the match.</summary>
    HostLeft,
    /// <summary>No answer from the host.</summary>
    ConnectionFailed,
    ConnectionLost,
    /// <summary>The other computer sent something that makes no sense.</summary>
    ProtocolError,
    /// <summary>The host plays the other game in the program.</summary>
    OtherGame,
}
