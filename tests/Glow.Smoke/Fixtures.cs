namespace Glow.Settings
{
    internal static class AppSettings
    {
        public const int UnsetMaster = -1;
        public static int MasterBrightness { get; set; } = 60;
        public static int MasterNightIntensity { get; set; } = 35;
        public static bool PopupExpanded { get; set; } = true;
    }
}

namespace Glow.Monitors
{
    public sealed class BrightnessMonitor(int value)
    {
        public event Action? WriteFailed;
        public void Fail() => WriteFailed?.Invoke();
        public int Percent { get; private set; } = value;
        public void RequestPercent(int value) => Percent = value;
    }

    public sealed record DisplayTarget(string Key, string Name, BrightnessMonitor? Brightness)
    {
        public bool SupportsBrightness => Brightness is not null;
    }

    public sealed class DisplayManager
    {
        public List<DisplayTarget> Displays { get; } =
        [
            new("A", "DELL U2723QE", new(72)),
            new("B", "LG UltraFine", new(42))
        ];
        public bool IsStale => false;
        public Task RefreshAsync(bool force) => Task.CompletedTask;
    }
}

namespace Glow.NightShift
{
    internal record struct NightState(bool Enabled, int Intensity);

    internal static class NightMode
    {
        private static readonly Dictionary<string, NightState> States = new()
        {
            ["A"] = new(false, 35),
            ["B"] = new(true, 48)
        };
        public static void Reapply() { }
        public static NightState Get(string key) => States.GetValueOrDefault(key, new(false, 50));
        public static bool? AllEnabled => States.Values.All(s => s.Enabled) ? true :
            States.Values.All(s => !s.Enabled) ? false : null;
        public static void SetIntensity(string key, int value) => States[key] = Get(key) with { Intensity = value };
        public static void SetEnabled(string key, bool value) => States[key] = Get(key) with { Enabled = value };
        public static void SetAllEnabled(bool value) { foreach (var k in States.Keys) SetEnabled(k, value); }
        public static void SetAllIntensity(int value) { foreach (var k in States.Keys) SetIntensity(k, value); }
        public static void ToggleAll() => SetAllEnabled(AllEnabled != true);
    }
}
