using NUnit.Framework;
using SpaceAge.PlayerAgent.Configuration;

namespace SpaceAge.PlayerAgent.Tests;

[TestFixture]
public class CampaignSeatsTests
{
    [TestCase(2, true)]
    [TestCase(3, true)]
    [TestCase(4, true)]
    [TestCase(5, true)]
    [TestCase(6, false)]
    [TestCase(11, false)]
    public void IsHumanLed_matches_play_script_defaults(int factionId, bool expected)
    {
        Assert.That(CampaignSeats.IsHumanLed(factionId), Is.EqualTo(expected));
    }
}
