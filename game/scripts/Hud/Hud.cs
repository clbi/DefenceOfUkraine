using Godot;

namespace Sandbreaker.Game.Hud;

/// <summary>Everything drawn on top of the map during a match. The match screen adds one.</summary>
public partial class Hud : CanvasLayer
{
    public required IMatchControl Match { get; init; }

    /// <summary>Width of the sidebar on the right in canvas units.</summary>
    public float SidebarWidth => 320;

    /// <summary>The player is writing a chat message. Ignore map hotkeys.</summary>
    public bool IsTyping { get; private set; }

    /// <summary>A menu or the results cover the map. Ignore map hotkeys and edge scrolling.</summary>
    public bool IsModal { get; private set; }
}
