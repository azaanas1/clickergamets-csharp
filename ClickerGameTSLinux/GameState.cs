using System;
using System.Collections.Generic;
using System.Linq;
namespace ClickerGameTSLinux;

public sealed class GameState
{
    public int Version { get; set; } = 23;
    public double Clicks { get; set; }
    public double ClickPower { get; set; } = 1;
    public double AutoClickers { get; set; }
    public double QuantumChips { get; set; }
    public Dictionary<string, double> UpgradeCosts { get; set; } = new() { ["click"] = 25, ["auto"] = 100, ["chip"] = 500 };
    public double TotalClicks { get; set; }
    public double ManualClicks { get; set; }
    public double CriticalHits { get; set; }
    public double BestCombo { get; set; }
    public double Combo { get; set; }
    public int PrestigeCount { get; set; }
    public double PrestigeMult { get; set; } = 1;
    public double ElectricalPower { get; set; }
    public double TotalElectricalEarned { get; set; }
    public int ChargerLevel { get; set; }
    public int BatteryLevel { get; set; }
    public int SonarLevel { get; set; }
    public int SubLevel { get; set; }
    public double SeaPressure { get; set; }
    public int Dives { get; set; }
    public List<string> Discoveries { get; set; } = [];
    public int TotalUpgrades { get; set; }
    public List<string> UnlockedMilestones { get; set; } = [];
    public string Username { get; set; } = "Clicker";
    public string Theme { get; set; } = "dark";

    public void Normalize()
    {
        UpgradeCosts ??= new() { ["click"] = 25, ["auto"] = 100, ["chip"] = 500 };
        Discoveries ??= [];
        UnlockedMilestones ??= [];
        foreach (var (key, value) in new[] { ("click", 25d), ("auto", 100d), ("chip", 500d) })
            if (!UpgradeCosts.TryGetValue(key, out var cost) || !double.IsFinite(cost) || cost < 1) UpgradeCosts[key] = value;
        Clicks = NonNegative(Clicks); ClickPower = Math.Max(1, NonNegative(ClickPower));
        AutoClickers = NonNegative(AutoClickers); QuantumChips = NonNegative(QuantumChips);
        TotalClicks = NonNegative(TotalClicks); ManualClicks = NonNegative(ManualClicks);
        CriticalHits = NonNegative(CriticalHits); BestCombo = NonNegative(BestCombo);
        ElectricalPower = NonNegative(ElectricalPower); TotalElectricalEarned = NonNegative(TotalElectricalEarned);
        PrestigeMult = Math.Max(1, double.IsFinite(PrestigeMult) ? PrestigeMult : 1);
        ChargerLevel = Math.Max(0, ChargerLevel); BatteryLevel = Math.Max(0, BatteryLevel);
        SonarLevel = Math.Max(0, SonarLevel); SubLevel = Math.Max(0, SubLevel);
        SeaPressure = Math.Clamp(double.IsFinite(SeaPressure) ? SeaPressure : 0, 0, 100);
        Username = string.IsNullOrWhiteSpace(Username) ? "Clicker" : Username.Trim()[..Math.Min(24, Username.Trim().Length)];
        Theme = Theme == "light" ? "light" : "dark";
        Discoveries = Discoveries.Distinct(StringComparer.Ordinal).Where(x => DiscoveryIds.Contains(x)).ToList();
        UnlockedMilestones = UnlockedMilestones.Distinct(StringComparer.Ordinal).Where(x => MilestoneIds.Contains(x)).ToList();
    }

    private static double NonNegative(double value) => double.IsFinite(value) ? Math.Max(0, value) : 0;
    private static readonly HashSet<string> DiscoveryIds = ["coral", "shell", "fish", "pearl", "wreck", "crystal", "whale", "trench"];
    private static readonly HashSet<string> MilestoneIds = ["first-click", "hundred", "thousand", "five-k", "ten-k", "hundred-k", "first-watts", "charger", "battery", "first-dive", "five-discoveries", "prestige"];
}
