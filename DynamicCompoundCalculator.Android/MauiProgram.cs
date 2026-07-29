using DynamicCompoundCalculator.Android.Services;
using DynamicCompoundCalculator.Android.ViewModels;
using DynamicCompoundCalculator.Export;
using DynamicCompoundCalculator.Services.Simulation;
using DynamicCompoundCalculator.Services.Validation;
using Microsoft.Extensions.Logging;

namespace DynamicCompoundCalculator.Android;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().ConfigureFonts(fonts =>
        {
            fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
        });

        builder.Services.AddSingleton<ScenarioJsonSerializer>();
        builder.Services.AddSingleton<SimpleXlsxExporter>();
        builder.Services.AddSingleton<IScenarioValidator, ScenarioValidationService>();
        builder.Services.AddSingleton<ISimulationEngine, DailySimulationEngine>();
        builder.Services.AddSingleton<IAndroidScenarioRepository, AndroidScenarioRepository>();
        builder.Services.AddSingleton<IUserFileService, UserFileService>();
        builder.Services.AddSingleton<IUserInteractionService, UserInteractionService>();
        builder.Services.AddSingleton<IAndroidSettingsService, AndroidSettingsService>();
        builder.Services.AddSingleton<AppViewModel>();
        builder.Services.AddSingleton<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
