using Dalamud.Configuration;

namespace DDWayfinder;

public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public bool Enabled { get; set; }
    public float VerticalOffset { get; set; }
    public bool PauseDuringPomanders { get; set; } = true;
    public bool AutoDeepDungeonSafety { get; set; } = true;
    public bool SpeedEnabled { get; set; }
    public float SpeedIncrease { get; set; }
    public bool MaxAcceleration { get; set; }
}
