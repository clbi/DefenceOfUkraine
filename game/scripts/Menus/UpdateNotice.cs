using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Net;

namespace Sandbreaker.Game.Menus;

/// <summary>Tells about a newer version in a corner of the first screens. Hidden when there is none.</summary>
public partial class UpdateNotice : PanelContainer
{
    private readonly Label _text = MenuUi.Label("");
    private Button _restart = null!;
    private Button _download = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, margin: 24);
        GrowHorizontal = GrowDirection.Begin;
        HBoxContainer row = this.Add(new HBoxContainer());
        row.AddThemeConstantOverride("separation", 20);
        row.Add(_text);
        _restart = row.Add(MenuUi.Button(
            Loc.T("menu.update.restart"), () => App.App.Instance.Updates?.Restart(GetTree()), primary: true));
        _download = row.Add(MenuUi.Button(Loc.T("menu.update.download"), GameUpdates.OpenDownloadPage));
        Refresh();
    }

    public override void _Process(double delta) => Refresh();

    private void Refresh()
    {
        GameUpdates? updates = App.App.Instance.Updates;
        UpdateState state = updates?.State ?? UpdateState.None;
        Visible = state != UpdateState.None;
        if (!Visible)
        {
            return;
        }
        _text.Text = state switch
        {
            UpdateState.Downloading => Loc.T("menu.update.downloading", updates!.Newer!, updates.Percent),
            UpdateState.Ready => Loc.T("menu.update.ready", updates!.Newer!),
            _ => Loc.T("menu.update.blocked", updates!.Newer!),
        };
        _restart.Visible = state == UpdateState.Ready;
        _download.Visible = state == UpdateState.Blocked;
    }
}
