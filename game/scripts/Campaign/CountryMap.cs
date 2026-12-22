using Godot;
using Sandbreaker.Game.App;
using Sandbreaker.Game.Menus;
using Sandbreaker.Simulation.Scenario;

namespace Sandbreaker.Game.Campaign;

/// <summary>A picture of Ukraine with a marker for every place in the campaign. Places already won can be fought over again.</summary>
public partial class CountryMap : CampaignMap
{
    private const float MarkerRadius = 13;
    private const float ClickRadius = 34;
    private const int FontSize = 21;
    private static readonly Color Shadow = new("14110c");
    private static readonly Color Ahead = new("8f8a72");

    private readonly Texture2D _picture = MenuUi.Art("campaign_map");
    private readonly Dictionary<string, int> _offers = [];
    private readonly Dictionary<string, int> _won = [];
    private readonly HashSet<string> _held = [];
    private string _hovered = "";
    private double _time;

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        CampaignData data = CampaignGame.Data;
        _held.Add(data.Home(Progress.Faction).Id);
        foreach (int number in Progress.Won)
        {
            _won[data.MissionDef(Progress.Faction, number).Region] = number;
        }
        _held.UnionWith(_won.Keys);
        foreach (int number in Progress.Available(data))
        {
            _offers[data.MissionDef(Progress.Faction, number).Region] = number;
        }
        MouseExited += () => _hovered = "";
    }

    /// <summary>Where the picture is drawn: as large as fits, with its own proportions.</summary>
    private Rect2 Frame()
    {
        Vector2 picture = _picture.GetSize();
        Vector2 size = picture * Mathf.Min(Size.X / picture.X, Size.Y / picture.Y);
        return new Rect2((Size - size) / 2, size);
    }

    private Vector2 PlaceOf(CampaignRegion region)
    {
        Rect2 frame = Frame();
        return frame.Position + new Vector2(region.Column, region.Row) / 1000 * frame.Size;
    }

    private Vector2 PlaceOf(string id) => PlaceOf(CampaignGame.Data.Region(id));

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Rect2 frame = Frame();
        DrawTextureRect(_picture, frame, false);
        DrawRect(frame, Shadow, false, 4);

        Color own = ColorOf(Progress.Faction);
        float pulse = 0.5f + 0.5f * Mathf.Sin((float)_time * 3);
        foreach (CampaignRegion region in CampaignGame.Data.Regions)
        {
            Vector2 at = PlaceOf(region);
            bool offered = _offers.TryGetValue(region.Id, out int number);
            bool selected = Selected > 0 && (offered ? number : _won.GetValueOrDefault(region.Id)) == Selected;
            float glow = selected || region.Id == _hovered ? 0.3f : 0;
            Color color = offered ? MenuTheme.Accent.Lightened(glow)
                : _held.Contains(region.Id) ? own.Lightened(0.15f + glow)
                : Ahead;
            float radius = offered ? MarkerRadius + 3 : _held.Contains(region.Id) ? MarkerRadius : MarkerRadius - 4;
            if (offered)
            {
                DrawArc(at, radius + 6 + 6 * pulse, 0, Mathf.Tau, 40, new Color(color, 1 - 0.6f * pulse), 3, true);
            }
            DrawCircle(at, radius + 3, selected ? Colors.White : Shadow, antialiased: true);
            DrawCircle(at, radius, color, antialiased: true);
        }

        DrawNames();
    }

    /// <summary>Every name goes beside its marker, or above or below it where another place is in the way.</summary>
    private void DrawNames()
    {
        Font font = GetThemeDefaultFont();
        float edge = Frame().End.X;
        const float gap = MarkerRadius + 12;
        var taken = CampaignGame.Data.Regions.ToDictionary(region => region.Id, region => new Rect2(PlaceOf(region), Vector2.Zero).Grow(MarkerRadius + 6));
        foreach (CampaignRegion region in CampaignGame.Data.Regions)
        {
            string name = Loc.T($"campaign.region.{region.Id}");
            var size = new Vector2(font.GetStringSize(name, HorizontalAlignment.Left, -1, FontSize).X, FontSize + 4);
            Vector2 at = PlaceOf(region);
            Rect2[] choices =
            [
                new(at + new Vector2(gap, -size.Y / 2), size),
                new(at + new Vector2(-gap - size.X, -size.Y / 2), size),
                new(at + new Vector2(-size.X / 2, -gap - size.Y), size),
                new(at + new Vector2(-size.X / 2, gap), size),
            ];
            Rect2 spot = choices.FirstOrDefault(
                choice => choice.End.X < edge && !taken.Any(other => other.Key != region.Id && other.Value.Intersects(choice)), choices[0]);
            taken[region.Id] = taken[region.Id].Merge(spot);

            var baseline = new Vector2(spot.Position.X, spot.End.Y - 5);
            bool bright = _offers.ContainsKey(region.Id) || _held.Contains(region.Id);
            DrawStringOutline(font, baseline, name, HorizontalAlignment.Left, -1, FontSize, 8, Shadow);
            DrawString(font, baseline, name, HorizontalAlignment.Left, -1, FontSize, bright ? MenuTheme.Text : MenuTheme.Muted);
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouse mouse)
        {
            _hovered = _offers.Keys.Concat(_won.Keys).Where(id => PlaceOf(id).DistanceTo(mouse.Position) < ClickRadius)
                .MinBy(id => PlaceOf(id).DistanceTo(mouse.Position)) ?? "";
            MouseDefaultCursorShape = _hovered.Length > 0 ? CursorShape.PointingHand : CursorShape.Arrow;
        }
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } 
            && (_offers.TryGetValue(_hovered, out int number) || _won.TryGetValue(_hovered, out number)))
        {
            Choose(number);
        }
    }
}
