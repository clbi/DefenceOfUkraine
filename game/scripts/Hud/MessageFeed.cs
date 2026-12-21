using Godot;

namespace Sandbreaker.Game.Hud;

/// <summary>Lines of text that fade out after a while, newest at the bottom.</summary>
internal partial class MessageFeed(int maxLines, double seconds, bool alignRight = false) : VBoxContainer
{
    private const double FadeSeconds = 1;
    private readonly List<(Control Line, double Left, string Text)> _lines = [];

    /// <summary>Shows old lines again, for example while writing in the chat.</summary>
    public bool KeepAll { get; set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);
    }

    public void Add(string text, Color color, Texture2D? icon = null, int? playerColor = null, string? sender = null)
    {
        // The same alert again moves down instead of filling the feed.
        int same = sender is null ? _lines.FindIndex(old => old.Text == text) : -1;
        if (same >= 0)
        {
            Remove(same);
        }
        var line = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = alignRight ? SizeFlags.ShrinkEnd : SizeFlags.ShrinkBegin };
        line.AddThemeStyleboxOverride("panel", HudStyle.Box(new Color(HudStyle.Panel, 0.82f), corner: 4, margin: 6));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddChild(row);
        if (icon is not null)
        {
            row.AddChild(HudStyle.Picture(icon, 24));
        }
        if (playerColor is int index)
        {
            row.AddChild(HudStyle.PlayerChip(index, 24));
        }
        if (sender is not null)
        {
            row.AddChild(HudStyle.Label(sender, 18, HudStyle.Muted));
        }
        Label label = HudStyle.Label(text, 18, color);
        if (label.GetThemeDefaultFont().GetStringSize(text, fontSize: 18).X > 560)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(560, 0);
        }
        row.AddChild(label);
        AddChild(line);
        _lines.Add((line, seconds, text));
        if (_lines.Count > maxLines)
        {
            Remove(0);
        }
    }

    private void Remove(int index)
    {
        Control line = _lines[index].Line;
        _lines.RemoveAt(index);
        RemoveChild(line);
        line.QueueFree();
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            (Control line, double left, string text) = _lines[i];
            left = Math.Max(0, left - delta);
            _lines[i] = (line, left, text);
            float alpha = KeepAll ? 1 : (float)Math.Min(1, left / FadeSeconds);
            line.Visible = alpha > 0;
            line.Modulate = new Color(1, 1, 1, alpha);
        }
    }
}
