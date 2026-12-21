using Sandbreaker.Simulation.State;

namespace Sandbreaker.Net;

/// <summary>
/// The settings and all commands of a match. That is enough to play it again from the start, or to
/// bring a returning player up to date.
/// </summary>
internal sealed class MatchRecord(MatchSettings settings)
{
    public MatchSettings Settings { get; } = settings;

    /// <summary>Only the steps that had commands.</summary>
    public List<Frame> Frames { get; } = [];
    public int StepCount { get; private set; }

    /// <summary>A record of a match that is already under way.</summary>
    public static MatchRecord Restore(MatchSettings settings, List<Frame> frames, int stepCount)
    {
        var record = new MatchRecord(settings) { StepCount = stepCount };
        record.Frames.AddRange(frames);
        return record;
    }

    public void Add(Frame frame)
    {
        if (frame.Step != StepCount)
        {
            throw new InvalidDataException($"Step {frame.Step} came when step {StepCount} was expected.");
        }
        StepCount++;
        if (frame.Commands.Count > 0)
        {
            Frames.Add(frame);
        }
    }

    public List<Frame> FramesFrom(int step) => [.. Frames.Where(frame => frame.Step >= step)];
}
