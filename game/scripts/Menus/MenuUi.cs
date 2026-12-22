using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Audio;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Game.Menus;

/// <summary>Small helpers that build the controls of the menu screens.</summary>
public static class MenuUi
{
    /// <summary>A picture in assets/art/ui, without the file ending. The chosen game's own goes first.</summary>
    public static Texture2D Art(string path) => GD.Load<Texture2D>(App.App.Instance.Edition.ArtPath($"ui/{path}.png"));

    /// <summary>
    /// The build menu picture of a unit or building, or of the thing it stands for while it has none.
    /// The part that takes the player color is a picture of its own.
    /// </summary>
    public static Texture2D Cameo(Item item, bool team = false)
    {
        string layer = team ? "_team" : "";
        bool hasOwn = ResourceLoader.Exists(App.App.Instance.Edition.ArtPath($"ui/cameos/{item.Id}.png"));
        return Art($"cameos/{(hasOwn ? item.Id : item.Kind)}{layer}");
    }

    public static T Add<T>(this Node parent, T child) where T : Node
    {
        parent.AddChild(child);
        return child;
    }

    public static T Wide<T>(this T control, float ratio = 1) where T : Control
    {
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        control.SizeFlagsStretchRatio = ratio;
        return control;
    }

    public static T Tall<T>(this T control) where T : Control
    {
        control.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        return control;
    }

    public static Label Label(string text, string variation = "") => new()
    {
        Text = text,
        ThemeTypeVariation = variation,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Text that wraps to the width of its container.</summary>
    public static Label Paragraph(string text, string variation = MenuTheme.MutedLabel)
    {
        Label label = Label(text, variation);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label.Wide();
    }

    public static Button Button(string text, Action pressed, bool primary = false, string sound = "ui_click")
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(220, 56),
            ThemeTypeVariation = primary ? MenuTheme.PrimaryButton : "",
        };
        button.MouseEntered += () =>
        {
            if (!button.Disabled)
            {
                GameAudio.Instance.Play("ui_hover");
            }
        };
        button.Pressed += () =>
        {
            GameAudio.Instance.Play(sound);
            pressed();
        };
        return button;
    }

    /// <summary>A button that says On or Off.</summary>
    public static Button Switch(bool on, Action<bool> toggled)
    {
        var button = new Button
        {
            ToggleMode = true,
            CustomMinimumSize = new Vector2(110, 48),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
        };
        SetSwitch(button, on);
        button.Toggled += value =>
        {
            GameAudio.Instance.Play("ui_toggle");
            SetSwitch(button, value);
            toggled(value);
        };
        return button;
    }

    /// <summary>Changes a <see cref="Switch"/> without telling its listener.</summary>
    public static void SetSwitch(Button button, bool on)
    {
        button.SetPressedNoSignal(on);
        button.Text = Loc.T(on ? "menu.on" : "menu.off");
    }

    public static TextureRect Icon(string path, int size, Color? color = null) => new()
    {
        Texture = Art(path),
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        SelfModulate = color ?? Colors.White,
    };

    /// <summary>A drop-down list. The callback gets the index and only runs when the player chooses.</summary>
    public static OptionButton Options(IEnumerable<string> items, int selected, Action<int> chosen)
    {
        var options = new OptionButton { CustomMinimumSize = new Vector2(0, 48), ClipText = true };
        foreach (string item in items)
        {
            options.AddItem(item);
        }
        options.Selected = selected;
        options.ItemSelected += index =>
        {
            GameAudio.Instance.Play("ui_click");
            chosen((int)index);
        };
        return options;
    }

    public static VBoxContainer PanelBox(this Node parent, string heading = "", float ratio = 1)
    {
        VBoxContainer box = parent.Add(new PanelContainer().Wide(ratio)).Add(new VBoxContainer());
        if (heading.Length > 0)
        {
            box.Add(Label(heading, MenuTheme.HeadingLabel));
        }
        return box;
    }

    public static void Clear(this Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Text for a key that a content file names, or a readable fallback when it is missing.</summary>
    public static string TextOr(string key, string fallback) => Loc.Has(key) ? Loc.T(key) : fallback;
}
