namespace SpaceAge.PlayerAgent.Configuration;

public static class CampaignSeats
{
    public static readonly int[] HumanLedFactionIds = [2, 3, 4, 5];

    public static bool IsHumanLed(int factionId) =>
        HumanLedFactionIds.Contains(factionId);
}
