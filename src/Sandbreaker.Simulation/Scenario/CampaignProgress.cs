using System.Text.Json;
using Sandbreaker.Simulation.Data;

namespace Sandbreaker.Simulation.Scenario;

/// <summary>How far one campaign has come. Everything else on the campaign map follows from this.</summary>
public sealed record CampaignProgress
{
    public required string Faction { get; init; }

    /// <summary>Numbers of the missions won, in the order they were won.</summary>
    public IReadOnlyList<int> Won { get; init; } = [];

    /// <summary>Extra starting credits for the next mission, from optional objectives.</summary>
    public int BonusCredits { get; init; }

    public bool IsFinished => Won.Count == CampaignData.StepCount;

    /// <summary>The step to play next, 1 to 9.</summary>
    public int Step => Math.Min(Won.Count + 1, CampaignData.StepCount);

    /// <summary>The step a mission is played at: the next one, or for a mission already won the same as then.</summary>
    public int StepOf(int number)
    {
        int index = Won.ToList().IndexOf(number);
        return index < 0 ? Step : index + 1;
    }

    /// <summary>Mission numbers the player can choose between now.</summary>
    public IReadOnlyList<int> Available(CampaignData campaign) => IsFinished
        ? []
        : [.. Enumerable.Range(1, CampaignData.StepCount)
            .Where(number => campaign.FirstStep(number) == campaign.FirstStep(Step) && !Won.Contains(number))];

    /// <summary>Progress after a victory. Winning a mission again changes nothing.</summary>
    public CampaignProgress WithVictory(int number, int bonusCredits) => Won.Contains(number)
        ? this
        : this with { Won = [.. Won, number], BonusCredits = bonusCredits };

    public string ToJson() => JsonSerializer.Serialize(this, GameData.JsonOptions);

    public static CampaignProgress Parse(string json, CampaignData campaign)
    {
        CampaignProgress progress;
        try
        {
            progress = JsonSerializer.Deserialize<CampaignProgress>(json, GameData.JsonOptions)
                ?? throw new InvalidDataException("The saved campaign is empty.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Saved campaign: {error.Message}", error);
        }

        // A damaged or edited file must not skip missions.
        return campaign.Factions.Contains(progress.Faction) && progress.BonusCredits is >= 0 and <= 100_000
            && campaign.InOrder(progress.Won) is { } won ? progress with { Won = won } : throw new InvalidDataException("The saved campaign is not valid.");
    }
}
