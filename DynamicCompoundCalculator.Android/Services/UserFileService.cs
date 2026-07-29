using DynamicCompoundCalculator.Export;
using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Android.Services;

public interface IUserFileService
{
    Task ShareScenarioJsonAsync(CalculationScenario scenario);
    Task<CalculationScenario?> PickScenarioJsonAsync();
    Task ShareExcelAsync(string scenarioName, SimulationResult result);
}

public sealed class UserFileService(ScenarioJsonSerializer json, SimpleXlsxExporter xlsx) : IUserFileService
{
    public async Task ShareScenarioJsonAsync(CalculationScenario scenario)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, $"{SafeName(scenario.Name)}-{DateTime.Now:yyyyMMddHHmm}.json");
        await File.WriteAllTextAsync(path, json.Serialize(scenario));
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "分享完整复利方案",
            File = new ShareFile(path, "application/json")
        });
    }

    public async Task<CalculationScenario?> PickScenarioJsonAsync()
    {
        var types = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            [DevicePlatform.Android] = ["application/json", "text/json", "text/plain", "application/octet-stream"]
        });
        var result = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "选择复利方案 JSON", FileTypes = types });
        if (result is null) return null;
        await using var stream = await result.OpenReadAsync();
        using var reader = new StreamReader(stream);
        return json.Deserialize(await reader.ReadToEndAsync(), createAsCopy: true);
    }

    public async Task ShareExcelAsync(string scenarioName, SimulationResult result)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, $"{SafeName(scenarioName)}-{DateTime.Now:yyyyMMddHHmm}.xlsx");
        await xlsx.ExportAsync(result, path);
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "分享统计与每日明细",
            File = new ShareFile(path, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
        });
    }

    private static string SafeName(string value)
    {
        foreach (var ch in Path.GetInvalidFileNameChars()) value = value.Replace(ch, '_');
        return string.IsNullOrWhiteSpace(value) ? "复利方案" : value;
    }
}
