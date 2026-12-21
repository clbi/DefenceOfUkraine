using Godot;
using Sandbreaker.Game.Menus;
using Sandbreaker.Net;
using Sandbreaker.Simulation.Core;
using Sandbreaker.Simulation.Data;
using Sandbreaker.Simulation.Scenario;
using Sandbreaker.Simulation.State;

namespace Sandbreaker.Game.Campaign;

/// <summary>Marks on the map where open objectives are. Shown before the land is explored, because the advisor knows the way.</summary>
public partial class MissionMarkers : Node2D
{
    private const float TilePixels = 32;
    private double _time;

    public required IMatchSession Session { get; init; }

    public override void _Ready() => ZIndex = 50;

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        World world = Session.Simulation.World;
        Mission mission = Session.Simulation.Mission!;
        for (int i = 0; i < mission.Def.Objectives.Count; i++)
        {
            MissionObjective objective = mission.Def.Objectives[i];
            if (world.Scenario.Objectives[i].Status != ObjectiveStatus.Open
                || objective.After.Any(other => world.Scenario.Objectives[other].Status != ObjectiveStatus.Done))
            {
                continue;
            }
            if (objective.Zone.Length > 0)
            {
                MissionZone zone = mission.Zone(objective.Zone);
                TilePoint at = mission.Point(zone.At);
                DrawZone(new Vector2(at.X + 0.5f, at.Y + 0.5f) * TilePixels, zone.Radius * TilePixels, objective.IsOptional);
            }
            else if (objective.Target.Length > 0)
            {
                foreach (int id in world.Scenario.TagIds(objective.Target))
                {
                    if (world.FindBuilding(id) is Building building && building.Owner != 0)
                    {
                        var center = new Vector2(building.CenterX, building.CenterY) / WorldMath.TileSize * TilePixels;
                        DrawArrow(center - new Vector2(0, building.Def.Height * TilePixels / 2), objective.IsOptional);
                    }
                }
            }
        }
    }

    private static Color ColorOf(bool optional) => optional ? MenuTheme.Muted : MenuTheme.Accent;

    private void DrawZone(Vector2 center, float radius, bool optional)
    {
        const int dashes = 24;
        for (int i = 0; i < dashes; i++)
        {
            float start = Mathf.Tau * i / dashes + (float)_time * 0.15f;
            DrawArc(center, radius, start, start + Mathf.Tau / dashes * 0.55f, 6, ColorOf(optional), 3, true);
        }
        DrawArrow(center, optional);
    }

    private void DrawArrow(Vector2 tip, bool optional)
    {
        tip.Y -= 10 + 5 * Mathf.Sin((float)_time * 4);
        Vector2[] arrow = [tip, tip + new Vector2(-13, -20), tip + new Vector2(13, -20)];
        DrawColoredPolygon(arrow, ColorOf(optional));
        DrawPolyline([.. arrow, arrow[0]], new Color("25150f"), 2, true);
    }
}
