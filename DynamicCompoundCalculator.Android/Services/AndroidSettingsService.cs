namespace DynamicCompoundCalculator.Android.Services;

public interface IAndroidSettingsService
{
    Guid? LastScenarioId { get; set; }
    string Theme { get; set; }
    bool SmoothCharts { get; set; }
}

public sealed class AndroidSettingsService : IAndroidSettingsService
{
    public Guid? LastScenarioId
    {
        get => Guid.TryParse(Preferences.Default.Get("last_scenario", string.Empty), out var id) ? id : null;
        set => Preferences.Default.Set("last_scenario", value?.ToString("D") ?? string.Empty);
    }

    public string Theme
    {
        get => Preferences.Default.Get("theme", "跟随系统");
        set => Preferences.Default.Set("theme", value);
    }

    public bool SmoothCharts
    {
        get => Preferences.Default.Get("smooth_charts", true);
        set => Preferences.Default.Set("smooth_charts", value);
    }
}
