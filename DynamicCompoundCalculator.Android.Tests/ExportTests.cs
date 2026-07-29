using System.IO.Compression;
using DynamicCompoundCalculator.Export;
using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Android.Tests;

public sealed class ExportTests
{
    [Fact]
    public void Json_IsWindowsCompatible_AndCopyRegeneratesIds()
    {
        var scenario = CreateScenario();
        var serializer = new ScenarioJsonSerializer();
        var json = serializer.Serialize(scenario);
        var restored = serializer.Deserialize(json);
        var copy = serializer.Deserialize(json, createAsCopy: true);

        Assert.Equal(scenario.Id, restored.Id);
        Assert.Equal(scenario.RateStages.Single().RateValue, restored.RateStages.Single().RateValue);
        Assert.NotEqual(scenario.Id, copy.Id);
        Assert.NotEqual(scenario.RateStages.Single().Id, copy.RateStages.Single().Id);
        Assert.Equal(copy.Id, copy.RateStages.Single().ScenarioId);
    }

    [Fact]
    public async Task Xlsx_CreatesRealOpenXmlWorkbookWithTwoSheets()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcc-android-{Guid.NewGuid():N}.xlsx");
        try
        {
            var result = new SimulationResult
            {
                ScenarioId = Guid.NewGuid(),
                Summary = new SimulationSummary { InitialPrincipal = 10_000m, FinalBalance = 10_100m, TotalProfit = 100m, CalculationDays = 1, TextSummary = "测试摘要" }
            };
            result.DailyResults.Add(new DailyResult { Date = new DateTime(2026, 1, 1), StartingBalance = 10_000m, GrossEarnings = 100m, NetEarnings = 100m, EndingBalance = 10_100m, EventsSummary = "应用默认阶段" });

            await new SimpleXlsxExporter().ExportAsync(result, path);

            using var archive = ZipFile.OpenRead(path);
            Assert.Contains(archive.Entries, x => x.FullName == "xl/workbook.xml");
            Assert.Contains(archive.Entries, x => x.FullName == "xl/worksheets/sheet1.xml");
            Assert.Contains(archive.Entries, x => x.FullName == "xl/worksheets/sheet2.xml");
            using var reader = new StreamReader(archive.GetEntry("xl/workbook.xml")!.Open());
            var workbook = await reader.ReadToEndAsync();
            Assert.Contains("统计结果", workbook);
            Assert.Contains("每日明细", workbook);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    private static CalculationScenario CreateScenario()
    {
        var scenario = new CalculationScenario { Name = "安卓往返", InitialPrincipal = 12345.6789m, StartDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2026, 1, 31) };
        scenario.RateStages.Add(new RateStage { ScenarioId = scenario.Id, Name = "每日阶段", StartDate = scenario.StartDate, EndDate = scenario.EndDate, RateType = InterestRateType.DailyPercentage, RateValue = 1.25m });
        return scenario;
    }
}
