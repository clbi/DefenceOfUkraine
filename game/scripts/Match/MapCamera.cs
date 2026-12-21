using Godot;
using Sandbreaker.Game.App;

namespace Sandbreaker.Game.Match;

/// <summary>
/// Looks at the map. <see cref="Focus"/> is the world position in the middle of the part of the
/// screen that the sidebar leaves free.
/// </summary>
public partial class MapCamera : Camera2D
{
    private const float MinZoom = 0.5f;
    private const float MaxZoom = 3f;
    private const float StartZoom = 1.5f;
    private const float ZoomStep = 1.15f;
    private const float EdgeSize = 6;
    private const float PanSpeed = 1100;

    private float _shake;
    private float _targetZoom = StartZoom;
    private Vector2 _zoomAnchor;
    private bool _mouseInWindow = true;

    /// <summary>Map size in world pixels.</summary>
    public Vector2 MapSize { get; set; }

    /// <summary>Width of the sidebar in screen units.</summary>
    public float SidebarWidth { get; set; }

    public Vector2 Focus { get; private set; }

    private float ZoomLevel => Zoom.X;
    private Vector2 ScreenSize => GetViewportRect().Size;
    private Vector2 FreeCenter => new((ScreenSize.X - SidebarWidth) / 2, ScreenSize.Y / 2);

    /// <summary>The part of the map on the screen, without what the sidebar covers.</summary>
    public Rect2 View
    {
        get
        {
            Vector2 size = new Vector2(ScreenSize.X - SidebarWidth, ScreenSize.Y) / ZoomLevel;
            return new Rect2(Focus - size / 2, size);
        }
    }

    public Vector2 ToWorld(Vector2 screen) => Focus + (screen - FreeCenter) / ZoomLevel;

    /// <summary>Length in world pixels of one screen unit.</summary>
    public float ScreenUnit => 1 / ZoomLevel;

    public void CenterOn(Vector2 world)
    {
        // Looking somewhere else ends a zoom that is still moving towards the pointer.
        SetZoomLevel(_targetZoom);
        MoveTo(world);
    }

    /// <summary>Zooms in or out while the point under the pointer stays where it is.</summary>
    public void ZoomBy(int steps, Vector2 pointer)
    {
        _targetZoom = Mathf.Clamp(_targetZoom * MathF.Pow(ZoomStep, steps), MinZoom, MaxZoom);
        _zoomAnchor = pointer;
    }

    /// <summary>Shakes the picture for a moment. Around 1 is a large explosion in view.</summary>
    public void Shake(float strength) => _shake = Math.Min(Math.Max(_shake, strength * 5), 9);

    public void Drag(Vector2 screenDistance) => MoveTo(Focus - screenDistance / ZoomLevel);

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseEnter)
        {
            _mouseInWindow = true;
        }
        else if (what == NotificationWMMouseExit)
        {
            _mouseInWindow = false;
        }
    }

    /// <summary>Moves the camera for this frame and returns the direction it scrolls at the screen edge.</summary>
    public Vector2I Advance(float delta, bool allowKeys, bool allowEdges)
    {
        if (!Mathf.IsEqualApprox(ZoomLevel, _targetZoom, 0.001f))
        {
            Vector2 before = ToWorld(_zoomAnchor);
            SetZoomLevel(Mathf.Lerp(ZoomLevel, _targetZoom, 1 - MathF.Exp(-18 * delta)));
            Focus += before - ToWorld(_zoomAnchor);
        }

        _shake = Math.Max(0, _shake - 22 * delta);
        Offset = _shake > 0 ? Vector2.FromAngle((float)GD.RandRange(0, Math.Tau)) * _shake / ZoomLevel : Vector2.Zero;

        Vector2I edge = allowEdges ? EdgeDirection() : Vector2I.Zero;
        Vector2 move = edge;
        if (allowKeys)
        {
            move += Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        }
        MoveTo(Focus + move.LimitLength() * PanSpeed * Settings.Current.ScrollSpeedPercent / 100 * delta / MathF.Sqrt(ZoomLevel));
        return edge;
    }

    private void SetZoomLevel(float zoom) => Zoom = new Vector2(zoom, zoom);

    private Vector2I EdgeDirection()
    {
        if (!_mouseInWindow || !GetWindow().HasFocus())
        {
            return Vector2I.Zero;
        }
        Vector2 mouse = GetViewport().GetMousePosition();
        Vector2 size = ScreenSize;
        return new Vector2I(
            mouse.X < EdgeSize ? -1 : mouse.X >= size.X - EdgeSize ? 1 : 0,
            mouse.Y < EdgeSize ? -1 : mouse.Y >= size.Y - EdgeSize ? 1 : 0);
    }

    private void MoveTo(Vector2 focus)
    {
        // The screen may show a little more than the map, but never lose it.
        Vector2 half = View.Size / 2 - new Vector2(64, 64);
        Focus = new Vector2(Limit(focus.X, half.X, MapSize.X), Limit(focus.Y, half.Y, MapSize.Y));

        // Whole screen pixels keep the pixel art steady while the map scrolls.
        Vector2 offset = new(SidebarWidth / 2 / ZoomLevel, 0);
        Position = ((Focus + offset) * ZoomLevel).Round() / ZoomLevel;

        static float Limit(float value, float half, float size) =>
            half * 2 >= size ? size / 2 : Mathf.Clamp(value, half, size - half);
    }
}
