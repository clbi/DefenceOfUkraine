using Godot;

namespace Sandbreaker.Game.Hud;

/// <summary>A horizontal bar with an optional mark, such as power used on a bar of power produced.</summary>
internal partial class Meter : Control
{
    private float _fill;
    private float _mark = -1;
    private Color _color;

    public Meter() => MouseFilter = MouseFilterEnum.Pass;

    /// <param name="fill">Filled part, 0..1.</param>
    /// <param name="mark">Position of the mark, 0..1, or -1 for none.</param>
    public void Set(float fill, Color color, float mark = -1)
    {
        fill = Mathf.Clamp(fill, 0, 1);
        if (Mathf.IsEqualApprox(fill, _fill) && Mathf.IsEqualApprox(mark, _mark) && color == _color)
        {
            return;
        }
        (_fill, _mark, _color) = (fill, mark, color);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), HudStyle.PanelLight);
        DrawRect(new Rect2(0, 0, Size.X * _fill, Size.Y), _color);
        if (_mark >= 0)
        {
            float x = Mathf.Clamp(Size.X * _mark, 2, Size.X - 2);
            DrawRect(new Rect2(x - 2, -3, 4, Size.Y + 6), HudStyle.Panel);
            DrawRect(new Rect2(x - 1, -3, 2, Size.Y + 6), HudStyle.Text);
        }
    }
}
